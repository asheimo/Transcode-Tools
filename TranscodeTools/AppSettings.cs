// ============================================================
// AppSettings.cs
// ------------------------------------------------------------
// This file defines a SETTINGS class for storing user
// preferences between sessions.
//
// In VB.NET you used My.Settings which was auto-generated.
// In C# WPF we use Properties.Settings in a similar way,
// but we need to define the settings class manually.
//
// We use a simple JSON file approach here which is more
// modern and portable than the old .settings XML format.
// The settings file is saved beside the exe (App.DataFolder), since
// the app is portable.
// ============================================================

using System.IO;
using System.Reflection;
using System.Text.Json;          // Built-in JSON support in .NET 8
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace TranscodeTools;

// This is a plain class that holds all our settings as properties.
// "sealed" means no other class can inherit from it — a good
// practice for utility/singleton classes.
public sealed class AppSettings
{
    // ── Singleton pattern ────────────────────────────────────────────
    // A singleton ensures only ONE instance of this class ever exists.
    // Any code that needs settings calls AppSettings.Instance
    // rather than creating a new AppSettings() each time.
    //
    // "static" means the property belongs to the CLASS itself,
    // not to any particular instance — same as Shared in VB.NET.
    private static AppSettings? _instance;
    public static AppSettings Instance => _instance ??= Load();
    // ^ ??= is the "null-coalescing assignment" operator.
    //   It means: if _instance is null, call Load() and assign
    //   the result to _instance, then return it.
    //   Equivalent to: If _instance Is Nothing Then _instance = Load()

    // ── File path ────────────────────────────────────────────────────
    // Where we store the settings JSON file on disk: beside the exe
    // (App.DataFolder; group M, the app is portable). A settings.json left
    // in AppData\Roaming by an older version is not read; the update notes
    // say to delete it.
    private static string SettingsPath => Path.Combine(App.DataFolder, "settings.json");

    // ── Tool path settings ───────────────────────────────────────────
    // Each property maps directly to a My.Settings entry from the
    // original VB.NET project. Default value is empty string "".
    //
    // The { get; set; } syntax is an AUTO-PROPERTY — C# generates
    // the backing field automatically. Equivalent to:
    //   Public Property SubtitleEdit_Path As String = ""  in VB.NET
    public string SubtitleEdit_Path    { get; set; } = "";
    public string FFmpeg_Path          { get; set; } = "";
    public string FFprobe_Path         { get; set; } = "";
    public string MKVMerge_Path        { get; set; } = "";

    // MakeMKV's command-line program (makemkvcon64.exe), used by Rip mode.
    // Each mode asks only for the tools it uses, when its work starts
    // (ToolPaths).
    public string MakeMKV_Path         { get; set; } = "";

    // ── Default/options strings ──────────────────────────────────────
    // Matches the original My.Settings default exactly.
    public string MKVMerge_Options        { get; set; } = "--no-buttons --no-attachments";

    // ── Transcode behaviour ──────────────────────────────────────────
    // When true, every Transcode file is HEVC and its Output Format is
    // locked. When false, the format chosen for the file is used
    // (Andy, 2026-12-30). TranscodeVideoTrack.CanChooseOutputFormat.
    public bool AlwaysConvertToHevc { get; set; } = true;

    // ── GPU vendor selection ─────────────────────────────────────────
    // Controls which hardware acceleration pipeline CommandBuilder emits.
    // "NVIDIA" → CUDA/NVENC/CUVID (existing pipeline).
    // "Intel"  → QSV pipeline (Intel Quick Sync Video).
    // A file's settings record keeps the vendor and quality flags it was
    // saved with (FileSettings); after this changes, a file saved for the
    // other vendor won't run until its settings are saved again.
    public string GpuVendor { get; set; } = "NVIDIA";

