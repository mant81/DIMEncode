using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DIMEncode.Core;

internal record SourceStamp(long Bytes, DateTime Written, string Identity)
{
    public static SourceStamp Read(FileStream file)
    {
        var identity = file.Name;
        if (Environment.OSVersion.Platform == PlatformID.Win32NT)
        {
            if (!GetFileInformationByHandle(file.SafeFileHandle, out var data))
                throw new IOException("E013 원본 파일 정보를 읽을 수 없습니다.");
            identity = $"{data.Volume}:{data.High}:{data.Low}";
            return new(file.Length, DateTime.FromFileTimeUtc(data.Written), identity);
        }
        return new(file.Length, File.GetLastWriteTimeUtc(file.Name), identity);
    }

    [StructLayout(LayoutKind.Explicit, Size = 52)]
    struct FileInformation
    {
        [FieldOffset(20)] public long Written;
        [FieldOffset(28)] public uint Volume;
        [FieldOffset(44)] public uint High;
        [FieldOffset(48)] public uint Low;
    }
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool GetFileInformationByHandle(SafeFileHandle file, out FileInformation data);
}
