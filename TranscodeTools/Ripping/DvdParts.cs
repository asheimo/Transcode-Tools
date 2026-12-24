// ============================================================
// DvdParts.cs
// ------------------------------------------------------------
// DVD titles listed in parts (Andy, 2026-12-23): 3.1, 3.2. There are two
// ways a title comes to be: MakeMKV leaves chapters of it out (Split), or
// lists it more than once (SplitChains).
//
// Chapters left out:
// A disc can put several videos in one title, a chapter each, and send the
// player back to its menu after every one. Weird_Al_Yankovic's title 3 is
// The Tomorrow Show, 4:38, then The Weird Al Show, 3:15; each ends in a
// jump, and the menu starts the second at its chapter. MakeMKV plays a
// title from its start, comes to the first jump and drops what follows
// ("Cells 2-3 were removed from title end"), so it lists 4:38 of 7:55. The
// same jumps are used as copy protection, which is why it does so.
//
// Its segment field (TINFO 26) says which of the title's cells it kept, as
// their numbers from 1 (measured 2026-12-23 on 213 titles of 17 DVDs: the
// cells it names add up to the size it gives, to within 100 KB). So the
// chapters it left out are known without repeating its reasoning:
//   - none of them as long as ShortestPart: nothing is lost, and the title
//     passes the chapter check. Four of SB30NNW1's titles had failed it over
//     half-second chapters that only lead back to the menu;
//   - otherwise the title becomes parts, a row each: 3.1 what MakeMKV
//     lists, ripped as any title, and 3.2 on what it left out, ripped by
//     asking MakeMKV for those chapters (MakeMkvRip). Chapters left out in
//     a row are one part, unless the disc jumps away between them.
//
// Left as it was, with why in the log: a title whose missing chapters have
// more than one angle, and one whose segments or chapter count don't fit
// the disc's own tables. A chapter only partly left out is logged too: a
// pick can't tell the pieces of a chapter apart.
//
// Listed more than once: a title can be made of several program chains, with
// the disc's commands choosing which one plays. LOONEY_TUNES' title 21 is
// four copyright warnings, chosen by the player's region, and its title 23
// the FBI warning, then the Warner logo. MakeMKV lists every chain as a title
// of its own ("Title #21/1 was added"), all with the same title number. Each
// becomes a part, matched to its chain by its size on the disc: the rows come
// in the chains' order, but a chain MakeMKV drops has none.
// ============================================================

using System.Text.RegularExpressions;

namespace TranscodeTools;

public static class DvdParts
{
    // Seconds. A missing part shorter than this is not worth a row.
    private const double ShortestPart = 2;

    // Bytes. How far MakeMKV's size for a title can be from its cells': the
    // most measured was under 100 KB.
    private const long SizeTolerance = 100 * 1024;

    // "7-19", "1-10,11" or "1,2,3".
    private static readonly Regex PlainSegments = new(@"^\d+(-\d+)?(,\d+(-\d+)?)*$", RegexOptions.Compiled);

