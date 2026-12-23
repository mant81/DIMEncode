using System.Diagnostics;
using System.Text;
using DIMEncode.Core;

namespace DIMEncode.Engine;

internal sealed class Tools(string bin, string work, CancellationToken token)
{
    // Windows CRT parsing doubles backslashes before a quote or the closing delimiter.
    internal static string Quote(string arg)
    {
        var result = new StringBuilder("\"");
        int slashes = 0;
        foreach (char c in arg)
        {
            if (c == '\\') { slashes++; continue; }
            result.Append('\\', c == '"' ? 2 * slashes + 1 : slashes);
            result.Append(c);
            slashes = 0;
        }
        return result.Append('\\', slashes * 2).Append('"').ToString();
    }

    public Task<string> Run(bool mux, string code, string[] args, Action<string>? line = null)
    {
        var exe = Path.Combine(bin, (mux ? "mp4-h264" : "mf-h264") + (Environment.OSVersion.Platform == PlatformID.Win32NT ? ".exe" : ""));
        if (!File.Exists(exe)) throw new IOException($"E019 엔진 파일 없음: {exe}");
        return Execute();
        async Task<string> Execute()
        {
            token.ThrowIfCancellationRequested();
            using var p = new Process
            {
                StartInfo = new(exe)
                {
                    WorkingDirectory = work,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardError = true,
                    RedirectStandardOutput = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                }
            };
            p.StartInfo.Arguments = string.Join(" ", args.Select(Quote));
            using var job = ProcessJob.Start(p);
            void Kill() { job?.Dispose(); try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { } }
            using var timeout = new CancellationTokenSource(TimeSpan.FromHours(24));
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(token, timeout.Token);
            using var registration = cancel.Token.Register(Kill);
            var errors = new StringBuilder();
            async Task ReadErrors()
            {
                while (await p.StandardError.ReadLineAsync() is string s)
                    if (errors.Length < 4096) errors.AppendLine(s);
            }
            var read = ReadErrors();
            var output = new StringBuilder();
            try
            {
                while (await p.StandardOutput.ReadLineAsync() is string s)
                    if (line == null) output.AppendLine(s); else line(s);
            }
            catch { Kill(); throw; }
            finally { await Task.Run(p.WaitForExit); await read; }
            token.ThrowIfCancellationRequested();
            if (timeout.IsCancellationRequested) throw new TimeoutException("E017 작업 시간 초과");
            if (p.ExitCode == 14) throw new Skip($"E014 지원하지 않는 입력 형식 {errors}");
            if (p.ExitCode != 0) throw new IOException($"{code} {Path.GetFileName(exe)} ({p.ExitCode}) {errors}");
            return output.ToString();
        }
    }
}