    // ── NVENC defaults ───────────────────────────────────────────────
    // DefaultPreset: the preset applied to new files on load. "None" omits
    // the -preset flag entirely, letting NVENC choose automatically.
    // NvencQualityFlags: the quality flag string appended after -preset.
    // Defaults match the confirmed optimal pixel-tested settings.
    public string DefaultPreset      { get; set; } = "p5";
    public string NvencQualityFlags  { get; set; } = "-cq 19 -spatial-aq 1 -aq-strength 10";

    // ── QSV defaults ─────────────────────────────────────────────────
    // QsvQualityFlags: quality flag string appended after -preset for Intel QSV.
    // All flags below are confirmed valid for both hevc_qsv and h264_qsv.
    //
    // -global_quality 23: ICQ (intelligent constant quality) mode — the QSV
    //   equivalent of NVENC -cq. Lower = better quality. 23 is a good starting
    //   point; adjust down (e.g. 20) for higher quality at larger file sizes.
    //   Requires -preset to be set (not None) to activate ICQ mode.
    // -scenario 3: hints the encoder this is archival content, biasing toward
    //   quality over latency. No performance cost.
    // -mbbrc 1: macroblock-level bitrate control — varies quantization per
    //   macroblock rather than per frame. Equivalent in spirit to NVENC -spatial-aq.
    // -rdo 1: rate distortion optimisation — better quantization decisions per block.
    // -adaptive_i 1: adaptive I-frame placement — better for scene cuts.
    // -adaptive_b 1: adaptive B-frame placement — better for motion content.
    //
    // Note: -look_ahead is h264_qsv only. hevc_qsv uses -look_ahead_depth with
    //   -extbrc 1 instead. Not included by default; add manually if needed.
    // Note: -global_quality only applies when -preset is also set (QSV ICQ
    //   mode requires a preset). DefaultPreset should be "medium" for QSV.
    public string QsvQualityFlags { get; set; } = "-global_quality 23 -scenario 3 -mbbrc 1 -rdo 1 -adaptive_i 1 -adaptive_b 1";

    // ── Sub-row default bit rate ─────────────────────────────────────
    // Applied when a new derived lossy sub-row is created via the + button
    // or restored from a settings file that has no explicit bitrate saved.
    public string SubRowDefaultBitRate { get; set; } = "640";

    // ── File Name Corrections ───────────────────────────────────────
    // Title Case: auto-corrects display names on folder load.
    // TitleCaseAcronyms: written exactly as listed, where title case alone
    // would get them wrong. A # stands for any number (TitleCase).
    public bool TitleCaseEnabled { get; set; } = true;
    public List<string> TitleCaseAcronyms { get; set; } =
    [
        "HDR", "HDR10", "HDR10+", "UHD", "SDR", "SDH",
        "DTS", "AC3", "EAC3", "AAC", "FLAC", "TrueHD", "Atmos",
        "HEVC", "AVC", "VC1", "H264", "H265",
        "REMUX", "IMAX", "3D", "4K",
        .. NumberedWords,
    ];

    // Numbers with letters on them: 50th, 1980s, pt2 (Andy, 2026-12-28).
    // "# st" is left out, since 110 St is a street.
    private static readonly string[] NumberedWords =
        ["#th", "#st", "#nd", "#rd", "#s", "pt#", "pt #", "pt. #"];

    // Whether NumberedWords have been put on the list. A settings.json from
    // before them doesn't have this, and gets them once (ConvertOld), so
    // one the user takes off stays off.
    public bool NumberedWordsAdded { get; set; } = true;

    // Resolution Append: probes main title files with ffprobe and appends
    // resolution label (e.g. -1080p, -2160p) to filenames that lack one.
    // ResolutionVerifyAlways: when true, probes even files that appear to
    // already have a resolution suffix. Affects performance — default off.
    public bool ResolutionAppendEnabled  { get; set; } = true;
    public bool ResolutionVerifyAlways   { get; set; } = false;