    // The rows `title` becomes: itself, or its parts. `cells` are the cells
    // it plays (Ifo.ReadTitleCells) and `listedChapters` MakeMKV's count for
    // it. What was found goes in `notes`, a line each.
    public static IReadOnlyList<TitleRecord> Split(
        TitleRecord title, IReadOnlyList<IfoCell> cells, int listedChapters, List<string> notes)
    {
        var whole = new[] { title };
        if (KeptCells(title.Segments, cells) is not { } kept)
        {
            if (!title.Verified)
                notes.Add($"title {title.Number}: MakeMKV's segments \"{title.Segments}\" don't fit the disc's {cells.Count} cells, " +
                          "so what it left out is not known");
            return whole;
        }

        var keptChapters = kept.Select(c => c.Chapter).Where(c => c > 0).ToHashSet();
        foreach (var chapter in cells.Except(kept).Where(c => keptChapters.Contains(c.Chapter)).GroupBy(c => c.Chapter))
            if (chapter.Sum(c => c.Length) >= ShortestPart)
                notes.Add($"title {title.Number}: MakeMKV left out {chapter.Sum(c => c.Length):0.0} s of chapter {chapter.Key}");

        var missing = Runs(cells.Where(c => c.Chapter > 0 && !keptChapters.Contains(c.Chapter)));
        if (missing.Count == 0) return whole;
        if (listedChapters != keptChapters.Count)
        {
            if (!title.Verified)
                notes.Add($"title {title.Number}: MakeMKV says {listedChapters} chapters, but its segments cover {keptChapters.Count}");
            return whole;
        }

        var worthARow = missing.Where(r => r.Sum(c => c.Length) >= ShortestPart).ToList();
        if (worthARow.Count == 0)
        {
            if (!title.Verified)
            {
                title.Verified = true;
                title.Note     = "";
                notes.Add($"title {title.Number}: MakeMKV left out {Chapters(ChaptersOf(missing.SelectMany(r => r)))}, " +
                          $"{missing.Sum(r => r.Sum(c => c.Length)):0.0} s, too short to matter: passed");
            }
            return whole;
        }
        if (worthARow.Any(r => r.Any(c => c.Angle)))
        {
            notes.Add($"title {title.Number}: MakeMKV left out {Chapters(ChaptersOf(worthARow.SelectMany(r => r)))}, " +
                      "which have more than one angle: not split");
            return whole;
        }

        title.PartChapters = keptChapters.Order().ToList();
        title.Verified     = true;
        title.Note         = "";
        // What the whole title holds isn't true of a part of it.
        title.Contains     = new List<int>();
        var parts = worthARow.Select(r => MissingPart(title, r))
                             .Append(title)
                             .OrderBy(t => t.PartChapters[0])
                             .ToList();
        for (int i = 0; i < parts.Count; i++)
        {
            parts[i].Part = i + 1;
            if (parts[i].IsLeftOut) parts[i].RipName = $"title {parts[i].Label}";
        }
        notes.Add($"title {title.Number}: MakeMKV left out {Chapters(ChaptersOf(worthARow.SelectMany(r => r)))}. Listed as " +
                  string.Join(", ", parts.Select(p => $"{p.Label} ({Chapters(p.PartChapters)}, {p.Duration})")));
        return parts;
    }

    // The parts of a title MakeMKV lists more than once: one for each of
    // `rows`, its rows for the title in their order, each the program chain
    // it was made from. What was found goes in `notes`. Throws
    // MakeMkvException when a row matches no chain.
    public static IReadOnlyList<TitleRecord> SplitChains(
        TitleRecord title, IReadOnlyList<MakeMkvInfo.InfoTitle> rows, IReadOnlyList<IfoCell> cells, List<string> notes)
    {
        var chains = new Queue<List<IfoCell>>(cells.GroupBy(c => c.Chain).Select(g => g.ToList()));
        var parts  = new List<TitleRecord>();
        foreach (var row in rows)
        {
            List<IfoCell>? kept = null;
            List<IfoCell>  chain = new();
            while (kept == null && chains.TryDequeue(out var next))
            {
                chain = next;
                kept  = KeptCells(row.Segments, chain) is { } match &&
                        Math.Abs(match.Sum(c => c.Bytes) - row.SourceBytes) <= SizeTolerance ? match : null;
                if (kept == null)
                    notes.Add($"title {title.Number}: MakeMKV lists nothing for its {Chapters(ChaptersOf(chain))}, " +
                              $"{chain.Sum(c => c.Length):0.0} s");
            }
            if (kept == null)
                throw new MakeMkvException(
                    $"MakeMKV lists title {title.Number} more than once, and its row {row.Row} matches no part of that title on the disc.");
            parts.Add(ChainPart(title, row, chain, kept, parts.Count + 1));
        }
        foreach (var chain in chains)
            notes.Add($"title {title.Number}: MakeMKV lists nothing for its {Chapters(ChaptersOf(chain))}, {chain.Sum(c => c.Length):0.0} s");

        notes.Add($"title {title.Number}: MakeMKV lists it {rows.Count} times. Listed as " +
                  string.Join(", ", parts.Select(p => $"{p.Label} ({Chapters(p.PartChapters)}, {p.Duration})")));
        return parts;
    }

