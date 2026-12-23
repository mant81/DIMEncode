using System.Collections.ObjectModel;
using System.ComponentModel;

namespace DIMEncode.Core;

public enum Stage { Pending, Analyzing, Optimizing, Compressing, Validating, Retrying, Completed, Skipped, Failed, Cancelled }
public record Update(Stage Stage, double Percent, int Attempt = 1);
public record Result(string Path, long Bytes, double Vmaf, double Ssim);
public class Skip(string message) : Exception(message);
public interface IEncoder
{
    Task<Result> Encode(string source, string? destination, Action<Update> report, CancellationToken token);
}

public class Bindable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public void Refresh() => PropertyChanged?.Invoke(this, new(null));
}

public sealed class Job(int number, string path, long bytes) : Bindable
{
    internal SourceStamp? Stamp { get; init; }
    public int Number => number;
    public string Source => path;
    public string Name => Path.GetFileName(Source);
    public bool Selected { get; set; }
    public long Bytes => bytes;
    public Result? Output { get; internal set; }
    public string Detail { get; internal set; } = "";
    public Update Current { get; internal set; } = new(Stage.Pending, 0);
    public Stage State => Current.Stage;
    public bool Ready => State is Stage.Pending or Stage.Cancelled;
    public bool Done => State is Stage.Completed or Stage.Failed or Stage.Skipped;
    public string Status => new[] { "대기", "분석 중", "최적화 중", "압축 중", "검증 중", "재압축 중", "완료", "건너뜀", "실패", "취소" }[(int)State]
        + (Current.Attempt > 1 && !Done ? $" ({Current.Attempt}/3)" : "");
    static string Size(long n) => n < 1048576 ? $"{n / 1024d:N1} KB" : $"{n / 1048576d:N2} MB";
    public string Original => Size(Bytes);
    public string Compressed => Output == null ? "—" : Size(Output.Bytes);
    public string Savings => Output == null ? "—" : $"{1 - Output.Bytes / (double)Bytes:P1}";
}

// The owner synchronization context serializes edits, dispatch and progress.
public sealed class QueueManager(IEncoder encoder) : Bindable
{
    public ObservableCollection<Job> Jobs { get; } = [];
    readonly HashSet<string> paths = new(StringComparer.OrdinalIgnoreCase);
    int sequence;
    CancellationTokenSource? session;
    public bool Busy => session != null;
    public bool Idle => !Busy;
    public bool CanStart => Idle && Jobs.Any(j => j.Ready);
    public double Overall => Jobs.Count == 0 ? 0 : Jobs.Average(j => j.Done ? 100 : j.Current.Percent);
    public string Summary => $"전체 {Jobs.Count}     완료 {Jobs.Count(j => j.State == Stage.Completed)}     건너뜀 {Jobs.Count(j => j.State == Stage.Skipped)}     실패 {Jobs.Count(j => j.State == Stage.Failed)}";

    public void Add(string file)
    {
        var info = new FileInfo(file);
        if (!info.Extension.Equals(".mp4", StringComparison.OrdinalIgnoreCase) || !info.Exists) return;
        using var fileHandle = File.OpenRead(info.FullName);
        var stamp = SourceStamp.Read(fileHandle);
        if (paths.Add(stamp.Identity)) Jobs.Add(new(++sequence, info.FullName, stamp.Bytes) { Stamp = stamp });
        Refresh();
    }
    public void RemoveSelected()
    {
        foreach (var job in Jobs.Where(j => j.Selected && (j.Ready || j.Done)).ToArray())
        {
            paths.Remove(job.Stamp!.Identity);
            Jobs.Remove(job);
        }
        Refresh();
    }
    public void Stop() => session?.Cancel();
    public async Task Run(string? destination)
    {
        if (!CanStart) return;
        using var cts = session = new();
        Refresh();
        try
        {
            while (!cts.IsCancellationRequested && Jobs.FirstOrDefault(j => j.Ready) is Job job)
            {
                void Report(Update update) { job.Current = update; job.Refresh(); Refresh(); }
                job.Detail = "";
                Report(new(Stage.Analyzing, 0));
                var progress = new Progress<Update>(u => { if (!job.Done && !job.Ready && session == cts) Report(u); });
                try
                {
                    job.Output = await Task.Run(async () =>
                    {
                        if (!File.Exists(job.Source)) throw new IOException("E001 원본 없음");
                        using var input = File.OpenRead(job.Source);
                        if (SourceStamp.Read(input) != job.Stamp) throw new IOException("E015 대기 중 원본이 변경되었습니다.");
                        return await encoder.Encode(job.Source, destination, ((IProgress<Update>)progress).Report, cts.Token);
                    });
                    job.Detail = $"VMAF {job.Output.Vmaf:F2}   SSIM {job.Output.Ssim:F5}";
                    Report(new(Stage.Completed, 100));
                }
                catch (OperationCanceledException) when (cts.IsCancellationRequested) { Report(new(Stage.Cancelled, 0)); }
                catch (Exception ex)
                {
                    job.Detail = ex.Message;
                    Report(new(ex is Skip ? Stage.Skipped : Stage.Failed, job.Current.Percent));
                }
                Log(job);
            }
        }
        finally { session = null; Refresh(); }
    }
    static void Log(Job job)
    {
        try
        {
            var dir = Directory.CreateDirectory(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DIMEncode"));
            var file = new FileInfo(Path.Combine(dir.FullName, "jobs.log"));
            if (file.Exists && file.Length > 1_000_000)
            {
                var backup = file.FullName + ".1";
                if (File.Exists(backup)) File.Replace(file.FullName, backup, null);
                else file.MoveTo(backup);
            }
            var code = job.Detail.StartsWith("E") && job.Detail.Length >= 4 ? job.Detail.Substring(0, 4) : "";
            File.AppendAllText(Path.Combine(dir.FullName, "jobs.log"), $"{DateTimeOffset.Now:O} #{job.Number} {job.State} {code} {job.Output?.Vmaf} {job.Output?.Ssim}\n");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
