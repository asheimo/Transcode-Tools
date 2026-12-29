// ============================================================
// JoinedTitles.cs
// ------------------------------------------------------------
// Joined titles: several .mkv files in a folder that Remux writes as
// one (Andy, 2026-12-28), such as a documentary ripped in two parts
// from two discs. The parts stay separate files until the title runs.
//
// A join is its own record, apart from the title's track settings, so
// deleting the settings keeps the join:
//   <Input>\Remux\<folder>\<title>.join.json    the parts, in order, and their cuts
//   <Input>\Remux\<folder>\<title>.json         the track settings
//
// A record counts only while all its parts are in the folder and no
// file has the title's name. Otherwise, or when it can't be read, the
// files are listed as ordinary ones. Remux only: Transcode lists the
// files as they are.
// ============================================================

using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TranscodeTools;

public sealed class JoinRecord
{
    // In the order they are joined.
    public List<JoinPart> Parts { get; set; } = new();
}

// One file of a joined title, and what is kept of it: from Start to End, in
// seconds, null for the file's own start or end (JoinCuts).
public sealed record JoinPart(string File, double? Start = null, double? End = null);

// A title as Remux and Transcode list it: a file, the parts of a joined
// title under the name the joined file will have, or a file with the new
// files it is split into (SplitTitles).
internal sealed record TitleFile(string FileName, IReadOnlyList<JoinPart> Parts, IReadOnlyList<SplitPart> NewFiles)
{
    // The files Remux writes for it.
    public IReadOnlyList<string> OutputFiles => NewFiles.Count == 0
        ? [FileName]
        : NewFiles.Where(part => !part.LeftOut).Select(part => part.File).ToList();
}

internal static class JoinedTitles
{
    private const string Extension = ".join.json";

    // "pt1", "Pt 2", "Part 1", with the dash or brackets around it, or an
    // edition tag holding nothing else ({edition-pt1}).
    private static readonly Regex PartNumber = new(
        @"\s*\{edition-(?:pt|part)\.?\s*(\d{1,2})\}" +
        @"|\s*(?:-\s*)?[(\[]?\b(?:pt|part)\.?\s*(\d{1,2})\b[)\]]?",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // ── Listing ──────────────────────────────────────────────────────

    // The titles in a folder, by name. folder is relative to Input
    // ("Movie (Year)" or "Show\Season 01").
    public static List<TitleFile> List(string inputDirectory, string folder, bool transcode)
    {
        var files = Directory.GetFiles(Path.Combine(inputDirectory, folder), "*.mkv")
            .Select(path => Path.GetFileName(path))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var titles = new List<TitleFile>();
        if (!transcode)
        {
            foreach (var (title, record) in Records(inputDirectory, folder))
            {
                if (record.Parts.Count < 2 || files.Contains(title) || !record.Parts.All(part => files.Contains(part.File))) continue;
                files.ExceptWith(record.Parts.Select(part => part.File));
                titles.Add(new TitleFile(title, record.Parts, []));
            }
        }

        titles.AddRange(files.Select(name =>
            new TitleFile(name, [], transcode ? [] : SplitTitles.Read(inputDirectory, folder, name))));
        return titles.OrderBy(title => title.FileName).ToList();
    }

    // The folder's join records that can be read, by title.
    private static List<(string Title, JoinRecord Record)> Records(string inputDirectory, string folder)
    {
        var records    = new List<(string, JoinRecord)>();
        var recordPath = RecordFolder(inputDirectory, folder);
        if (!Directory.Exists(recordPath)) return records;

        foreach (var path in Directory.GetFiles(recordPath, "*" + Extension).Order())
        {
            try
            {
                if (FileSettings.Read<JoinRecord>(path) is { } record)
                    records.Add((Path.GetFileName(path)[..^Extension.Length] + ".mkv", record));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                // Its files are listed as ordinary ones.
            }
        }
        return records;
    }

    // ── Records ──────────────────────────────────────────────────────

    private static string RecordFolder(string inputDirectory, string folder) =>
        Path.Combine(inputDirectory, FileSettings.ModeFolder(transcode: false), folder);

    private static string PathFor(string inputDirectory, string folder, string title) =>
        Path.Combine(RecordFolder(inputDirectory, folder), Path.GetFileNameWithoutExtension(title) + Extension);

    public static void Save(string inputDirectory, string folder, string title, IEnumerable<JoinPart> parts) =>
        FileSettings.Write(PathFor(inputDirectory, folder, title), new JoinRecord { Parts = parts.ToList() });

    public static void Delete(string inputDirectory, string folder, string title) =>
        File.Delete(PathFor(inputDirectory, folder, title));

    // The title's own name; its files keep theirs.
    public static void Rename(string inputDirectory, string folder, string oldTitle, string newTitle) =>
        File.Move(PathFor(inputDirectory, folder, oldTitle), PathFor(inputDirectory, folder, newTitle));

    // Changes what is kept of one part. False when the title isn't joined any more.
    public static bool SetCuts(string inputDirectory, string folder, string title, string part, double? start, double? end)
    {
        if (FileSettings.Read<JoinRecord>(PathFor(inputDirectory, folder, title)) is not { } record) return false;
        var index = record.Parts.FindIndex(p => p.File.Equals(part, StringComparison.OrdinalIgnoreCase));
        if (index < 0) return false;
        record.Parts[index] = record.Parts[index] with { Start = start, End = end };
        Save(inputDirectory, folder, title, record.Parts);
        return true;
    }

    // A part's file was renamed (title case, resolution label).
    public static void RenamePart(string inputDirectory, string folder, string oldName, string newName)
    {
        foreach (var (title, record) in Records(inputDirectory, folder))
        {
            var index = record.Parts.FindIndex(part => part.File.Equals(oldName, StringComparison.OrdinalIgnoreCase));
            if (index < 0) continue;
            record.Parts[index] = record.Parts[index] with { File = newName };
            Save(inputDirectory, folder, title, record.Parts);
        }
    }

    // ── Order and name ───────────────────────────────────────────────

    // By part number when every file has its own, so pt10 follows pt9;
    // otherwise by name.
    public static List<string> InOrder(IReadOnlyList<string> files)
    {
        var numbers = files.Select(NumberOf).ToList();
        return numbers.All(number => number != null) && numbers.Distinct().Count() == files.Count
            ? files.OrderBy(NumberOf).ToList()
            : files.Order().ToList();
    }

    // The joined title's name: the first part's without its part number, or
    // null when it has none or is nothing else.
    //   Show - s00e049 - Title - pt1.mkv     → Show - s00e049 - Title.mkv
    //   Interview - Part 1-featurette.mkv    → Interview-featurette.mkv
    public static string? NameFrom(string firstPart)
    {
        if (LastNumber(firstPart) is not { } match) return null;
        var name = Path.GetFileNameWithoutExtension(firstPart).Remove(match.Index, match.Length).Trim();
        return name.Length > 0 ? name + ".mkv" : null;
    }

    private static int? NumberOf(string fileName) =>
        LastNumber(fileName) is { } match
            ? int.Parse(match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value)
            : null;

    private static Match? LastNumber(string fileName) =>
        PartNumber.Matches(Path.GetFileNameWithoutExtension(fileName)).LastOrDefault();
}
