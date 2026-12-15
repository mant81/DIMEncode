using System.Diagnostics;
using System.Text;
using DIMEncode.Core;

namespace DIMEncode.Engine;

internal sealed class Tools(string bin, string work, CancellationToken token)
{
    public Task<string> Probe(string path) => Run(true, "E004", ["-show_format", "-show_streams", "-show_chapters", "-of", "json", path]);
    public Task<string> Run(bool probe, string code, string[] args, Action<string>? line = null)
    {
        var exe = Path.Combine(bin, (probe ? "ffprobe" : "ffmpeg") + (OperatingSystem.IsWindows() ? ".exe" : ""));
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
            foreach (var arg in new[] { "-v", "error", "-protocol_whitelist", "file,pipe" }.Concat(probe ? Array.Empty<string>() : ["-nostdin", "-n", "-xerror"]).Concat(args))
                p.StartInfo.ArgumentList.Add(arg);
            p.StartInfo.Environment["SVT_LOG"] = "1";
            p.Start();
            void Kill() { try { if (!p.HasExited) p.Kill(true); } catch (InvalidOperationException) { } }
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
            finally { await p.WaitForExitAsync(); await read; }
            token.ThrowIfCancellationRequested();
            if (timeout.IsCancellationRequested) throw new TimeoutException("E017 작업 시간 초과");
            if (p.ExitCode != 0 || errors.Length > 0) throw new IOException($"{code} {Path.GetFileName(exe)} ({p.ExitCode}) {errors}");
            return output.ToString();
        }
    }
}