    // AutoCorrectResolutionMismatch: when true and ResolutionVerifyAlways is on,
    // silently renames files whose resolution label doesn't match ffprobe instead
    // of flagging them with a warning. Only meaningful when ResolutionVerifyAlways
    // is also true.
    public bool AutoCorrectResolutionMismatch { get; set; } = false;

    // ── Run / Log settings ───────────────────────────────────────────
    // WriteLogFiles: when true, a log file is written per processed file
    // to <OutputDirectory>\Logs\<timestamp>\<FolderPath>\<n>.log.
    //
    // MkvMergeVerbose: only active when WriteLogFiles is on. When true,
    // mkvmerge is invoked with -v (verbosity level 2), which adds
    // Matroska element detail to the log file. mkvmerge's verbosity is
    // cumulative — each additional -v raises the level — but level 2
    // is the useful one for remux troubleshooting. Applies to Remux only.
    //
    // FfmpegVerboseLogging: only active when WriteLogFiles is on. When
    // true, ffmpeg runs at FfmpegLogLevel and all
    // output goes to the log file; the Run window shows an
    // indeterminate progress bar. When false, ffmpeg runs with
    // -loglevel error -stats as normal and the log file captures the
    // same output shown in the window. Applies to Transcode only.
    //
    // FfmpegLogLevel: the -loglevel value used when
    // FfmpegVerboseLogging is on.
    //
    // RipVerboseLogging: only active when WriteLogFiles is on. Rip mode's
    // logs (RipLog) then also keep MakeMKV's raw data lines, the player's
    // Debug lines, and the disc's bd_debug.log and vlc.log. Rip mode writes
    // its logs to <Backup>\Logs\<disc>\ when WriteLogFiles is on.
    public bool   WriteLogFiles        { get; set; } = false;
    public bool   MkvMergeVerbose      { get; set; } = false;
    public bool   FfmpegVerboseLogging { get; set; } = false;
    public string FfmpegLogLevel       { get; set; } = "verbose";
    public bool   RipVerboseLogging    { get; set; } = false;

    // ── Auto-move completed folders ──────────────────────────────────
    // When false (default), the source files that ran without errors move to
    // <Input>\Completed\<folder> once their folder is finished, and a finished
    // disc's ISO to <Backup>\Completed. Set to true to disable this behaviour.
    public bool DisableMoveCompleted { get; set; } = false;

    // When true, a folder with a failed or short file keeps its good files in
    // Input too. Does nothing when DisableMoveCompleted is true.
    public bool DisableMoveCompletedFiles { get; set; } = false;

    // ── Recent folder history ────────────────────────────────────────
    // Stores the most recently used input and output folder paths so the
    // user can quickly reload them from a dropdown without browsing again.
    // Both lists share a single max size setting.
    public List<string> RecentInputFolders  { get; set; } = new();
    public List<string> RecentOutputFolders { get; set; } = new();
    // Rip mode's Backup folder history, its own list. Rip's Output shares
    // RecentInputFolders, since the folder Rip writes to is the folder
    // Remux reads. Shares the same max size.
    public List<string> RecentRipBackupFolders { get; set; } = new();
    public int RecentFolderHistorySize      { get; set; } = 6;

    // The folder each tab of Manage Files looks in, by its stage's name.
    public Dictionary<string, string> ManageFolders { get; set; } = new();

    // ── Rip mode window ──────────────────────────────────────────────
    // Rip mode remembers its window size; Remux and Transcode always open
    // at the size set in MainWindow.xaml. The default is taller than those
    // so the player can fill the width with the title list below it.
    // MainWindow shrinks it to fit the screen it is shown on.
    public double RipWindowWidth  { get; set; } = 1000;
    public double RipWindowHeight { get; set; } = 1150;

    // With AutoBackup, a disc put in while Rip mode is showing is backed up
    // by itself (RipView). With EjectAfterBackup, a disc is ejected when its
    // backup completes. Set on the Rip tab of Preferences.
    public bool AutoBackup       { get; set; } = false;
    public bool EjectAfterBackup { get; set; } = false;

