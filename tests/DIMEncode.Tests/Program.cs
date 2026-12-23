using DIMEncode.Core;
using DIMEncode.Engine;
using System.Security.Cryptography;

static void Check(bool result, string message)
{
    if (!result) throw new Exception(message);
    Console.WriteLine("PASS " + message);
}
var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")));
try
{
    var fake = new Fake();
    var queue = new QueueManager(fake);
    for (int i = 0; i < 1000; i++)
    {
        var path = Path.Combine(temp.FullName, i + ".mp4");
        File.WriteAllText(path, "test");
        queue.Add(path);
        queue.Add(path);
    }
    Check(queue.Jobs.Count == 1000, "1000 unique jobs");
    var run = queue.Run(null);
    await fake.Started.Task;
    queue.Jobs[0].Selected = true;
    queue.RemoveSelected();
    queue.Stop();
    await run;
    Check(queue.Jobs[0].State == Stage.Cancelled && queue.Overall == 0, "cancel and retain active");
    await queue.Run(null);
    Check(fake.Order.SequenceEqual(Enumerable.Range(0, 1000)) && fake.Peak == 1 && queue.Overall == 100 && queue.Jobs[1].State == Stage.Failed && queue.Jobs[2].State == Stage.Skipped, "FIFO, restart, error isolation");
    var changed = new QueueManager(fake);
    changed.Add(queue.Jobs[0].Source);
    File.AppendAllText(queue.Jobs[0].Source, "changed");
    await changed.Run(null);
    Check(changed.Jobs[0].State == Stage.Failed && changed.Jobs[0].Detail.StartsWith("E015"), "queued source replacement");
    if (args.Length == 0) return;
    var encoder = new Encoder(Path.GetFullPath(args[0]));
    if (args.Length > 2 && args[2].Length > 0)
    {
        var unsupported = Path.Combine(temp.FullName, "unsupported.mp4");
        File.Copy(args[2], unsupported);
        try
        {
            await encoder.Encode(unsupported, null, _ => throw new Exception("unsupported input reached encoding"), default);
            throw new Exception("unsupported input accepted");
        }
        catch (Skip ex) when (ex.Message.StartsWith("E014"))
        {
            Check(!Directory.EnumerateFileSystemEntries(Path.Combine(temp.FullName, "compressed")).Any(), "unsupported codec skipped safely");
        }
    }
    var source = Path.Combine(temp.FullName, "한글 & (1).mp4");
    File.Copy(args[1], source);
    byte[] Hash() { using var sha = SHA256.Create(); return sha.ComputeHash(File.ReadAllBytes(source)); }
    var before = Hash();
    var output = Directory.CreateDirectory(Path.Combine(temp.FullName, "compressed"));
    var collision = Path.Combine(output.FullName, Path.GetFileName(source));
    File.WriteAllText(collision, "preserve");
    using var cancel = new CancellationTokenSource();
    try
    {
        await encoder.Encode(source, null, u => { if (u.Stage == Stage.Validating) cancel.Cancel(); }, cancel.Token);
        throw new Exception("cancel ignored");
    }
    catch (OperationCanceledException) { Check(output.GetFileSystemInfos().Length == 1, "cancel cleanup"); }
    if (args.Length > 3)
    {
        try { await encoder.Encode(source, null, _ => { }, default); throw new Exception("invalid output accepted"); }
        catch (Exception ex) when ((ex is IOException or Skip) && ex.Message.StartsWith(args[3]))
        {
            Check(output.GetFileSystemInfos().Length == 1 && before.SequenceEqual(Hash()), args[3] + " failure cleanup");
        }
        return;
    }
    var result = await encoder.Encode(source, null, Console.WriteLine, default);
    Check(result.Vmaf >= 97 && result.Ssim >= .99 && result.Bytes <= new FileInfo(source).Length * .95 && File.Exists(result.Path), result.ToString());
    Check(before.SequenceEqual(Hash()) && File.ReadAllText(collision) == "preserve" && output.GetFileSystemInfos().Length == 2, "original hash, collision and cleanup");
    try { await encoder.Encode(queue.Jobs[0].Source, null, _ => { }, default); throw new Exception("corruption accepted"); }
    catch (IOException e) when (e.Message.StartsWith("E004")) { Check(true, "corrupt input"); }
}
finally { temp.Delete(true); }

class Fake : IEncoder
{
    public TaskCompletionSource<bool> Started = new(TaskCreationOptions.RunContinuationsAsynchronously);
    public List<int> Order = [];
    int active;
    public int Peak;
    public async Task<Result> Encode(string source, string? destination, Action<Update> report, CancellationToken token)
    {
        if (Started.TrySetResult(true)) await Task.Delay(-1, token);
        Peak = Math.Max(Peak, ++active);
        try
        {
            var n = int.Parse(Path.GetFileNameWithoutExtension(source));
            Order.Add(n);
            if (n == 1) throw new IOException();
            if (n == 2) throw new Skip("unsupported");
            return new(source, 1, 99, 1);
        }
        finally { active--; }
    }
}
