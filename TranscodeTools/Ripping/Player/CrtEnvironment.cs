// ============================================================
// CrtEnvironment.cs
// ------------------------------------------------------------
// Sets an environment variable where VLC's plugins read theirs: the C
// runtime's own copy (msvcrt.dll for VLC 3.0.24). .NET's
// Environment.SetEnvironmentVariable doesn't reach that copy once the
// runtime is loaded. For this run of the app only; nothing in Windows
// changes. Set before LibVLC is created.
// ============================================================

using System.Runtime.InteropServices;

namespace TranscodeTools;

internal static class CrtEnvironment
{
    [DllImport("msvcrt.dll", CallingConvention = CallingConvention.Cdecl, CharSet = CharSet.Ansi)]
    private static extern int _putenv(string envString);

    public static void Set(string name, string value)
    {
        if (_putenv($"{name}={value}") != 0)
            throw new InvalidOperationException($"_putenv failed for {name}");
    }
}
