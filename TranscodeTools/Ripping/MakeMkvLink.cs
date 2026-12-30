// ============================================================
// MakeMkvLink.cs
// ------------------------------------------------------------
// The connection to `makemkvcon guiserver`, the mode MakeMKV's own
// window runs it in (MakeMkvSession is what uses it). makemkvcon stays
// running and takes one command at a time through a block of shared
// memory; two semaphores say whose turn it is.
//
// MakeMKV doesn't document any of this. The code is our own, written
// from the protocol as two open projects describe it:
//   makemkvcon-guiserver (MIT)   github.com/dan-riley/makemkvcon-guiserver
//   MakeMKVKit (Apache-2.0)      github.com/project-smd/MakeMKVKit
// The command numbers are those of MakeMKV's aproxy.h, which is in the
// public domain. Measured with MakeMKV 2.1.0, 2026-12-15.
//
// Starting it: `makemkvcon guiserver A0001+shm` prints "A0001:<handle>$".
// A0001 is the version of the protocol, so a MakeMKV that changes it is
// refused here rather than misread. The handle, in hex written with the
// letters a to p, is the shared memory, which makemkvcon has already
// opened in this process; so are the semaphores, whose handles it holds.
//
// The block: command word, flags, two unused words, 32 arguments, then
// text. The command word is command << 24 | arguments << 16 | text bytes.
// ============================================================

using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace TranscodeTools;

// Calls go to MakeMKV. The callbacks, from 192 on, come back from it
// before it answers a call with Return.
internal enum MakeMkvCommand : byte
{
    None = 0, Return = 1, ClientDone = 2, SignalExit = 3, OnIdle = 4,
    SetOutputFolder = 16, UpdateAvailableDrives = 17, OpenFile = 18,
    SaveAllSelectedTitles = 23, GetItemState = 24, SetItemState = 25, GetItemInfo = 26,
    SetSettingInt = 29, GetAppString = 32,

    EnterJob = 192, LeaveJob = 193, UpdateDrive = 194, CurrentBar = 195, TotalBar = 196,
    CurrentName = 197, TotalName = 198, CurrentInfo = 199, Message = 200, Exit = 201,
    DiscInfo = 202, TitleInfo = 203, TrackInfo = 204, ChapterInfo = 205, Question = 206,
    FatalError = 224, OutOfMemory = 225,
}

internal sealed record MakeMkvFrame(MakeMkvCommand Command, uint[] Args, byte[] Data)
{
    // Titles and tracks are known by a 64-bit handle, sent as two arguments.
    public ulong Handle(int index) => Args[index] | ((ulong)Args[index + 1] << 32);

    // The text, up to its first NUL.
    public string Text
    {
        get
        {
            var end = Array.IndexOf(Data, (byte)0);
            return Encoding.UTF8.GetString(Data, 0, end < 0 ? Data.Length : end);
        }
    }
}

internal sealed class MakeMkvLink : IDisposable
{
    private const string ProtocolVersion = "A0001";

    private const int FlagsOffset = 4;
    private const int ArgsOffset  = 16;
    private const int TextOffset  = 144;
    private const int BlockSize   = 65536;

    private const int StartFlag       = 0x01000000;
    private const int ExitFlag        = 0x02000000;
    private const int OutOfMemoryFlag = 0x04000000;

    private const uint ReadWrite = 6;
    private const uint Signalled = 0;
    private const uint TimedOut  = 0x102;
    private const uint PollMs    = 100;

    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan ExitTimeout    = TimeSpan.FromSeconds(5);

    private readonly Process _process;
    private readonly ProcessJob _job;
    private readonly CancellationToken _token;
    private readonly SafeFileHandle _section;
    private readonly SafeFileHandle _toMakeMkv;
    private readonly SafeFileHandle _fromMakeMkv;
    private readonly IntPtr _block;

    // Starts makemkvcon and connects. Throws MakeMkvException when it can't
    // be started or won't connect. `token` covers the link's whole life:
    // once cancelled, the next Receive ends makemkvcon and throws
    // OperationCanceledException. Whatever makemkvcon leaves running ends
    // with the link (ProcessJob).
    public static MakeMkvLink Connect(string makeMkvPath, TextWriter log, CancellationToken token)
    {
        var info = new ProcessStartInfo(makeMkvPath, new[] { "guiserver", $"{ProtocolVersion}+shm" })
        {
            RedirectStandardInput  = true,
            RedirectStandardOutput = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
        };

        Process process;
        try
        {
            process = Process.Start(info)!;
        }
        catch (Win32Exception ex)
        {
            throw new MakeMkvException($"MakeMKV could not be started from {makeMkvPath}: {ex.Message}");
        }

        var job = ProcessJob.Hold(process, "MakeMKV", log.WriteLine);
        try
        {
            return new MakeMkvLink(process, job, ReadAnswer(process, token), token);
        }
        catch
        {
            End(process);
            job.Dispose();
            throw;
        }
    }

