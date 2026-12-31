// ============================================================
// FileSettings.cs
// ------------------------------------------------------------
// The saved Remux and Transcode settings of one file: a JSON record
// of the choices made for it, kept at
//   <Input>\Remux\<folder>\<file>.json
//   <Input>\Transcode\<folder>\<file>.json
// The command is never saved. It is built from the record each time
// the file runs, with that run's folders and the tool paths from
// Preferences (Andy, 2026-11-29). These records replace the old
// settings .txt files, which held a finished command line; those are
// no longer read (OldTextFiles finds them so they can be deleted).
//
// Tracks are named by their stream number in the source file, the
// number ffprobe reports and mkvmerge/ffmpeg use.
// ============================================================

using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;

namespace TranscodeTools;

// ── Remux record ─────────────────────────────────────────────────────
public sealed class RemuxSettings
{
    // The audio tracks kept, in output order.
    public List<RemuxAudioChoice> Audio { get; set; } = new();

    // The subtitle tracks kept, in output order.
    public List<RemuxSubtitleChoice> Subtitles { get; set; } = new();
}

public sealed class RemuxAudioChoice
{
    public int  Stream  { get; set; }
    public bool Default { get; set; }
}

public sealed class RemuxSubtitleChoice
{
    public int    Stream  { get; set; }
    public bool   Default { get; set; }
    public bool   Forced  { get; set; }
    public string Title   { get; set; } = "";
}

// ── Transcode record ─────────────────────────────────────────────────
public sealed class TranscodeSettings
{
    // The GPU vendor and its quality flags when the file was saved.
    // The flags belong to the file; a file saved for the other vendor
    // won't run until it is saved again (Andy, 2026-11-29).
    public string GpuVendor    { get; set; } = "";
    public string QualityFlags { get; set; } = "";

    public string OutputFormat { get; set; } = "";
    public string Preset       { get; set; } = "";

    // Blank in records saved before 2026-12-29: the format's default.
    public string BitDepth     { get; set; } = "";

    // Every audio row in table order: each source track (kept or not),
    // each followed by the derived lossy rows made from it.
    public List<TranscodeAudioChoice> Audio { get; set; } = new();

    // The subtitle track burned into the picture, or null.
    public int? BurnSubtitleStream { get; set; }
}

public sealed class TranscodeAudioChoice
{
    public int    Stream   { get; set; }
    public bool   SubRow   { get; set; }
    public bool   Selected { get; set; }
    public string Format   { get; set; } = "";
    public string Width    { get; set; } = "";
    public string BitRate  { get; set; } = "";
}

internal static class FileSettings
{
    public const string Extension    = ".json";
    public const string OldExtension = ".txt";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    // ── Paths ────────────────────────────────────────────────────────

    public static string ModeFolder(bool transcode) => transcode ? "Transcode" : "Remux";

    // folder is relative to Input ("Movie (Year)" or "Show\Season 01").
    public static string PathFor(string inputDirectory, bool transcode, string folder, string fileName) =>
        Path.Combine(inputDirectory, ModeFolder(transcode), folder,
                     Path.GetFileNameWithoutExtension(fileName) + Extension);

    // ── Read / write ─────────────────────────────────────────────────

    // The record at path, or null when there is none. A record that can't
    // be read throws (IOException, UnauthorizedAccessException, JsonException).
    public static T? Read<T>(string path) where T : class =>
        File.Exists(path)
            ? JsonSerializer.Deserialize<T>(File.ReadAllText(path), JsonOptions)
              ?? throw new JsonException("the settings file is empty")
            : null;