    // The Plex extras types left out of the naming list's Type dropdown,
    // by suffix ("trailer"). Main title is always offered. Set on the Rip
    // tab of Preferences.
    public List<string> RipHiddenExtraTypes { get; set; } = new();

    // How many discs Rip Disc rips at once; one over this is queued until
    // another finishes (RipQueue). Each disc rips its titles one at a time
    // (Andy, 2026-12-01). Set on the Rip tab of Preferences.
    public int RipDiscsAtOnce { get; set; } = 1;

    // The lookup sources Rip mode's Find searches (Lookup.cs), in search
    // order, each with whether it is ticked and the user's own key (TMDB's
    // API Read Access Token, TheTVDB's API key). Each user brings their
    // own keys; they are kept here in settings.json, never in the repo. Set
    // on the Rip tab of Preferences (Andy, 2026-12-08). Every source is
    // always listed once (EnsureSources). Saved by name ("Tmdb").
    public List<LookupSourceSetting> LookupSources { get; set; } = new();

    // TV shows whose discs hold episodes from more than one season (Looney
    // Tunes' year-seasons, grouped by character): Preferences' "Discs that
    // span multiple seasons" (Andy, 2026-12-08). Added and taken off by
    // the box in Find's list, which comes up ticked for a show listed here;
    // removed in Preferences. Keyed by source and id; the title and year
    // are kept to show the entry without asking the source.
    public List<MultiSeasonShow> MultiSeasonShows { get; set; } = new();

    // Whether the show matched as `match` is on the list.
    public bool SpansSeasons(MediaMatch match) =>
        MultiSeasonShows.Any(s => s.Source == match.Source && s.Id == match.Id);

    // Puts the show on the list or takes it off. True when that changed
    // the list.
    public bool SetSpansSeasons(MediaMatch match, bool spans)
    {
        if (spans == SpansSeasons(match)) return false;
        if (spans)
            MultiSeasonShows.Add(new MultiSeasonShow { Source = match.Source, Id = match.Id, Title = match.Title, Year = match.Year });
        else
            MultiSeasonShows.RemoveAll(s => s.Source == match.Source && s.Id == match.Id);
        return true;
    }

    // The sources Find may search, in order: ticked and with a key.
    public List<LookupSourceSetting> ActiveSources() =>
        LookupSources.Where(s => s.Active && s.Key.Trim().Length > 0).ToList();

    // Every source exactly once, in the saved order, any missing one added
    // at the end unticked. A source not ticked or without a key is never
    // active.
    private void EnsureSources()
    {
        var kept = LookupSources
            .Where(s => Enum.IsDefined(s.Source))
            .GroupBy(s => s.Source)
            .Select(g => g.First())
            .ToList();
        foreach (var source in Enum.GetValues<MatchSource>().Where(m => kept.All(s => s.Source != m)))
            kept.Add(new LookupSourceSetting { Source = source });
        LookupSources = kept;
    }

    // Prepends a path to one of the recent folder lists,
    // deduplicates, and trims to RecentFolderHistorySize. Call after a
    // successful selection.
    public void AddRecentInput(string folder)     => AddRecent(RecentInputFolders,     folder);
    public void AddRecentOutput(string folder)    => AddRecent(RecentOutputFolders,    folder);
    public void AddRecentRipBackup(string folder) => AddRecent(RecentRipBackupFolders, folder);

    private void AddRecent(List<string> list, string folder)
    {
        if (string.IsNullOrWhiteSpace(folder)) return;
        // Remove any existing entry (case-insensitive) so it does not appear
        // twice, then insert at the top as the most recently used.
        list.RemoveAll(p => p.Equals(folder, StringComparison.OrdinalIgnoreCase));
        list.Insert(0, folder);
        // Trim to the configured max size
        while (list.Count > RecentFolderHistorySize)
            list.RemoveAt(list.Count - 1);
    }

