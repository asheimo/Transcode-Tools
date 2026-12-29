// ============================================================
// FileListing.cs
// ------------------------------------------------------------
// How files are listed in the boxes that ask before overwriting:
// Remux and Transcode's Run window (overwrite and Completed\ boxes)
// and Rip mode's Rip Disc confirm (Andy, 2026-12-01: Rip lists them
// as Remux does). One place, so every box names files the same way.
//
// A file is named by its movie or show (the folder name without its
// {tags}, year kept so remakes stay apart), then what the file is
// (Andy, 2026-11-29):
//   extra      1776 (1972) - Privy
//   edition    1776 (1972) - Director's Cut
//   main title 1776 (1972)
//   episode    SPY x FAMILY (2022) - s01e01 - OPERATION STRIX
//   any other  1776 (1972) - Molasses to Rum
// ============================================================

using System.IO;
using System.Text.RegularExpressions;

namespace TranscodeTools;

internal static class FileListing
{
    // Lines of a list before it is cut short.
    public const int MaxLines = 20;

    // A Plex tag ({tmdb-N}, {edition-X}) with the space before it.
    internal static readonly Regex PlexTags  = new(@"\s*\{[^{}]*\}");
    private static readonly Regex EditionTag = new(@"\{edition-([^{}]+)\}", RegexOptions.IgnoreCase);

    // folder is relative to the folder being run ("Movie (Year)" or
    // "Show\Season 01").
    public static string DisplayName(string folder, string fileName)
    {
        var top   = folder.Split(Path.DirectorySeparatorChar)[0];
        var title = PlexTags.Replace(top, "").Trim();
        var name  = Path.GetFileNameWithoutExtension(fileName);

        var episode = MainWindow.EpisodePattern.Match(name);
        if (episode.Success)
            return $"{title} - {name[episode.Index..]}";

        var lastDash = name.LastIndexOf('-');
        if (lastDash > 0 && TitleType.Extras.Any(t =>
                t.Suffix.Equals(name[(lastDash + 1)..], StringComparison.OrdinalIgnoreCase)))
            return $"{title} - {name[..lastDash].Trim()}";

        var edition = EditionTag.Match(name);
        if (edition.Success) return $"{title} - {edition.Groups[1].Value}";

        var bare = MainWindow.ResolutionSuffix.Replace(PlexTags.Replace(name, ""), "").Trim();
        return bare.StartsWith(title, StringComparison.OrdinalIgnoreCase) ? bare : $"{title} - {bare}";
    }

    // The files' display names, one per line, the first MaxLines then
    // "...and N more".
    public static string Lines(IReadOnlyList<(string Folder, string FileName)> files)
    {
        var listed = string.Join("\n", files.Take(MaxLines).Select(f => DisplayName(f.Folder, f.FileName)));
        return files.Count > MaxLines ? $"{listed}\n…and {files.Count - MaxLines} more" : listed;
    }
}
