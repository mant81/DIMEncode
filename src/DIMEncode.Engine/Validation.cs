using System.Globalization;

namespace DIMEncode.Engine;

internal record Scores(double Vmaf, double Ssim, double MinVmaf, double MinSsim)
{
    public bool Pass => Vmaf >= 97 && Ssim >= .99 && MinVmaf >= 90 && MinSsim >= .95;

    public static Scores Parse(string line, int expected)
    {
        var fields = line.Trim().Split(' ');
        if (fields.Length != 5 || !int.TryParse(fields[0], out int count))
            throw new IOException("E008 화질 보고서 형식 오류");
        if (count != expected) throw new IOException("E010 화질 비교 프레임 수 오류");

        double Read(int index, double min, double max)
        {
            if (!double.TryParse(fields[index], NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                || double.IsNaN(value) || value < min || value > max)
                throw new IOException("E008 화질 지표 범위 오류");
            return value;
        }
        var meanV = Read(1, 0, 100);
        var meanS = Read(2, -1, 1);
        return new(meanV, meanS, Read(3, 0, meanV), Read(4, -1, meanS));
    }
}
