// ============================================================
// ProcessJob.cs
// ------------------------------------------------------------
// Ties a tool's run and everything it starts together, so that all of
// it ends with the run (Andy, 2026-12-20 and 2026-12-23). It is a
// Windows job object: a process put in one brings the processes it
// starts later in with it, and closing the job ends whatever is left in
// it. Windows closes it too when the app ends, however it ends.
//
// Why: MakeMKV starts a java.exe for some Blu-rays, which can stay
// running after makemkvcon has gone (MARVEL_STUDIOS_THUNDERBOLTS_HD,
// 2026-12-20). One of them still had the app's Blu-ray log open after the
// app had closed, so the player could not start (2026-12-22).
//
// Used for MakeMKV's runs (MakeMkv, MakeMkvLink) and the Run window's
// tools (RunRemux), since one still writing after the app has gone would
// keep its unfinished file from being deleted at the next start
// (InterruptedJobs, 2026-12-29). A program the user works in, such as Subtitle Edit, is never put in one: it stays open
// until the user closes it.
// ============================================================

using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace TranscodeTools;

internal sealed class ProcessJob : IDisposable
{
    private const int  ExtendedLimitInformation = 9;
    private const uint KillOnJobClose           = 0x2000;

    private readonly SafeFileHandle _job;

    private ProcessJob(SafeFileHandle job) => _job = job;

    // Puts a process just started, `program`, in a job of its own. When Windows refuses,
    // `log` says so and the run goes on without one: it only loses the
    // clean-up after it. A process that has already ended has nothing to tie.
    public static ProcessJob Hold(Process process, string program, Action<string> log)
    {
        var job    = CreateJobObject(IntPtr.Zero, null);
        var limits = new ExtendedLimits { Basic = { LimitFlags = KillOnJobClose } };

        var held = !job.IsInvalid &&
                   SetInformationJobObject(job, ExtendedLimitInformation, ref limits, Marshal.SizeOf<ExtendedLimits>()) &&
                   AssignProcessToJobObject(job, process.SafeHandle);
        if (!held)
        {
            var reason = new Win32Exception(Marshal.GetLastWin32Error()).Message;
            if (!process.HasExited)
                log($"Anything {program} leaves running won't be ended after this run: {reason}");
        }
        return new ProcessJob(job);
    }

    // Ends whatever is still running in the job.
    public void Dispose() => _job.Dispose();

    // Windows' JOBOBJECT_BASIC_LIMIT_INFORMATION, IO_COUNTERS and
    // JOBOBJECT_EXTENDED_LIMIT_INFORMATION. Only LimitFlags is set.
    [StructLayout(LayoutKind.Sequential)]
    private struct BasicLimits
    {
        public long    PerProcessUserTimeLimit;
        public long    PerJobUserTimeLimit;
        public uint    LimitFlags;
        public UIntPtr MinimumWorkingSetSize;
        public UIntPtr MaximumWorkingSetSize;
        public uint    ActiveProcessLimit;
        public UIntPtr Affinity;
        public uint    PriorityClass;
        public uint    SchedulingClass;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct IoCounters
    {
        public ulong ReadOperations, WriteOperations, OtherOperations;
        public ulong ReadBytes, WriteBytes, OtherBytes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ExtendedLimits
    {
        public BasicLimits Basic;
        public IoCounters  Io;
        public UIntPtr     ProcessMemoryLimit;
        public UIntPtr     JobMemoryLimit;
        public UIntPtr     PeakProcessMemoryUsed;
        public UIntPtr     PeakJobMemoryUsed;
    }

    [DllImport("kernel32.dll", EntryPoint = "CreateJobObjectW", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeFileHandle CreateJobObject(IntPtr security, string? name);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetInformationJobObject(
        SafeFileHandle job, int kind, ref ExtendedLimits limits, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, SafeProcessHandle process);
}
