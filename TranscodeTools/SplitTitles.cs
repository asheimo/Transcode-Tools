// ============================================================
// SplitTitles.cs
// ------------------------------------------------------------
// Split titles: one .mkv file that Remux writes as several (Andy,
// 2026-12-28), such as a disc of music videos ripped as one title. The
// new files are rows under the ripped file, which keeps the track
// settings for all of them.
//
// A split is its own record, apart from the track settings, as a join is
// (JoinedTitles):
//   <Input>\Remux\<folder>\<file>.split.json    the new files, in order
//   <Input>\Remux\<folder>\<file>.json          the track settings
//
// Each new file ends where the next one starts. One can be left out, for
// a scrap at the end or credits in the middle. What comes before the
// first one's start is left out too.
//
// mkvmerge splits without encoding, in one pass over the file, and
// numbers what it writes; the run then gives each its name and title.
// ============================================================

using System.IO;
using System.Text.Json;

namespace TranscodeTools;

public sealed class SplitRecord
{
    public List<SplitPart> Parts { get; set; } = new();
}

// One new file: its name, and where it starts in the ripped file, in seconds.
public sealed record SplitPart(string File, double Start, bool LeftOut = false);

internal static class SplitTitles
{
    private const string Extension = ".split.json";

    // ── Records ──────────────────────────────────────────────────────

    private static string PathFor(string inputDirectory, string folder, string fileName) =>
        Path.Combine(inputDirectory, FileSettings.ModeFolder(transcode: false), folder,
                     Path.GetFileNameWithoutExtension(fileName) + Extension);

    // The file's new files, or none when it isn't split. A record that can't
    // be read counts as none, so the file is listed as an ordinary one.
    public static IReadOnlyList<SplitPart> Read(string inputDirectory, string folder, string fileName)
    {
        try
        {
            return FileSettings.Read<SplitRecord>(PathFor(inputDirectory, folder, fileName))?.Parts ?? [];
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return [];
        }
    }

    public static void Save(string inputDirectory, string folder, string fileName, IEnumerable<SplitPart> parts) =>
        FileSettings.Write(PathFor(inputDirectory, folder, fileName), new SplitRecord { Parts = parts.ToList() });

    public static void Delete(string inputDirectory, string folder, string fileName) =>
        File.Delete(PathFor(inputDirectory, folder, fileName));

    // The ripped file was renamed. The new files keep their names.
    public static void Rename(string inputDirectory, string folder, string oldName, string newName)
    {
        var record = PathFor(inputDirectory, folder, oldName);
        if (File.Exists(record)) File.Move(record, PathFor(inputDirectory, folder, newName));
    }

    // ── Names ────────────────────────────────────────────────────────

    // A new file's name until it gets its own: the ripped file's, without
    // its Plex tags and resolution, and a number.
    //   Videos (2003) {tmdb-1}-480p.mkv, 3    → Videos (2003) 03.mkv
    //   Live Songs-featurette.mkv, 3          → Live Songs 03-featurette.mkv
    public static string DefaultName(string fileName, int number)
    {
        var name   = Path.GetFileNameWithoutExtension(fileName);
        var ending = EndingOf(fileName);
        name = name[..^ending.Length];
        name = MainWindow.ResolutionSuffix.Replace(FileListing.PlexTags.Replace(name, ""), "").Trim();
        return $"{name} {number:00}{ending}.mkv";
    }

    // The extras type at the end of a file's name ("-featurette"), or "".
    public static string EndingOf(string fileName) =>
        TitleType.SuffixOf(Path.GetFileNameWithoutExtension(fileName)) is { } type ? $"-{type.Suffix}" : "";

    // The name with another type's ending, or with "" for none.
    public static string WithEnding(string fileName, string ending) =>
        Path.GetFileNameWithoutExtension(fileName)[..^EndingOf(fileName).Length] + ending + ".mkv";

    // The same for the ripped file, whose resolution label goes when it gets
    // a type: extras carry none.
    public static string RippedWithEnding(string fileName, string ending)
    {
        var name = Path.GetFileNameWithoutExtension(WithEnding(fileName, ""));
        return (ending == "" ? name : MainWindow.ResolutionSuffix.Replace(name, "")) + ending + ".mkv";
    }

    // ── The mkvmerge option ──────────────────────────────────────────

    // mkvmerge's option for the new files that aren't left out.
    public static async Task<string> SplitOptionAsync(string path, IReadOnlyList<SplitPart> parts)
    {
        // Where one file ends and the next starts is one time, so nothing
        // falls between them.
        var times = new List<string>();
        foreach (var part in parts)
            times.Add(JoinCuts.Clock(part.Start <= 0 ? 0 : await JoinCuts.AimAsync(path, part.Start)));
        times.Add("");   // the last one runs to the file's end

        var ranges = parts.Select((part, i) => (part.LeftOut, Range: $"{times[i]}-{times[i + 1]}"))
                          .Where(part => !part.LeftOut)
                          .Select(part => part.Range);
        return $" --split parts:{string.Join(",", ranges)}";
    }
}