    // Chapter numbers as MakeMKV's manual mode takes them, and as the log
    // shows them: "1-3,5".
    public static string Ranges(IEnumerable<int> chapters)
    {
        var ranges = new List<(int First, int Last)>();
        foreach (var chapter in chapters)
        {
            if (ranges.Count > 0 && ranges[^1].Last == chapter - 1)
                ranges[^1] = (ranges[^1].First, chapter);
            else
                ranges.Add((chapter, chapter));
        }
        return string.Join(",", ranges.Select(r => r.First == r.Last ? $"{r.First}" : $"{r.First}-{r.Last}"));
    }

    private static string Chapters(IReadOnlyCollection<int> chapters) =>
        $"{(chapters.Count == 1 ? "chapter" : "chapters")} {Ranges(chapters)}";

    // The cells MakeMKV kept, or null when its segments aren't plain numbers
    // (a title with angles has "(5,7)") or name a cell the title doesn't have.
    private static List<IfoCell>? KeptCells(string segments, IReadOnlyList<IfoCell> cells)
    {
        if (!PlainSegments.IsMatch(segments)) return null;

        var kept = new List<IfoCell>();
        foreach (var segment in segments.Split(','))
        {
            var ends  = segment.Split('-');
            var first = int.Parse(ends[0]);
            var last  = int.Parse(ends[^1]);
            if (first < 1 || last < first || last > cells.Count) return null;
            kept.AddRange(cells.Skip(first - 1).Take(last - first + 1));
        }
        return kept;
    }

    // The cells in runs of chapters that follow one another with no jump
    // away in between.
    private static List<List<IfoCell>> Runs(IEnumerable<IfoCell> cells)
    {
        var runs = new List<List<IfoCell>>();
        foreach (var cell in cells)
        {
            var before = runs.Count > 0 ? runs[^1][^1] : null;
            if (before == null || (cell.Chapter != before.Chapter && (cell.Chapter != before.Chapter + 1 || before.Leaves)))
                runs.Add(new List<IfoCell>());
            runs[^1].Add(cell);
        }
        return runs;
    }

    private static List<int> ChaptersOf(IEnumerable<IfoCell> cells) =>
        cells.Select(c => c.Chapter).Distinct().Order().ToList();

    // A part that is a whole program chain, with MakeMKV's row for it. It
    // passes when nothing worth a row was left out of the chain and MakeMKV's
    // chapter count is the kept cells' own.
    private static TitleRecord ChainPart(
        TitleRecord title, MakeMkvInfo.InfoTitle row, List<IfoCell> chain, List<IfoCell> kept, int number)
    {
        var part = new TitleRecord
        {
            Number       = title.Number,
            Part         = number,
            PartChapters = ChaptersOf(chain),
            Vts          = title.Vts,
            VtsTitle     = title.VtsTitle,
            Angles       = title.Angles,
            Chapters     = ChaptersOf(chain).Count,
        };
        MakeMkvInfo.Fill(part, row);

        var keptChapters = ChaptersOf(kept);
        var leftOut      = chain.Where(c => !keptChapters.Contains(c.Chapter)).ToList();
        if (leftOut.Sum(c => c.Length) >= ShortestPart)
            part.Note = $"MakeMKV left out {Chapters(ChaptersOf(leftOut))}, {leftOut.Sum(c => c.Length):0.0} s";
        else if (row.Chapters != keptChapters.Count)
            part.Note = $"chapter mismatch: disc says {keptChapters.Count}, MakeMKV says {row.Chapters}";
        part.Verified = part.Note.Length == 0;
        return part;
    }

    // A part MakeMKV left out: its length and size are the disc's own, the
    // size being what its rip is checked against.
    private static TitleRecord MissingPart(TitleRecord title, List<IfoCell> cells)
    {
        var chapters = ChaptersOf(cells);
        var length   = TimeSpan.FromSeconds((int)cells.Sum(c => c.Length));
        return new TitleRecord
        {
            Number       = title.Number,
            PartChapters = chapters,
            Vts          = title.Vts,
            VtsTitle     = title.VtsTitle,
            Angles       = title.Angles,
            Chapters     = chapters.Count,
            Duration     = $"{(int)length.TotalHours}:{length:mm\\:ss}",
            Seconds      = (int)length.TotalSeconds,
            SourceBytes  = cells.Sum(c => c.Bytes),
            VideoSize    = title.VideoSize,
            Verified     = true,
        };
    }
}