    // ── Damaged settings file ────────────────────────────────────────
    // What Load could not read, for MainWindow to show once the window is
    // up, then open Preferences to confirm or fix (Andy, 2026-11-27). Null
    // when the file read cleanly or did not exist.
    public static SettingsRecovery? Recovery { get; private set; }

    private static readonly JsonSerializerOptions ReadOptions = new() { Converters = { new JsonStringEnumConverter() } };
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    // Save writes one setting per line, so a file cut off part way still
    // holds whole lines: a single-line value (text, switch, number, null)...
    private static readonly Regex ScalarLine = new(
        @"^\s*""(?<name>\w+)"":\s*(?<value>""(?:[^""\\]|\\.)*""|true|false|null|-?\d+(?:\.\d+)?)\s*,?\s*$",
        RegexOptions.Multiline | RegexOptions.Compiled);

    // ...or a list, kept only when its closing bracket is there too.
    private static readonly Regex ListBlock = new(
        @"""(?<name>\w+)"":\s*(?<value>\[[^\[\]]*\])",
        RegexOptions.Compiled);

    // Load() reads the JSON file from disk and deserialises it into
    // an AppSettings object. If the file doesn't exist yet (first run)
    // it returns a new AppSettings with all the default values above.
    // A file that can't be read whole is recovered setting by setting
    // (Recover), and kept aside as settings.json.bad-<date> so the next
    // Save does not overwrite it.
    private static AppSettings Load()
    {
        var settings = ReadFile();
        settings.EnsureSources();
        return settings;
    }

    private static AppSettings ReadFile()
    {
        if (!File.Exists(SettingsPath)) return new AppSettings();

        string json;
        try
        {
            json = File.ReadAllText(SettingsPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Recovery = new SettingsRecovery(null, null, ex.Message);
            return new AppSettings();
        }

        json = ConvertOld(json);
        try
        {
            return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }
        catch (JsonException)
        {
            // Recovered below.
        }

        var settings  = new AppSettings();
        var defaulted = Recover(json, settings);

        var keptAs = $"{SettingsPath}.bad-{DateTime.Now:yyyyMMdd_HHmmss}";
        string? problem = null;
        try
        {
            File.Move(SettingsPath, keptAs);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            keptAs  = null;
            problem = ex.Message;
        }

        Recovery = new SettingsRecovery(defaulted, keptAs, problem);
        return settings;
    }

    // Brings a settings.json saved by an older version to the current
    // shape before it is read. A file that doesn't parse is left for Recover.
    private static string ConvertOld(string json)
    {
        JsonObject? root;
        try
        {
            root = JsonNode.Parse(json) as JsonObject;
        }
        catch (JsonException)
        {
            return json;
        }
        if (root == null) return json;

        ConvertTmdbToken(root);
        AddNumberedWords(root);
        return root.ToJsonString();
    }

    // The single TMDB token (TmdbReadAccessToken,
    // before 2026-12-08) becomes the TMDB entry of the lookup sources,
    // ticked when it had a token, so the user doesn't type it again (Andy,
    // 2026-12-08).
    private static void ConvertTmdbToken(JsonObject root)
    {
        if (!root.TryGetPropertyValue("TmdbReadAccessToken", out var tokenNode)) return;

        root.Remove("TmdbReadAccessToken");
        if (!root.ContainsKey(nameof(LookupSources)))
        {
            var token = tokenNode?.GetValueKind() == JsonValueKind.String ? tokenNode.GetValue<string>().Trim() : "";
            root[nameof(LookupSources)] = JsonSerializer.SerializeToNode(new List<LookupSourceSetting>
            {
                new() { Source = MatchSource.Tmdb, Active = token.Length > 0, Key = token },
            });
        }
    }

    // Puts NumberedWords on a list saved before they existed.
    private static void AddNumberedWords(JsonObject root)
    {
        if (root.ContainsKey(nameof(NumberedWordsAdded))) return;
        root[nameof(NumberedWordsAdded)] = true;

        if (root[nameof(TitleCaseAcronyms)] is not JsonArray list) return;
        var listed = list.Select(entry => entry?.ToString()).ToList();
        foreach (var word in NumberedWords.Where(w => !listed.Contains(w, StringComparer.OrdinalIgnoreCase)))
            list.Add(word);
    }

    // Copies onto `settings` every setting the damaged file still holds a
    // readable value for, and returns the names of the rest. When the file
    // still parses as JSON each setting is read on its own, so one bad
    // value costs only that setting; when it doesn't (cut off mid-write),
    // the lines are read with ScalarLine and ListBlock.
    private static List<string> Recover(string json, AppSettings settings)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            if (JsonNode.Parse(json) is JsonObject obj)
                foreach (var (name, node) in obj)
                    values[name] = node?.ToJsonString() ?? "null";
        }
        catch (JsonException)
        {
            foreach (Match m in ScalarLine.Matches(json)) values[m.Groups["name"].Value] = m.Groups["value"].Value;
            foreach (Match m in ListBlock.Matches(json))  values[m.Groups["name"].Value] = m.Groups["value"].Value;
        }

        var defaulted = new List<string>();
        foreach (var property in typeof(AppSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance)
                                                    .Where(p => p.CanWrite))
        {
            if (values.TryGetValue(property.Name, out var raw))
            {
                try
                {
                    if (JsonSerializer.Deserialize(raw, property.PropertyType, ReadOptions) is { } value)
                    {
                        property.SetValue(settings, value);
                        continue;
                    }
                }
                catch (JsonException)
                {
                    // Left at its default and listed.
                }
            }
            defaulted.Add(property.Name);
        }
        return defaulted;
    }

    // Save() serialises the current settings to JSON and writes to disk.
    // "this" refers to the current instance — same as "Me" in VB.NET.
    // Written to a temporary file first and then swapped into place, so a
    // crash mid-write never leaves a half-written settings.json.
    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            var temp = SettingsPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(this, WriteOptions));
            File.Move(temp, SettingsPath, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            System.Windows.MessageBox.Show(
                $"Could not save settings:\n{ex.Message}",
                "Settings Error",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
        }
    }
}

// One lookup source in Preferences: which, whether Find may search it,
// and the user's key for it. Its place in AppSettings.LookupSources is its
// place in the search order.
public sealed class LookupSourceSetting
{
    [JsonConverter(typeof(JsonStringEnumConverter<MatchSource>))]
    public MatchSource Source { get; set; }
    public bool   Active { get; set; }
    public string Key    { get; set; } = "";

    public LookupSourceSetting Copy() => new() { Source = Source, Active = Active, Key = Key };
}

// One show on Preferences' "Discs that span multiple seasons": its source
// and id there, and its title and year as Find showed them.
public sealed class MultiSeasonShow
{
    [JsonConverter(typeof(JsonStringEnumConverter<MatchSource>))]
    public MatchSource Source { get; set; }
    public int    Id    { get; set; }
    public string Title { get; set; } = "";
    public string Year  { get; set; } = "";

    // "Looney Tunes (1929), TheTVDB"
    [JsonIgnore]
    public string Label => (Year.Length > 0 ? $"{Title} ({Year})" : Title) + $", {Lookup.Label(Source)}";

    public MultiSeasonShow Copy() => new() { Source = Source, Id = Id, Title = Title, Year = Year };
}

// What AppSettings.Load could not read. Defaulted: the settings put back to
// their defaults; null when the file could not be read at all (Problem says
// why). KeptAs: where the damaged file was moved; null when it could not be
// moved (Problem says why).
public sealed record SettingsRecovery(IReadOnlyList<string>? Defaulted, string? KeptAs, string? Problem);

