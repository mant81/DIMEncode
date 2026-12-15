using System.Globalization;
using System.Security.Cryptography;
using DIMEncode.Core;

namespace DIMEncode.Engine;

public sealed class Encoder(string binaries) : IEncoder
{
    public async Task<Result> Encode(string source, string? destination, Action<Update> report, CancellationToken token)
    {
        if (!File.Exists(source)) throw new FileNotFoundException("E001 원본 없음");
        if (!Path.GetExtension(source).Equals(".mp4", StringComparison.OrdinalIgnoreCase)) throw new Skip("E002 MP4 파일만 지원합니다.");
        await using var locked = File.Open(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        var original = await SHA256.HashDataAsync(locked, token);
        var folder = Directory.CreateDirectory(destination ?? Path.Combine(Path.GetDirectoryName(source)!, "compressed")).FullName;
        var drive = new DriveInfo(Path.GetPathRoot(folder)!);
        if (drive.AvailableFreeSpace < locked.Length) throw new IOException("E012 저장 공간 부족");
        var work = Path.Combine(folder, ".dimencode-" + Guid.NewGuid().ToString("N"));
        if (Directory.Exists(work)) throw new IOException("E018 작업 폴더 충돌");
        Directory.CreateDirectory(work);
        var owned = new HashSet<string>();
        var tools = new Tools(binaries, work, token);
        var validator = new Validation(tools, work, owned, token);
        var stem = Path.GetFileNameWithoutExtension(source);

        try
        {
            var media = await Media.Read(tools, source);
            var before = await validator.Inspect(source, media, "E003");
            report(new(Stage.Optimizing, 3));
            int[] levels = [24, 18, 12];
            string[] Settings(int crf) => ["-c:v:0","libsvtav1","-crf",crf.ToString(),"-preset","6","-pix_fmt:v:0","yuv420p",
                "-fps_mode:v:0","passthrough","-enc_time_base:v:0","demux","-video_track_timescale",media.Scale];
            int choice = 0;
            if (media.Seconds > 6)
            {
                foreach (var offset in new[] { 0, (media.Seconds - 2) / 2, media.Seconds - 2 })
                {
                    string[] seek = ["-ss", offset.ToString("F6", CultureInfo.InvariantCulture), "-t", "2"];
                    while (true)
                    {
                        var sample = Path.Combine(work, Guid.NewGuid() + ".mp4");
                        owned.Add(sample);
                        await tools.Run(false, "E006", [.. seek, "-i", source, "-map", "0:v:0", .. Settings(levels[choice]), sample]);
                        var trial = await validator.Compare(source, sample, null, seek);
                        if (trial.Pass || choice == levels.Length - 1) break;
                        choice++;
                    }
                }
            }
            for (int i = choice; i < levels.Length; i++)
            {
                int attempt = i - choice + 1;
                var stage = attempt == 1 ? Stage.Compressing : Stage.Retrying;
                report(new(stage, 10, attempt));
                var path = Path.Combine(work, $"{stem}.partial.{Guid.NewGuid():N}.mp4");
                if (File.Exists(path)) throw new IOException("E018 임시 경로 충돌");
                owned.Add(path);

                await tools.Run(false, "E006", ["-noautorotate","-i",source,"-map","0","-map_metadata","0","-map_chapters","0","-c","copy",
                    ..Settings(levels[i]),"-movflags","+faststart","-progress","pipe:1","-nostats",path], line =>
                    {
                        if (line.StartsWith("out_time_us=") && long.TryParse(line.AsSpan(12), out var us))
                            report(new(stage, 10 + 80 * Math.Clamp(us / 1e6 / media.Seconds, 0, 1), attempt));
                    });
                report(new(Stage.Validating, 90, attempt));
                using var guard = File.OpenRead(path);
                var bytes = guard.Length;
                if (bytes == 0) throw new IOException("E007 빈 결과 파일");
                var output = await Media.Read(tools, path);
                if (media.Video != output.Video || media.Chapters != output.Chapters) throw new IOException("E010 영상 정보 또는 챕터 불일치");
                var after = await validator.Inspect(path, output, "E008");
                if (before.Frames != after.Frames || before.Times != after.Times) throw new IOException("E010 프레임 시각 불일치");
                if (media.Tracks != output.Tracks || before.Packets != after.Packets) throw new IOException("E011 오디오 또는 자막 불일치");
                report(new(Stage.Validating, 95, attempt));
                var scores = await validator.Compare(source, path, before.Frames, []);
                if (!scores.Pass)
                {
                    guard.Dispose(); File.Delete(path);
                    if (i + 1 == levels.Length) throw new Skip($"E009 화질 미달 (VMAF {scores.Vmaf:F2}, SSIM {scores.Ssim:F5})");
                    continue;
                }
                if (bytes > locked.Length * .95m) throw new Skip("절감률 5% 미만");
                report(new(Stage.Validating, 99, attempt));
                await using var check = File.OpenRead(source);
                var hash = await SHA256.HashDataAsync(check, token);
                if (!original.SequenceEqual(hash)) throw new IOException("E015 원본 변경 감지");
                guard.Dispose();
                for (int n = 0; ; n++)
                {
                    token.ThrowIfCancellationRequested();
                    var final = Path.Combine(folder, stem + (n == 0 ? "" : $" ({n})") + ".mp4");
                    try { File.Move(path, final, false); owned.Remove(path); }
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
