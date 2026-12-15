using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using DIMEncode.Core;

namespace DIMEncode.Engine;

internal record Media(double Seconds, string Scale, string Video, string Tracks, string Chapters, int Others)
{
    static string Field(JsonElement item, string key) => item.TryGetProperty(key, out var v) ? v.ToString() : "";
    static string Fields(JsonElement item, string keys) => string.Join('|', keys.Split(' ').Select(k => Field(item, k)));
    public static async Task<Media> Read(Tools tools, string file)
    {
        using var json = JsonDocument.Parse(await tools.Probe(file));
        var root = json.RootElement;
        var streams = root.GetProperty("streams").EnumerateArray().ToArray();
        var videos = streams.Where(s => Field(s, "codec_type") == "video").ToArray();
        if (videos.Length != 1 || streams.Any(s => Field(s, "codec_type") is not ("audio" or "video" or "subtitle")))
            throw new Skip("E014 단일 영상과 오디오·자막만 지원합니다.");
        var v = videos[0];
        // Keep the accepted tracks aligned with scripts/windows-engine/build-ffmpeg.
        if (Field(v, "codec_name") is not ("h264" or "mpeg4" or "av1"))
            throw new Skip("E014 이 빌드는 H.264, MPEG-4 Part 2, AV1 영상만 지원합니다.");
        if (streams.Any(s => Field(s, "codec_type") == "audio" && Field(s, "codec_name") != "aac"))
            throw new Skip("E014 이 빌드에서 검증 가능한 오디오는 AAC입니다.");
        if (Field(v, "pix_fmt") != "yuv420p" || Field(v, "color_transfer") is not ("" or "bt709" or "smpte170m")
            || Field(v, "color_primaries") == "bt2020" || v.TryGetProperty("side_data_list", out _)
            || Field(v, "start_pts") != "0" || Field(v.GetProperty("disposition"), "attached_pic") != "0"
            || !Field(root.GetProperty("format"), "format_name").Split(',').Contains("mp4"))
            throw new Skip("E014 보존 여부를 확인할 수 없는 형식, 색상, 회전 또는 시작 시각입니다.");
        if (!double.TryParse(Field(v, "duration"), CultureInfo.InvariantCulture, out var duration) || !double.IsFinite(duration) || duration <= 0)
            throw new Skip("E014 재생 시간을 확인할 수 없습니다.");
        var scale = Field(v, "time_base").Split('/');
        if (scale.Length != 2 || scale[0] != "1" || !int.TryParse(scale[1], out var ticks) || ticks <= 0)
            throw new Skip("E014 지원하지 않는 시간 단위입니다.");
        var tracks = streams.Where(s => Field(s, "codec_type") != "video").Select(s =>
            Fields(s, "index codec_type codec_name sample_rate channels channel_layout time_base start_pts duration_ts disposition")
            + (s.TryGetProperty("tags", out var tags) ? Field(tags, "language") : ""));
        return new(duration, scale[1], Fields(v, "width height pix_fmt sample_aspect_ratio display_aspect_ratio color_space color_transfer color_primaries chroma_location time_base duration_ts")
            + "|" + (Field(v, "color_range") == "" ? "tv" : Field(v, "color_range")), string.Join(';', tracks), root.GetProperty("chapters").ToString(), streams.Length - 1);
    }
}

internal record Fingerprint(int Frames, string Times, string Packets);
internal record Scores(double Vmaf, double Ssim, double MinVmaf, double MinSsim)
{
    public bool Pass => Vmaf >= 97 && Ssim >= .99 && MinVmaf >= 90 && MinSsim >= .95;
}

internal sealed class Validation(Tools tools, string work, HashSet<string> owned, CancellationToken token)
{
    public async Task<Fingerprint> Inspect(string file, Media media, string code)
    {
        await tools.Run(false, code, ["-err_detect", "explode", "-i", file, "-map", "0:v", "-map", "0:a?", "-f", "null", "-"]);
        using var times = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        using var packets = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        int count = 0;
        long last = -1;
        await tools.Run(true, code, ["-select_streams", "v:0", "-show_entries", "frame=pts", "-of", "default=nw=1", file], s =>
        {
            if (!s.StartsWith("pts=")) return;
            if (!long.TryParse(s.AsSpan(4), out var pts) || pts <= last) throw new IOException("E010 프레임 시각 오류");
            last = pts;
            times.AppendData(BitConverter.GetBytes(pts));
            count++;
        });
        if (count == 0) throw new IOException("E010 프레임 없음");
        if (media.Others > 0)
            foreach (var type in new[] { "a", "s" })
                await tools.Run(true, code, ["-select_streams", type, "-show_packets", "-show_data_hash", "sha256", "-show_entries", "packet=stream_index,pts,dts,duration,data_hash", "-of", "compact", file],
                    s => packets.AppendData(Encoding.UTF8.GetBytes(s + "\n")));
        return new(count, Convert.ToHexString(times.GetHashAndReset()), Convert.ToHexString(packets.GetHashAndReset()));
    }

    public async Task<Scores> Compare(string source, string output, int? expected, string[] seek)
    {
        var log = Guid.NewGuid().ToString("N") + ".xml";
        owned.Add(Path.Combine(work, log));
        await tools.Run(false, "E019", ["-i",output,..seek,"-i",source,"-filter_complex",
            $"[0:v]setpts=PTS-STARTPTS[d];[1:v]setpts=PTS-STARTPTS[r];[d][r]libvmaf=feature=name=float_ssim:log_path={log}:shortest=1",
            "-an","-f","null","-"]);
        using var reader = XmlReader.Create(Path.Combine(work, log));
        double v = 0, s = 0, minV = 100, minS = 1;
        int frames = 0;
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element || reader.Name != "frame") continue;
            token.ThrowIfCancellationRequested();
            double Value(string key) => double.Parse(reader.GetAttribute(key)!, CultureInfo.InvariantCulture);
            double a = Value("vmaf"), b = Value("float_ssim");
            if (!double.IsFinite(a) || !double.IsFinite(b)) throw new Skip("E014 화질 측정 불가");
            v += a; s += b; minV = Math.Min(a, minV); minS = Math.Min(b, minS); frames++;
        }
        if (frames == 0 || expected != null && frames != expected) throw new IOException("E010 화질 비교 프레임 수 오류");
        return new(v / frames, s / frames, minV, minS);
    }
}
