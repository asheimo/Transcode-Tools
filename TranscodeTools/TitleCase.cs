// ============================================================
// TitleCase.cs
// ------------------------------------------------------------
// Title case for folder, movie file and extras names, used by Remux's File Name
// Corrections (MainWindow). Only the part before the last dash is
// changed; what follows it ("-featurette", "- The Wrath of Khan",
// "-1080p") and any Plex tag in braces stay exactly as written.
//
//   Each word is capitalised, then
//   - small words (a, of, the, ...) are lowercase, except as the first
//     or last word, or the first after a dash, colon or bracket
//   - Roman numerals from II to XXXIX are uppercase
//   - an entry on the user's list (AppSettings.TitleCaseAcronyms) is
//     written as the list has it, exact words only, so AAC doesn't touch
//     Isaac. A # in an entry stands for any number: #th writes 50th
// ============================================================

using System.Globalization;
using System.Text.RegularExpressions;

namespace TranscodeTools;

internal static class TitleCase
{
    private static readonly TextInfo EnglishText = new CultureInfo("en-US").TextInfo;

    private static readonly string[] SmallWords =
    [
        "a", "an", "and", "as", "at", "but", "by", "for", "from", "in",
        "nor", "of", "on", "or", "the", "to", "vs", "with",
    ];

    // Plex tags such as {tmdb-9334} and {edition-Extended}: left exactly as
    // written, since Plex reads them as typed.
    private static readonly Regex PlexTag = new(@"\{[^{}]*\}", RegexOptions.Compiled);

    // Stands in for a Plex tag while the rest of the name is changed. A
    // private-use character: not a letter, and case changes leave it alone.
    private const char TagMark = '\uE000';

    private const string WordStart = @"(?<![\p{L}\p{N}'])";
    private const string WordEnd   = @"(?![\p{L}\p{N}'])";

    private static readonly Regex Word = new(@"[\p{L}\p{N}']+", RegexOptions.Compiled);

    // A small word stands on its own, after a space or a dash. One letter
    // of an abbreviation (S.W.A.T.) or an initial (J. A. Bayona) doesn't.
    private static readonly Regex SmallWord = new(
        @"(?<=[\s-])(?:" + string.Join('|', SmallWords) + ")" + WordEnd + @"(?!(?<!vs)\.)",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // A dash, colon or bracket just before a word: the word starts a new
    // part of the title. "Step-by-Step" doesn't count, having no space.
    private static readonly Regex PartStart = new(@"(?:[-–:]\s+|[(\[]\s*)$", RegexOptions.Compiled);

    // Two letters or more, so a lone I, V or X is left to the rules above.
    private static readonly Regex RomanNumeral = new(
        WordStart + "(?=[IVX]{2})X{0,3}(?:IX|IV|V?I{0,3})" + WordEnd,
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    public static string Apply(string name, IEnumerable<string> acronyms)
    {
        // Lifted out first, so a dash inside a tag is never taken for the
        // last dash.
        var tags = PlexTag.Matches(name).Select(m => m.Value).ToList();
        name = PlexTag.Replace(name, TagMark.ToString());

        var lastDash = name.LastIndexOf('-');
        var title    = lastDash > 0 ? name[..lastDash] : name;
        var rest     = lastDash > 0 ? name[lastDash..] : "";

        title = EnglishText.ToTitleCase(title.ToLowerInvariant());
        title = LowerSmallWords(title);
        title = RomanNumeral.Replace(title, m => m.Value.ToUpperInvariant());
        foreach (var acronym in acronyms.Where(a => a.Length > 0))
            title = WriteAsListed(title, acronym);

        var result = title + rest;
        foreach (var tag in tags)
        {
            var at = result.IndexOf(TagMark);
            result = result[..at] + tag + result[(at + 1)..];
        }
        return result;
    }

    // A movie file's name. One that starts with its folder's name takes the
    // folder's spelling, so the two match (Andy, 2026-04-18); the rest of it
    // (Plex tags, "-1080p") stays as written. Any other is title cased.
    public static string ApplyToMovieFile(string name, string folderName, IEnumerable<string> acronyms)
    {
        var title = FileListing.PlexTags.Replace(folderName, "").Trim();
        var matches = title.Length > 0 &&
                      name.StartsWith(title, StringComparison.OrdinalIgnoreCase) &&
                      (name.Length == title.Length || !char.IsLetterOrDigit(name[title.Length]));
        return matches ? title + name[title.Length..] : Apply(name, acronyms);
    }

    // Writes every match of one list entry the way the entry has it, with
    // the title's own number in place of each #.
    private static string WriteAsListed(string title, string entry)
    {
        var pieces  = entry.Split('#');
        var pattern = string.Join(@"(\d+)", pieces.Select(Regex.Escape));
        // The apostrophe of '90s doesn't make the number part of a longer word.
        var start   = entry[0] == '#' ? @"(?<![\p{L}\p{N}])" : WordStart;

        return Regex.Replace(title, start + pattern + WordEnd,
            m => pieces[0] + string.Concat(pieces.Skip(1).Select((piece, i) => m.Groups[i + 1].Value + piece)),
            RegexOptions.IgnoreCase);
    }

    private static string LowerSmallWords(string title)
    {
        // The last word of the title itself: a year after it doesn't count.
        var words = Word.Matches(title);
        var first = words.FirstOrDefault();
        var last  = words.LastOrDefault(w => w.Value.Any(char.IsLetter));

        return SmallWord.Replace(title, w =>
            w.Index == first?.Index || w.Index == last?.Index || PartStart.IsMatch(title[..w.Index])
                ? w.Value
                : w.Value.ToLowerInvariant());
    }
}
