// ============================================================
// VlcStart.cs
// ------------------------------------------------------------
// What has to be in place before VLC is first used, whichever part of
// the app uses it first: Rip mode's player (DiscPlayer) or the play
// window (PlayWindow). VLC's Blu-ray library takes its settings when it
// loads, so setting them later, from the player alone, would leave
// Blu-ray picks without the log they are decided from.
// ============================================================

using System.IO;
using LibVLCSharp.Shared;

namespace TranscodeTools;

internal static class VlcStart
{
    private static bool _ready;

    // libbluray's debug log goes in the app's folder, beside the exe (the
    // app is portable, group M). libbluray takes the path as ANSI text, so
    // a folder name outside the system code page would not reach it.
    public static string BdLogPath => Path.Combine(App.DataFolder, "bd_debug.log");

    // Call on the UI thread before making a LibVLC. Throws when VLC's files
    // aren't there or the old log can't be cleared.
    public static void Prepare()
    {
        if (_ready) return;
        BdLogReader.TurnOnLog(BdLogPath);
        JavaRuntime.PassToVlc();
        Core.Initialize(FindLibVlcFolder());
        _ready = true;
    }

    // Core.Initialize() alone only looks beside the exe (AppContext.BaseDirectory). A single-file
    // publish unpacks VLC to a temp folder instead, so after the exe's folder also look through the
    // native DLL search directories .NET reports. Core.Initialize(dir) wants the folder that holds
    // libvlc.dll itself.
    private static string FindLibVlcFolder()
    {
        var searched = new[] { AppContext.BaseDirectory }
            .Concat(((string?)AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") ?? "")
                .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            .ToArray();
        foreach (var dir in searched)
        {
            var folder = Path.Combine(dir, "libvlc", "win-x64");
            if (File.Exists(Path.Combine(folder, "libvlc.dll")))
                return folder;
        }
        throw new InvalidOperationException(
            $"libvlc\\win-x64\\libvlc.dll not found in the exe folder or any native DLL search directory: {string.Join("; ", searched)}");
    }
}
