using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace DIMEncode.Engine;

// .NET Framework's Process.Kill only stops one process. The job also owns descendants.
internal static class ProcessJob
{
    const int ExtendedLimitInformation = 9;
    const uint KillOnJobClose = 0x2000;

    // JOBOBJECT_EXTENDED_LIMIT_INFORMATION layout for the x64 build.
    [StructLayout(LayoutKind.Explicit, Size = 144)]
    struct Limits
    {
        [FieldOffset(16)] public uint Flags;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateJobObject(IntPtr attributes, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetInformationJobObject(SafeFileHandle job, int type, ref Limits limits, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool AssignProcessToJobObject(SafeFileHandle job, IntPtr process);

    public static SafeFileHandle? Start(Process process)
    {
        if (Environment.OSVersion.Platform != PlatformID.Win32NT)
        {
            process.Start();
            return null;
        }
        var job = CreateJobObject(IntPtr.Zero, null);
        try
        {
            var limits = new Limits { Flags = KillOnJobClose };
            if (job.IsInvalid || !SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<Limits>()))
                throw new Win32Exception(Marshal.GetLastWin32Error());
            process.Start();
            if (!AssignProcessToJobObject(job, process.Handle))
            {
                var error = Marshal.GetLastWin32Error();
                if (!process.HasExited)
                {
                    process.Kill();
                    process.WaitForExit();
                    throw new Win32Exception(error);
                }
            }
            return job;
        }
        catch { job.Dispose(); throw; }
    }
}
