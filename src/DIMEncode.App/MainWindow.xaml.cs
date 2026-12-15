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
        var dialog = new OpenFolderDialog { Multiselect = true, Title = "하위 폴더를 포함해 추가" };
        if (dialog.ShowDialog(this) == true) Import(dialog.FolderNames);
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
        var options = new EnumerationOptions { IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var file in dir.EnumerateFiles("*.mp4", options))
            if (!file.Name.Contains(".partial.", StringComparison.OrdinalIgnoreCase)) yield return file.FullName;
        foreach (var child in dir.EnumerateDirectories("*", options))
            foreach (var file in Expand(child.FullName, excluded)) yield return file;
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
            foreach (var batch in files.Chunk(32))
            {
                if (closing) return;
                var count = queue.Jobs.Count;
                foreach (var file in batch) queue.Add(file);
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
        var dialog = new OpenFolderDialog { Title = "결과 저장 위치 선택" };
        if (dialog.ShowDialog(this) == true) Location.Text = destination = dialog.FolderName;
    }

    private void Reset(object sender, RoutedEventArgs e)
    {
        destination = null;
        Location.Text = "원본 폴더 아래 compressed";
    }

    private void OpenFolder(object sender, RoutedEventArgs e)
    {
        var result = (Table.SelectedItem as Job)?.Output ?? queue.Jobs.LastOrDefault(j => j.Output != null)?.Output;
        var path = result == null ? destination : Path.GetDirectoryName(result.Path);
        if (Directory.Exists(path)) Open(path);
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
}
