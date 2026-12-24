// ============================================================
// MkvVideoSize.cs
// ------------------------------------------------------------
// A ripped file's video size, for Rip's resolution label and its choice
// between two copies of an extra (MakeMkvRip, Andy 2026-12-22):
// `mkvmerge -J <file>` lists the tracks, and the first video track's
// properties.pixel_dimensions is its size ("1920x1080"). Read from the
// file itself, not from the info run, so a disc whose info was gathered
// before the info run kept the size is labelled too.
// ============================================================

using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace TranscodeTools;

public static class MkvVideoSize
{
    // The size of the first video track in `mkvPath`, or null with the
    // reason in `problem` when mkvmerge can't be run or lists none.
    public static async Task<(string? Size, string Problem)> ReadAsync(
        string mkvMergePath, string mkvPath, CancellationToken token)
    {
        var psi = new ProcessStartInfo
        {
            FileName               = mkvMergePath,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
            UseShellExecute        = false,
            CreateNoWindow         = true,
        };
        psi.ArgumentList.Add("-J");
        psi.ArgumentList.Add(mkvPath);

        using var process = new Process { StartInfo = psi };
        try
        {
            process.Start();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return (null, $"mkvmerge could not be started from {mkvMergePath}: {ex.Message}");
        }

        var output = process.StandardOutput.ReadToEndAsync(token);
        var errors = process.StandardError.ReadToEndAsync(token);
        try
        {
            await process.WaitForExitAsync(token);
        }
        catch (OperationCanceledException)
        {
            try { process.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            throw;
        }

        // mkvmerge -J exits 0, or 1 for warnings, with the JSON on stdout.
        var json = await output;
        await errors;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("tracks", out var tracks) && tracks.ValueKind == JsonValueKind.Array)
                foreach (var track in tracks.EnumerateArray())
                    if (track.TryGetProperty("type", out var type) && type.GetString() == "video" &&
                        track.TryGetProperty("properties", out var properties) &&
                        properties.TryGetProperty("pixel_dimensions", out var size) &&
                        size.GetString() is { Length: > 0 } text)
                        return (text, "");
        }
        catch (JsonException ex)
        {
            return (null, $"mkvmerge's output for {Path.GetFileName(mkvPath)} could not be read: {ex.Message}");
        }
        return (null, $"mkvmerge lists no video size for {Path.GetFileName(mkvPath)} (exit {process.ExitCode})");
    }
}