    private MakeMkvLink(Process process, ProcessJob job, string answer, CancellationToken token)
    {
        _process = process;
        _job     = job;
        _token   = token;

        // "-" is MakeMKV refusing the connection.
        if (answer.Length == 0 || answer.Any(c => c is < 'a' or > 'p'))
            throw new MakeMkvException($"MakeMKV refused the connection (\"{answer}\")");

        _section = Owned(answer.Aggregate(0L, (value, letter) => value * 16 + (letter - 'a')));
        _block   = MapViewOfFile(_section, ReadWrite, 0, 0, UIntPtr.Zero);
        if (_block == IntPtr.Zero)
        {
            var reason = new Win32Exception(Marshal.GetLastWin32Error()).Message;
            _section.Dispose();
            throw new MakeMkvException($"MakeMKV's shared memory could not be opened: {reason}");
        }

        _toMakeMkv   = Owned(Marshal.ReadInt64(_block, ArgsOffset));
        _fromMakeMkv = Owned(Marshal.ReadInt64(_block, ArgsOffset + sizeof(long)));
        SetFlags(StartFlag);
    }

    private static SafeFileHandle Owned(long handle) => new(new IntPtr(handle), ownsHandle: true);

    public void Send(MakeMkvCommand command, uint[] args, byte[] data)
    {
        if (TextOffset + data.Length > BlockSize)
            throw new MakeMkvException("too much text to send to MakeMKV");

        for (int i = 0; i < args.Length; i++)
            Marshal.WriteInt32(_block, ArgsOffset + i * sizeof(uint), (int)args[i]);
        Marshal.Copy(data, 0, _block + TextOffset, data.Length);
        Marshal.WriteInt32(_block, (int)command << 24 | args.Length << 16 | data.Length);
        if (!ReleaseSemaphore(_toMakeMkv, 1, IntPtr.Zero))
            throw new MakeMkvException($"MakeMKV could not be signalled: {new Win32Exception(Marshal.GetLastWin32Error()).Message}");
    }

    // Waits for MakeMKV's next frame. The token is looked at before every
    // wait, not only after one that timed out: while it opens or saves,
    // MakeMKV answers so fast that none ever does (V-T1, 2026-12-15: Cancel
    // did nothing).
    public MakeMkvFrame Receive()
    {
        uint result;
        do
        {
            if (_token.IsCancellationRequested)
            {
                Kill(_process);
                _token.ThrowIfCancellationRequested();
            }
            result = WaitForSingleObject(_fromMakeMkv, PollMs);
            if (result == TimedOut && _process.HasExited)
                throw new MakeMkvException($"MakeMKV ended unexpectedly (exit code {_process.ExitCode})");
        }
        while (result == TimedOut);

        if (result != Signalled)
            throw new MakeMkvException("the wait for MakeMKV failed");
        if ((Marshal.ReadInt32(_block, FlagsOffset) & OutOfMemoryFlag) != 0)
            throw new MakeMkvException("MakeMKV ran out of memory");

        var word = (uint)Marshal.ReadInt32(_block);
        var args = new uint[word >> 16 & 0xFF];
        for (int i = 0; i < args.Length; i++)
            args[i] = (uint)Marshal.ReadInt32(_block, ArgsOffset + i * sizeof(uint));
        var data = new byte[word & 0xFFFF];
        Marshal.Copy(_block + TextOffset, data, 0, data.Length);
        return new MakeMkvFrame((MakeMkvCommand)(word >> 24), args, data);
    }

    public bool HasExited => _process.HasExited;

    public void Kill() => Kill(_process);

    public void Dispose()
    {
        SetFlags(ExitFlag | 1);
        End(_process);
        _job.Dispose();
        UnmapViewOfFile(_block);
        _section.Dispose();
        _toMakeMkv.Dispose();
        _fromMakeMkv.Dispose();
    }

    private void SetFlags(int flags) =>
        Marshal.WriteInt32(_block, FlagsOffset, Marshal.ReadInt32(_block, FlagsOffset) | flags);

    // What makemkvcon printed between "A0001:" and "$".
    private static string ReadAnswer(Process process, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(ConnectTimeout);

        var text   = new StringBuilder();
        var buffer = new char[1];
        try
        {
            while (process.StandardOutput.ReadAsync(buffer, limit.Token).AsTask().GetAwaiter().GetResult() == 1
                   && buffer[0] != '$')
                text.Append(buffer[0]);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            throw new MakeMkvException("MakeMKV did not answer");
        }

        var parts = text.ToString().Split(':', 2);
        return parts.Length == 2 && parts[0] == ProtocolVersion
            ? parts[1]
            : throw new MakeMkvException($"MakeMKV answered \"{text}\", not {ProtocolVersion}");
    }

    // Gives makemkvcon a moment to leave by itself, then ends it.
    private static void End(Process process)
    {
        if (!process.WaitForExit(ExitTimeout)) Kill(process);
        process.Dispose();
    }

    // Waits for it to be gone, so the caller can delete its files.
    private static void Kill(Process process)
    {
        process.Kill(entireProcessTree: true);
        process.WaitForExit();
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr MapViewOfFile(
        SafeFileHandle section, uint access, uint offsetHigh, uint offsetLow, UIntPtr size);

    [DllImport("kernel32.dll")]
    private static extern bool UnmapViewOfFile(IntPtr block);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool ReleaseSemaphore(SafeFileHandle semaphore, int count, IntPtr previous);

    [DllImport("kernel32.dll")]
    private static extern uint WaitForSingleObject(SafeFileHandle handle, uint milliseconds);
}