    // Writes to a temporary file first, then swaps it into place, so a
    // crash mid-write never leaves a half-written record.
    public static void Write<T>(string path, T record)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(record, JsonOptions));
        File.Move(temp, path, overwrite: true);
    }

    // True when two records hold the same choices.
    public static bool SameChoices<T>(T a, T b) =>
        JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions);

    // ── From the track tables ────────────────────────────────────────

    public static RemuxSettings FromRemux(
        IEnumerable<RemuxAudioTrack> audio, IEnumerable<RemuxSubtitleTrack> subtitles) => new()
    {
        Audio = audio.Where(t => t.IsSelected)
                     .Select(t => new RemuxAudioChoice { Stream = t.OriginalTrackIndex, Default = t.IsDefault })
                     .ToList(),
        Subtitles = subtitles.Where(t => t.IsSelected)
                             .Select(t => new RemuxSubtitleChoice
                             {
                                 Stream = t.OriginalTrackIndex, Default = t.IsDefault,
                                 Forced = t.IsForced, Title = t.Title,
                             })
                             .ToList(),
    };

    // Takes the vendor and its quality flags from Preferences: saving is
    // how a file picks up the current ones.
    public static TranscodeSettings FromTranscode(
        TranscodeVideoTrack? video, IEnumerable<TranscodeAudioTrack> audio,
        IEnumerable<TranscodeSubtitleTrack> subtitles) => new()
    {
        GpuVendor    = AppSettings.Instance.GpuVendor,
        QualityFlags = CurrentQualityFlags(),
        OutputFormat = video?.OutputFormat ?? "",
        Preset       = video?.Preset ?? "",
        BitDepth     = video?.BitDepth ?? "",
        Audio = audio.Select(t => new TranscodeAudioChoice
                     {
                         Stream = t.IsSubRow ? t.ParentTrackIndex : t.OriginalTrackIndex,
                         SubRow = t.IsSubRow, Selected = t.IsSelected,
                         Format = t.Format, Width = t.Width, BitRate = t.BitRate,
                     })
                     .ToList(),
        BurnSubtitleStream = subtitles.FirstOrDefault(t => t.Burn)?.OriginalTrackIndex,
    };

    // The active vendor's quality flags from Preferences.
    public static string CurrentQualityFlags() =>
        IsIntel(AppSettings.Instance.GpuVendor)
            ? AppSettings.Instance.QsvQualityFlags
            : AppSettings.Instance.NvencQualityFlags;

    private static bool IsIntel(string vendor) =>
        vendor.Equals("Intel", StringComparison.OrdinalIgnoreCase);

    // ── Onto the track tables ────────────────────────────────────────
    // Each Apply sets the probed tracks from the record and returns the
    // record's tracks the file doesn't have, one line each; an empty
    // list means everything matched.

    public static List<string> ApplyRemux(
        RemuxSettings record,
        ObservableCollection<RemuxAudioTrack> audio,
        ObservableCollection<RemuxSubtitleTrack> subtitles)
    {
        var missing = new List<string>();

        foreach (var track in audio)
        {
            var choice = record.Audio.FirstOrDefault(c => c.Stream == track.OriginalTrackIndex);
            track.IsSelected = choice != null;
            if (choice != null) track.IsDefault = choice.Default;
        }
        RestoreOrder(audio, t => t.OriginalTrackIndex, record.Audio.Select(c => c.Stream));
        missing.AddRange(record.Audio
            .Where(c => audio.All(t => t.OriginalTrackIndex != c.Stream))
            .Select(c => $"audio track {c.Stream}"));

        foreach (var track in subtitles)
        {
            var choice = record.Subtitles.FirstOrDefault(c => c.Stream == track.OriginalTrackIndex);
            track.IsSelected = choice != null;
            if (choice == null) continue;
            track.IsDefault = choice.Default;
            track.IsForced  = choice.Forced;
            track.Title     = choice.Title;
        }
        RestoreOrder(subtitles, t => t.OriginalTrackIndex, record.Subtitles.Select(c => c.Stream));
        missing.AddRange(record.Subtitles
            .Where(c => subtitles.All(t => t.OriginalTrackIndex != c.Stream))
            .Select(c => $"subtitle track {c.Stream}"));

        return missing;
    }

    // Puts the kept tracks (savedOrder, by stream number) in their saved
    // order. They take the table slots they already fill; tracks not kept
    // stay where they are.
    private static void RestoreOrder<T>(
        ObservableCollection<T> tracks, Func<T, int> streamOf, IEnumerable<int> savedOrder)
    {
        int IndexOf(int stream)
        {
            for (int i = 0; i < tracks.Count; i++)
                if (streamOf(tracks[i]) == stream) return i;
            return -1;
        }

        var kept  = savedOrder.Where(stream => IndexOf(stream) >= 0).ToList();
        var slots = kept.Select(IndexOf).OrderBy(i => i).ToList();
        for (int i = 0; i < kept.Count; i++)
        {
            var current = IndexOf(kept[i]);
            if (current != slots[i]) tracks.Move(current, slots[i]);
        }
    }

    public static List<string> ApplyTranscode(
        TranscodeSettings record,
        TranscodeVideoTrack? video,
        ObservableCollection<TranscodeAudioTrack> audio,
        ObservableCollection<TranscodeSubtitleTrack> subtitles)
    {
        var missing = new List<string>();

        // A Dolby Vision source is copied whatever was saved (FfprobeService
        // locks its OutputFormat).
        if (video != null && !video.HasDoVi)
        {
            // OutputFormat first: it resets BitDepth. Always Convert to HEVC
            // keeps the row on HEVC whatever was saved (Andy, 2026-12-30).
            if (video.CanChooseOutputFormat && video.OutputFormatOptions.Contains(record.OutputFormat))
                video.OutputFormat = record.OutputFormat;
            // A record saved for the other vendor names a preset this one
            // doesn't have; the default stays.
            if (video.PresetOptions.Contains(record.Preset))
                video.Preset = record.Preset;
            // A bit depth saved for the other format isn't this one's.
            if (record.BitDepth.Length > 0 && record.OutputFormat == video.OutputFormat && video.CanChooseBitDepth)
                video.BitDepth = record.BitDepth;
        }

        // Derived rows are rebuilt from the record.
        foreach (var subRow in audio.Where(t => t.IsSubRow).ToList())
            audio.Remove(subRow);

        TranscodeAudioTrack? parent = null;
        foreach (var choice in record.Audio)
        {
            if (!choice.SubRow)
            {
                parent = audio.FirstOrDefault(t => t.OriginalTrackIndex == choice.Stream);
                if (parent == null)
                {
                    missing.Add($"audio track {choice.Stream}");
                    continue;
                }
                parent.IsSelected = choice.Selected;
                parent.Format     = choice.Format;   // Format first: it resets Width/BitRate
                parent.Width      = choice.Width;
                parent.BitRate    = choice.BitRate;
            }
            else if (parent != null && parent.OriginalTrackIndex == choice.Stream)
            {
                var subRow = NewSubRow(parent, choice.Format, choice.Width, choice.BitRate);
                subRow.IsSelected = choice.Selected;
                InsertSubRow(audio, parent, subRow);
            }
        }

        foreach (var track in subtitles)
            track.Burn = track.BurnEnabled && track.OriginalTrackIndex == record.BurnSubtitleStream;
        if (record.BurnSubtitleStream is { } burn && subtitles.All(t => t.OriginalTrackIndex != burn))
            missing.Add($"subtitle track {burn} (burned in)");

        return missing;
    }

    // ── Derived lossy rows ───────────────────────────────────────────

    // A derived lossy row made from a lossless parent: it maps the
    // parent's stream and encodes it on its own. A lossless source sets
    // no bitrate ceiling.
    public static TranscodeAudioTrack NewSubRow(
        TranscodeAudioTrack parent, string format, string width, string bitRate) => new()
    {
        OriginalTrackIndex = parent.OriginalTrackIndex,
        IsSubRow           = true,
        IsLossless         = false,
        ParentTrackIndex   = parent.OriginalTrackIndex,
        SourceChannels     = parent.SourceChannels,
        SourceBitRateKbps  = 0,
        IsSelected         = true,
        TrackInfo          = $"  ↳ derived from {parent.TrackInfo}",
        Format             = format,
        Width              = width,
        BitRate            = bitRate,
    };

    // Inserts after the parent's last derived row, or straight after the
    // parent when it has none yet.
    public static void InsertSubRow(
        ObservableCollection<TranscodeAudioTrack> audio, TranscodeAudioTrack parent, TranscodeAudioTrack subRow)
    {
        var insertAt = audio.IndexOf(parent) + 1;
        while (insertAt < audio.Count &&
               audio[insertAt].IsSubRow &&
               audio[insertAt].ParentTrackIndex == parent.OriginalTrackIndex)
            insertAt++;
        audio.Insert(insertAt, subRow);
    }

    // ── Checks ───────────────────────────────────────────────────────

    // Why a Transcode record can't run as it stands, or null: it was saved
    // for the other GPU vendor (Andy, 2026-11-29: blocked until re-saved).
    public static string? VendorProblem(TranscodeSettings record)
    {
        var current = AppSettings.Instance.GpuVendor;
        return record.GpuVendor.Equals(current, StringComparison.OrdinalIgnoreCase)
            ? null
            : $"Saved for {record.GpuVendor}; Preferences is set to {current}. Save the settings again to run it.";
    }

    // Why the file's record blocks it from running, or null when it has
    // none or it is fine. Reads only the record (no ffprobe), so it is
    // cheap enough to run for every file in a folder list.
    public static string? Problem(string path, bool transcode)
    {
        try
        {
            if (transcode)
                return Read<TranscodeSettings>(path) is { } record ? VendorProblem(record) : null;

            Read<RemuxSettings>(path);   // only whether it reads
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return $"The settings file could not be read: {ex.Message}";
        }
    }

    // ── Old settings files ───────────────────────────────────────────

    // Settings .txt files (a saved command line) left in the Input folder's
    // Remux\ and Transcode\ folders. No longer read.
    public static List<string> OldTextFiles(string inputDirectory) =>
        new[] { ModeFolder(false), ModeFolder(true) }
            .Select(mode => Path.Combine(inputDirectory, mode))
            .Where(Directory.Exists)
            .SelectMany(folder => Directory.EnumerateFiles(folder, "*" + OldExtension, SearchOption.AllDirectories))
            .ToList();
}
