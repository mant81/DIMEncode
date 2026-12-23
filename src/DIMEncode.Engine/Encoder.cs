using System.Globalization;
using System.Security.Cryptography;
using DIMEncode.Core;

namespace DIMEncode.Engine;

public sealed class Encoder(string binaries) : IEncoder
{
    private static async Task<byte[]> HashFile(Stream file, CancellationToken token)
    {
        using var sha = SHA256.Create();
        byte[] buffer = new byte[81920];
        int count;
        while ((count = await file.ReadAsync(buffer, 0, buffer.Length, token)) > 0)
            sha.TransformBlock(buffer, 0, count, buffer, 0);
        sha.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
        return sha.Hash!;
    }

    public async Task<Result> Encode(string source, string? destination, Action<Update> report, CancellationToken token)
    {
        if (!File.Exists(source)) throw new FileNotFoundException("E001 원본 없음");
        if (!Path.GetExtension(source).Equals(".mp4", StringComparison.OrdinalIgnoreCase)) throw new Skip("E002 MP4 파일만 지원합니다.");
        using var locked = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        var original = await HashFile(locked, token);
        var folder = Directory.CreateDirectory(destination ?? Path.Combine(Path.GetDirectoryName(source)!, "compressed")).FullName;
        var drive = new DriveInfo(Path.GetPathRoot(folder)!);
        if (drive.AvailableFreeSpace < locked.Length) throw new IOException("E012 저장 공간 부족");
        var work = Path.Combine(folder, ".dimencode-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(work)) throw new IOException("E018 작업 폴더 충돌");
        Directory.CreateDirectory(work);
        var owned = new HashSet<string>();
        var tools = new Tools(binaries, work, token);
        var stem = Path.GetFileNameWithoutExtension(source);

        try
        {
            var probe = await tools.Run(true, "E004", ["probe", source]);
            var fields = probe.Trim().Split(' ');
            if (fields.Length != 2 || !int.TryParse(fields[0], out int frames) || frames <= 0 ||
                !uint.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out uint bitrate) || bitrate < 100)
                throw new IOException("E004 MP4 프레임 수 또는 비트레이트 오류");
            report(new(Stage.Optimizing, 3));
            // Target only the video payload. AAC samples are copied unmodified.
            uint[] levels = [55, 75, 90];
            for (int i = 0; i < levels.Length; i++)
            {
                int attempt = i + 1;
                var stage = attempt == 1 ? Stage.Compressing : Stage.Retrying;
                report(new(stage, 10, attempt));
                var video = Path.Combine(work, $"{i}.video.mp4");
                var path = Path.Combine(work, $"{i}.partial.mp4");
                if (File.Exists(video) || File.Exists(path)) throw new IOException("E018 임시 경로 충돌");
                owned.Add(video);
                owned.Add(path);
                await tools.Run(false, "E006", ["encode", source, video, (bitrate * (long)levels[i] / 100).ToString(CultureInfo.InvariantCulture)], line =>
                {
                    if (line.StartsWith("frame=") && int.TryParse(line.Substring(6), out var frame))
                        report(new(stage, 10 + 78 * Math.Min(1, Math.Max(0, (double)frame / frames)), attempt));
                });
                report(new(Stage.Validating, 90, attempt));
                if (new FileInfo(video).Length == 0) throw new IOException("E007 빈 영상 파일");
                await tools.Run(true, "E011", ["mux", source, video, path]);
                File.Delete(video);
                using var guard = File.OpenRead(path);
                var bytes = guard.Length;
                if (bytes == 0) throw new IOException("E007 빈 결과 파일");
                report(new(Stage.Validating, 95, attempt));
                var scores = Scores.Parse(await tools.Run(false, "E008", ["quality", source, path]), frames);
                if (!scores.Pass)
                {
                    guard.Dispose();
                    File.Delete(path);
                    if (i + 1 == levels.Length) throw new Skip($"E009 화질 미달 (VMAF {scores.Vmaf:F2}, SSIM {scores.Ssim:F5})");
                    continue;
                }
                if (bytes > locked.Length * .95m) throw new Skip("절감률 5% 미만");
                report(new(Stage.Validating, 99, attempt));
                using var check = File.OpenRead(source);
                var hash = await HashFile(check, token);
                if (!original.SequenceEqual(hash)) throw new IOException("E015 원본 변경 감지");
                guard.Dispose();
                for (int n = 0; ; n++)
                {
                    token.ThrowIfCancellationRequested();
                    var final = Path.Combine(folder, stem + (n == 0 ? "" : $" ({n})") + ".mp4");
                    try { File.Move(path, final); owned.Remove(path); }
                    catch (IOException) when (File.Exists(final)) { continue; }

                    return new(final, bytes, scores.Vmaf, scores.Ssim);
                }
            }
            throw new Skip("E009 화질 미달");
        }
        finally
        {
            // Leave unfamiliar files alone, including after a failed cleanup.
            try
            {
                if (!File.GetAttributes(work).HasFlag(FileAttributes.ReparsePoint))
                {
                    foreach (var file in owned) File.Delete(file);
                    Directory.Delete(work, false);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
