// ============================================================
// VlcStart.cs
// ------------------------------------------------------------
// What has to be in place before VLC is first used, whichever part of
// the app uses it first: Rip mode's player (DiscPlayer) or the play
// window (PlayWindow). VLC's Blu-ray library takes its settings when it
// loads, so setting them later, from the player alone, would leave
// Blu-ray picks without the log they are decided from.
//
// The Blu-ray log has a name of its own each time the app runs (Andy,
// 2026-12-23). It was one fixed name, cleared at the start; when a program
// left over from the run before still had it open, it could not be cleared
// and the player could not start (2026-12-22). Old ones are deleted here;
// one still held is left for the next run to delete.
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
    public static string BdLogPath => Path.Combine(App.DataFolder, $"bd_debug_{Environment.ProcessId}.log");

    // Every run's, and the fixed name used before.
    private const string BdLogPattern = "bd_debug*.log";

    // Call on the UI thread before making a LibVLC. Throws when VLC's files
    // aren't there.
    public static void Prepare()
    {
        if (_ready) return;
        DeleteOldBdLogs();
        BdLogReader.TurnOnLog(BdLogPath);
        JavaRuntime.PassToVlc();
        Core.Initialize(FindLibVlcFolder());
        _ready = true;
    }

    private static void DeleteOldBdLogs()
    {
        foreach (var log in Directory.GetFiles(App.DataFolder, BdLogPattern))
        {
            try
            {
                File.Delete(log);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Still open in another program; the next run tries again.
            }
        }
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
