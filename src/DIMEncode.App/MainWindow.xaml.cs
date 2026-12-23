using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using DIMEncode.Core;
using Microsoft.Win32;

namespace DIMEncode.App;

public partial class MainWindow : Window
{
    private readonly QueueManager queue = new(new Engine.Encoder(Path.Combine(AppContext.BaseDirectory, "engine")));
    private readonly SemaphoreSlim imports = new(1);
    private string? destination;
    private bool closing;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = queue;
        queue.PropertyChanged += (_, _) =>
        {
            long before = 0, after = 0;
            foreach (var job in queue.Jobs)
                if (job.Output is Result output)
                {
                    before += job.Bytes;
                    after += output.Bytes;
                }
            Totals.Text = before == 0 ? "" :
                $"원본 {before / 1048576d:N1} MB   →   압축 {after / 1048576d:N1} MB     절약 {(before - after) / 1048576d:N1} MB";
        };
    }

    private void Files(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "MP4 동영상|*.mp4", Multiselect = true };
        if (dialog.ShowDialog(this) == true) Import(dialog.FileNames);
    }

    private void Folders(object sender, RoutedEventArgs e)
    {
        var paths = PickFolders("하위 폴더를 포함해 추가", true);
        if (paths.Length > 0) Import(paths);
    }

    private void Receive(object sender, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is string[] paths) Import(paths);
    }

    private static IEnumerable<string> Expand(string path, string? excluded)
    {
        if (!Directory.Exists(path)) { yield return path; yield break; }
        var dir = new DirectoryInfo(path);
        if (dir.Attributes.HasFlag(FileAttributes.ReparsePoint)
            || dir.Name.StartsWith(".dimencode-", StringComparison.OrdinalIgnoreCase)
            || dir.Name.Equals("compressed", StringComparison.OrdinalIgnoreCase)
            || dir.FullName.Equals(excluded, StringComparison.OrdinalIgnoreCase)) yield break;
        FileSystemInfo[] entries;
        try { entries = dir.GetFileSystemInfos(); }
        catch (UnauthorizedAccessException) { yield break; }
        catch (DirectoryNotFoundException) { yield break; }
        foreach (var entry in entries)
        {
            if (entry.Attributes.HasFlag(FileAttributes.ReparsePoint)) continue;
            if (entry is DirectoryInfo child)
            {
                foreach (var file in Expand(child.FullName, excluded)) yield return file;
            }
            else if (entry.Extension.Equals(".mp4", StringComparison.OrdinalIgnoreCase)
                && entry.Name.IndexOf(".partial.", StringComparison.OrdinalIgnoreCase) < 0)
                yield return entry.FullName;
        }
    }

    private async void Import(string[] paths)
    {
        await imports.WaitAsync();
        try
        {
            Notice.Text = "목록 확인 중…";
            var output = destination;
            var files = await Task.Run(() => paths.SelectMany(p => Expand(p, output)).ToArray());
            var added = 0;
            for (int offset = 0; offset < files.Length; offset += 32)
            {
                if (closing) return;
                var count = queue.Jobs.Count;
                for (int i = offset; i < Math.Min(offset + 32, files.Length); i++) queue.Add(files[i]);
                added += queue.Jobs.Count - count;
                await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
            }
            Notice.Text = added == 0 ? "새로 추가할 MP4가 없습니다." : $"{added}개 추가됨";
        }
        catch (Exception ex) { if (!closing) MessageBox.Show(this, ex.Message, "추가 오류"); }
        finally { imports.Release(); }
    }

    private void SelectAll(object sender, RoutedEventArgs e)
    {
        foreach (var job in queue.Jobs)
        {
            job.Selected = ((CheckBox)sender).IsChecked == true;
            job.Refresh();
        }
    }

    private void Remove(object sender, RoutedEventArgs e) => queue.RemoveSelected();
    private void ClearList(object sender, RoutedEventArgs e)
    {
        foreach (var job in queue.Jobs) job.Selected = job.Done || job.Ready;
        queue.RemoveSelected();
        Notice.Text = "";
    }

    private async void Start(object sender, RoutedEventArgs e)
    {
        Notice.Text = "";
        try { await queue.Run(destination); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "작업 오류"); }
        finally { if (closing) Close(); }
    }

    private void Stop(object sender, RoutedEventArgs e) => queue.Stop();
    private void ClosingWindow(object? sender, CancelEventArgs e)
    {
        closing = true;
        if (!queue.Busy) return;
        e.Cancel = true;
        IsEnabled = false;
        queue.Stop();
    }

    private void Choose(object sender, RoutedEventArgs e)
    {
        var paths = PickFolders("결과 저장 위치 선택", false);
        if (paths.Length > 0) Location.Text = destination = paths[0];
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        destination = null;
        Location.Text = "원본 폴더 아래 compressed";
    }

    private void Notices(object sender, RoutedEventArgs e)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "licenses");
        if (Directory.Exists(path)) Open(path);
        else Notice.Text = "엔진 고지 폴더가 없습니다. 전체 패키지를 확인하세요.";
    }

    private void OpenFolder(object sender, RoutedEventArgs e)
    {
        var result = (Table.SelectedItem as Job)?.Output ?? queue.Jobs.LastOrDefault(j => j.Output != null)?.Output;
        var path = result == null ? destination : Path.GetDirectoryName(result.Path);
        if (path != null && Directory.Exists(path)) Open(path);
        else Notice.Text = "저장된 결과 폴더가 없습니다.";
    }

    private void Open(string path)
    {
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "열기 오류"); }
    }

    private void Play(object sender, MouseButtonEventArgs e)
    {
        if (((DataGridRow)sender).Item is Job { Output: Result result }) Open(result.Path);
    }

    private void Details(object sender, MouseButtonEventArgs e)
    {
        if (((TextBlock)sender).DataContext is Job { State: Stage.Skipped or Stage.Failed } job)
            MessageBox.Show(this, job.Detail, $"{job.Name} · {job.Status}");
    }

    private string[] PickFolders(string title, bool multiple)
    {
        const uint pickFolders = 0x20, forceFileSystem = 0x40, allowMultiSelect = 0x200;
        const int cancelled = unchecked((int)0x800704C7);
        IFileOpenDialog? dialog = null;
        try
        {
            dialog = (IFileOpenDialog)Activator.CreateInstance(Type.GetTypeFromCLSID(
                new Guid("DC1C5A9C-E88A-4DDE-A5A1-60F82A20AEF7"), true));
            dialog.GetOptions(out var options);
            dialog.SetOptions(options | pickFolders | forceFileSystem | (multiple ? allowMultiSelect : 0u));
            dialog.SetTitle(title);
            int status = dialog.Show(new WindowInteropHelper(this).Handle);
            if (status == cancelled) return Array.Empty<string>();
            Marshal.ThrowExceptionForHR(status);
            dialog.GetResults(out var items);
            try
            {
                items.GetCount(out var count);
                var paths = new string[count];
                for (uint i = 0; i < count; i++)
                {
                    items.GetItemAt(i, out var item);
                    try { item.GetDisplayName(0x80058000, out paths[i]); } // SIGDN_FILESYSPATH
                    finally { Marshal.ReleaseComObject(item); }
                }
                return paths;
            }
            finally { Marshal.ReleaseComObject(items); }
        }
        catch (COMException ex)
        {
            MessageBox.Show(this, ex.Message, title);
            return Array.Empty<string>();
        }
        finally { if (dialog != null) Marshal.ReleaseComObject(dialog); }
    }

    // Keep unused shell slots in their native vtable order (shobjidl_core.h).
    [ComImport, Guid("D57C7288-D4AD-4768-BE02-9D969532D960"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IFileOpenDialog
    {
        [PreserveSig] int Show(IntPtr owner);
        void SetFileTypes();
        void SetFileTypeIndex();
        void GetFileTypeIndex();
        void Advise();
        void Unadvise();
        void SetOptions(uint options);
        void GetOptions(out uint options);
        void SetDefaultFolder();
        void SetFolder();
        void GetFolder();
        void GetCurrentSelection();
        void SetFileName();
        void GetFileName();
        void SetTitle([MarshalAs(UnmanagedType.LPWStr)] string title);
        void SetOkButtonLabel();
        void SetFileNameLabel();
        void GetResult();
        void AddPlace();
        void SetDefaultExtension();
        void Close();
        void SetClientGuid();
        void ClearClientData();
        void SetFilter();
        void GetResults(out IShellItemArray items);
    }

    [ComImport, Guid("B63EA76D-1F85-456F-A19C-48159EFA858B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemArray
    {
        void BindToHandler();
        void GetPropertyStore();
        void GetPropertyDescriptionList();
        void GetAttributes();
        void GetCount(out uint count);
        void GetItemAt(uint index, out IShellItem item);
    }

    [ComImport, Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItem
    {
        void BindToHandler();
        void GetParent();
        void GetDisplayName(uint format, [MarshalAs(UnmanagedType.LPWStr)] out string path);
    }
}
