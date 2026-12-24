// ============================================================
// MakeMkvInfo.cs
// ------------------------------------------------------------
// The info stage: `makemkvcon -r --noscan --minlength=0 info <source>`
// run against the backup, logged to the disc's info.log through the
// caller's RipLog session (<Backup>\Logs\<DISC>\), and its TINFO
// lines read into the disc's titles. The source is `iso:<file>` for
// a DVD's image and `file:<folder>` for a Blu-ray's BDMV folder.
//
// TINFO:row,field,code,"value" -- one line per field of each title
// MakeMKV lists. The row is MakeMKV's own title number, the one its
// `mkv` command takes. The fields used:
//    8  chapter count (the chapter check)
//    9  duration, "h:mm:ss"
//   11  the title's size on the disc, in bytes (the rip's size guard;
//       a DVD rip comes out at 0.978-0.981 of it)
//   16  the source it was built from: a playlist ("00800.mpls") or a
//       loose clip ("50201.m2ts"); the Blu-ray key. A playlist can
//       carry a suffix, "00006.mpls(1)" (seen on STAR TREK PICARD S1
//       D1); it is still that playlist (PlaylistFile)
//   24  the DVD title number it comes from (the DVD key)
//   26  the cell segments it covers, e.g. "1-5,6-9"
//   27  the file name its rip will be written under
//
// DVD: the record already holds the title table from the IFO; each
// row is joined to its title by field 24, never by row number
// (--minlength can drop rows). MSG:3027 lines name the titles MakeMKV
// skipped as copies of another ("Title #36 in VTS 10 is equal to title
// #35 and was skipped"): a skipped title has no row and gets SameAs.
// The chapter check: MakeMKV drops the trailing menu-jump cell, so its
// count is the title table's or one fewer. MakeMKV also drops whole
// chapters it takes for copy protection: DvdParts finds them from the
// title's own cells, passes a title that only lost a moment of menu jump,
// and lists one that lost more in parts. A title made of several program
// chains has a row for each, and is listed in parts too, one per row.
//
// Blu-ray: there is no title table, so the titles are made from the
// rows, one per row, keyed by field 16. The chapter check runs
// mkvmerge on each row's playlist (PlaylistChapters): MakeMKV's count
// must equal mkvmerge's or be exactly one higher. MakeMKV adds a
// chapter at the very end of a title (a known MakeMKV behaviour; see
// Known Issues in the reference doc); measured 2026-11-18, every
// mismatch on five Blu-rays was MakeMKV one higher, never any other
// difference.
//
// A row MakeMKV built from a clip ("00024.m2ts") is still played by the
// disc through a playlist: every such row on six Blu-rays measured
// 2026-11-26 was in at least one .mpls (MakeMKV labels a title by its
// clip when it builds it from the clip rather than from a playlist,
// e.g. 1776's single trailers, of which it lists only the play-all
// playlist). So the disc's own playlists are read (MplsReader) and each
// such row is matched to them: it is on a playlist (TitleRecord.
// OnPlaylist) when any playlist plays its clip, and its own playlist
// (DiscPlaylist) is the lowest-numbered one made of that clip alone, or
// failing that, the lowest-numbered one that clip is the main clip of
// (MplsPlaylist.MainClip: once, its longest item, at least 95% of it;
// STAR TREK PICARD S2 D3's features are each their clip then a 1 s clip,
// 2026-12-22), checked against that clip's part of it.
// Its check is by runtime, not chapters: MakeMKV reports 0 chapters for
// every clip row (a bare clip has no marks; measured on all 182), while
// its runtime matched its own playlist's length within 1 second on all
// 182 (MakeMKV prints whole seconds). A clip row played only inside
// longer playlists it isn't the main clip of has nothing of its own to check against and stays
// unverified, with the reason in its note and the log.
//
// A title that fails its check stays Verified = false and is never
// ripped (MakeMkvRip). Every title or row that could not be joined is
// written to the log and reported; nothing is guessed.
//
// Blu-ray: each title's contents are recorded (RecordContents): the
// other titles whose own playlist's clips its playlist plays in full.
// Recorded as a fact, not judged as "play-all" (Andy, 2026-11-27): the
// runtime-sum check it replaces marked 20 of 1776's titles, the movie
// among them. A DVD's contents come from its title sets' cells, read
// with its title table (DiscTitles), and are written to the log here.
// MakeMKV's own segment field (26) can't serve: on a DVD it numbers each
// title's segments from 1 (measured 2026-11-30: THE_CENTENNIAL's title 3,
// titles 1 and 2 played in turn, reads "1-5,6-9", title 2 alone "1-4").
//
// --noscan keeps MakeMKV off the optical drives: without it makemkvcon
// probes every drive at startup even when reading a backup.
// ============================================================

using System.IO;
using System.Text.RegularExpressions;

namespace TranscodeTools;

public static class MakeMkvInfo
{
    // The rip must pass the same value: MakeMKV numbers its titles, and so
    // names its files, after this filter has run.
    public const int MinLength = 0;

    private const string SkippedAsEqualMessage = "3027";

    // "00800.mpls", or one with MakeMKV's suffix, "00006.mpls(1)".
    private const string PlaylistExtension = ".mpls";
    private const string ClipExtension     = ".m2ts";

    private static readonly Regex PlaylistSource =
        new(@"^(?<file>\d+\.mpls)(\(\d+\))?$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

    // The playlist file a title was built from ("00006.mpls" for
    // "00006.mpls(1)"), or null for a clip or no source.
    public static string? PlaylistFile(string? source) =>
        source != null && PlaylistSource.Match(source) is { Success: true } m ? m.Groups["file"].Value : null;

    // One title as MakeMKV lists it. SourceTitle is field 24, which only
    // a DVD's rows carry. Angle is field 15, only on a title with more than
    // one angle (MakeMKV lists one row per angle). VideoSize is the first
    // video stream's SINFO field 19 ("1920x1080"), "" when none is listed.
    public sealed record InfoTitle(
        int    Row,
        int?   SourceTitle,
        int?   Angle,
        string VideoSize,
        string Source,
        int    Chapters,
        string Duration,
        int    Seconds,
        long   SourceBytes,
        string Segments,
        string RipName);

    // Runs the info stage on the backup and fills the record's titles from
    // it: the DVD title table's titles, or for a Blu-ray new titles from
    // MakeMKV's rows. Throws MakeMkvException on failure,
    // OperationCanceledException on cancel. Anything that could not be
    // joined or checked is reported through `progress` and the log.
    // `dvdCells`: the cells each DVD title plays, by its number (DiscTitles.
    // ReadDvd); empty for a Blu-ray.
    public static async Task RunAsync(
        string makeMkvPath,
        string mkvMergePath,
        string backupPath,
        TextWriter log,
        DiscRecord record,
        IReadOnlyDictionary<int, IReadOnlyList<IfoCell>> dvdCells,
        IProgress<string> progress,
        CancellationToken token)
    {
        log.WriteLine($"Disc:   {record.Name}");
        log.WriteLine($"Backup: {backupPath}");
        log.WriteLine(new string('-', 60));
        log.WriteLine();

        try
        {
            var source = record.BluRay ? $"file:{backupPath}" : $"iso:{backupPath}";
            var args   = new[] { "-r", "--noscan", $"--minlength={MinLength}", "info", source };
            var result = await MakeMkv.RunAsync(makeMkvPath, args, log, progress: null, token);

            if (result.ExitCode != 0)
                throw MakeMkv.ExitFailure(result);

            var titles = Parse(result.Lines);
            if (titles.Count == 0)
                throw new MakeMkvException("MakeMKV listed no titles.");

            var problems = new List<string>();
            if (record.BluRay)
            {
                log.WriteLine();
                log.WriteLine("Chapter check (mkvmerge)");
                problems.AddRange(await ApplyBluRayAsync(record, titles, mkvMergePath, backupPath, log, progress, token));
            }
            else
            {
                var skipped = ParseSkipped(result.Lines, problems);
                var notes   = new List<string>();
                problems.AddRange(ApplyDvd(record, titles, skipped, dvdCells, notes));
                SplitLeftOut(record, titles, dvdCells, notes);
                log.WriteLine();
                foreach (var note in notes) log.WriteLine(note);
                LogContents(record, log);
            }

            log.WriteLine();
            foreach (var problem in problems)
            {
                log.WriteLine(problem);
                progress.Report($"skipped: {problem}");
            }
            log.WriteLine($"Info complete: {titles.Count} title(s) listed, " +
                          $"{record.Titles.Count(t => t.RipName != null)} joined, " +
                          $"{record.Titles.Count(t => t.Verified)} passed the chapter check");
        }
        catch (OperationCanceledException)
        {
            log.WriteLine();
            log.WriteLine("Cancelled.");
            throw;
        }
        catch (MakeMkvException ex)
        {
            log.WriteLine();
            log.WriteLine($"Failed: {ex.Message}");
            throw;
        }
    }

    // MakeMKV's SINFO field 1 (the stream's type) code for a video stream,
    // and field 19, its size.
    private const string VideoStreamCode = "6201";
    private const int    StreamTypeField = 1;
    private const int    VideoSizeField  = 19;

    // Reads the TINFO lines into one entry per row, with the size of each
    // row's first video stream from its SINFO lines.
    public static List<InfoTitle> Parse(IEnumerable<string> lines)
    {
        var rows = new SortedDictionary<int, Dictionary<int, string>>();
        var videoSizes = new Dictionary<int, string>();
        var videoStreams = new HashSet<(int Row, int Stream)>();

        foreach (var line in lines)
        {
            if (line.StartsWith("SINFO:", StringComparison.Ordinal))
            {
                ReadVideoSize(line, videoStreams, videoSizes);
                continue;
            }
            if (!line.StartsWith("TINFO:", StringComparison.Ordinal)) continue;

            var fields = RobotLine.Split(line["TINFO:".Length..]);
            if (fields.Count < 4) continue;
            if (!int.TryParse(fields[0], out var row) || !int.TryParse(fields[1], out var id)) continue;

            if (!rows.TryGetValue(row, out var values))
                rows[row] = values = new Dictionary<int, string>();
            values[id] = fields[3];
        }

        return rows.Select(r =>
        {
            var duration = Get(r.Value, 9);
            return new InfoTitle(
                Row:         r.Key,
                SourceTitle: int.TryParse(Get(r.Value, 24).Trim(), out var source) ? source : null,
                Angle:       int.TryParse(Get(r.Value, 15).Trim(), out var angle) ? angle : null,
                VideoSize:   videoSizes.GetValueOrDefault(r.Key, ""),
                Source:      Get(r.Value, 16),
                Chapters:    int.TryParse(Get(r.Value, 8), out var chapters) ? chapters : 0,
                Duration:    duration,
                Seconds:     Seconds(duration),
                SourceBytes: Bytes(Get(r.Value, 11)),
                Segments:    Get(r.Value, 26),
                RipName:     Get(r.Value, 27));
        }).ToList();
    }

    // One SINFO line: "SINFO:row,stream,field,code,value". MakeMKV lists a
    // stream's type (field 1) before its size (field 19), so a video stream
    // is known by the time its size comes; the first video stream's size is
    // the row's.
    private static void ReadVideoSize(string line, HashSet<(int, int)> videoStreams, Dictionary<int, string> videoSizes)
    {
        var fields = RobotLine.Split(line["SINFO:".Length..]);
        if (fields.Count < 5 ||
            !int.TryParse(fields[0], out var row) ||
            !int.TryParse(fields[1], out var stream) ||
            !int.TryParse(fields[2], out var field)) return;

        if (field == StreamTypeField && fields[3] == VideoStreamCode)
            videoStreams.Add((row, stream));
        else if (field == VideoSizeField && videoStreams.Contains((row, stream)))
            videoSizes.TryAdd(row, fields[4]);
    }

    // Reads the MSG:3027 lines into skipped title -> the title MakeMKV kept
    // in its place. The parameters are the title set, the kept title and
    // the skipped title, the titles written "#35". A 3027 line that can't
    // be read that way is added to `problems`.
    public static Dictionary<int, int> ParseSkipped(IEnumerable<string> lines, List<string> problems)
    {
        var skipped = new Dictionary<int, int>();
        foreach (var line in lines)
        {
            if (!line.StartsWith("MSG:", StringComparison.Ordinal)) continue;

            var fields = RobotLine.Split(line["MSG:".Length..]);
            if (fields[0] != SkippedAsEqualMessage) continue;

            if (fields.Count >= 8 &&
                int.TryParse(fields[6].TrimStart('#'), out var kept) &&
                int.TryParse(fields[7].TrimStart('#'), out var copy))
                skipped[copy] = kept;
            else
                problems.Add($"MakeMKV message {SkippedAsEqualMessage} could not be read: {line}");
        }
        return skipped;
    }

    // DVD: fills each title-table title from the row for its title number
    // and runs the chapter check. A title MakeMKV skipped as a copy gets
    // SameAs instead of a row. Returns a line for every title or row that
    // could not be joined, and every skipped title.
    // A title with more than one angle has a row per angle (TOY_STORY_5_DISC2,
    // 2026-12-22: title 1 as rows 0 and 1, "(angle 1)" and "(angle 2)"). Angle 1,
    // the angle a player shows unless switched, is the title's row; the others
    // are reported and not listed (Andy, 2026-12-22: Plex plays only a file's
    // first video track, so a second angle would only be a file of its own).
    // A title with more than one row besides its angles is listed in parts, a
    // row each (DvdParts.SplitChains), with what was found in `notes`.
    private static List<string> ApplyDvd(
        DiscRecord record, List<InfoTitle> titles, Dictionary<int, int> skipped,
        IReadOnlyDictionary<int, IReadOnlyList<IfoCell>> dvdCells, List<string> notes)
    {
        var problems = new List<string>();
        var bySource = new Dictionary<int, List<InfoTitle>>();
        foreach (var info in titles)
        {
            if (info.SourceTitle is not int number)
            {
                problems.Add($"MakeMKV row {info.Row} names no DVD title");
                continue;
            }
            if ((info.Angle ?? 1) != 1)
            {
                problems.Add($"title {number}: angle {info.Angle} (MakeMKV row {info.Row}) not listed, angle 1 is used");
                continue;
            }
            if (!bySource.TryGetValue(number, out var rows))
                bySource[number] = rows = new List<InfoTitle>();
            rows.Add(info);
        }

        var listed = new List<TitleRecord>();
        foreach (var title in record.Titles)
        {
            title.SameAs = null;
            if (!bySource.TryGetValue(title.Number, out var rows))
            {
                listed.Add(title);
                if (skipped.TryGetValue(title.Number, out var kept))
                {
                    title.SameAs = kept;
                    problems.Add($"title {title.Number}: skipped by MakeMKV, same as title {kept}");
                }
                else
                {
                    problems.Add($"title {title.Number}: MakeMKV lists no title for it");
                }
                continue;
            }

            if (rows.Count > 1)
            {
                listed.AddRange(DvdParts.SplitChains(title, rows, dvdCells[title.Number], notes));
                continue;
            }

            var info = rows[0];
            Fill(title, info);
            title.Verified = info.Chapters == title.Chapters || info.Chapters == title.Chapters - 1;
            if (!title.Verified)
                title.Note = $"chapter mismatch: disc says {title.Chapters}, MakeMKV says {info.Chapters}";
            listed.Add(title);
        }
        record.Titles = listed;

        var known = record.Titles.Select(t => t.Number).ToHashSet();
        foreach (var (number, rows) in bySource.Where(s => !known.Contains(s.Key)))
            foreach (var info in rows)
                problems.Add($"MakeMKV row {info.Row} comes from title {number}, which is not in the disc's title table");
        foreach (var (copy, kept) in skipped.Where(s => !known.Contains(s.Key)))
            problems.Add($"MakeMKV says it skipped title {copy} as the same as title {kept}, " +
                         "but that title is not in the disc's title table");
        foreach (var copy in skipped.Keys.Where(bySource.ContainsKey))
            problems.Add($"MakeMKV says it skipped title {copy}, but it also lists a row for it; the row is used");

        return problems;
    }

    // DVD: each title MakeMKV left chapters out of, passed or listed in parts
    // (DvdParts.Split), with what was found in `notes`. One already in parts
    // stays as it is.
    private static void SplitLeftOut(
        DiscRecord record, List<InfoTitle> titles, IReadOnlyDictionary<int, IReadOnlyList<IfoCell>> dvdCells, List<string> notes)
    {
        var listed = titles.ToDictionary(t => t.Row, t => t.Chapters);
        record.Titles = record.Titles
            .SelectMany(t => t.Part == 0 && t.MakeMkvTitle is int row && dvdCells.TryGetValue(t.Number, out var cells)
                ? DvdParts.Split(t, cells, listed[row], notes)
                : new[] { t })
            .ToList();
    }

    // Blu-ray: one title per row, then the chapter check against mkvmerge's
    // count for the row's playlist. Each check is written to the log.
    private static async Task<List<string>> ApplyBluRayAsync(
        DiscRecord record, List<InfoTitle> titles, string mkvMergePath, string backupPath,
        TextWriter log, IProgress<string> progress, CancellationToken token)
    {
        var problems = new List<string>();
        record.Titles = titles.Select(info =>
        {
            var title = new TitleRecord { Number = info.Row + 1 };
            Fill(title, info);
            return title;
        }).ToList();

        var discPlaylists = ReadPlaylists(backupPath, log, problems);

        foreach (var (title, info) in record.Titles.Zip(titles))
        {
            token.ThrowIfCancellationRequested();

            if (PlaylistFile(info.Source) is not { } playlist)
            {
                CheckClip(title, info, discPlaylists, log, problems);
                continue;
            }

            title.OnPlaylist   = true;
            title.DiscPlaylist = playlist;
            progress.Report($"checking chapters of {info.Source}");
            var mpls = Path.Combine(backupPath, "BDMV", "PLAYLIST", playlist);
            title.Chapters = await PlaylistChapters.ReadAsync(mkvMergePath, mpls, token);
            // MakeMKV's extra end chapter: one higher is the same title.
            title.Verified = info.Chapters == title.Chapters || info.Chapters == title.Chapters + 1;
            log.WriteLine($"title {title.Number} {info.Source}: MakeMKV {info.Chapters}, mkvmerge {title.Chapters}" +
                          (!title.Verified                      ? " - MISMATCH"
                           : info.Chapters == title.Chapters + 1 ? " (MakeMKV's extra end chapter)"
                           :                                       ""));
            if (!title.Verified)
                title.Note = $"chapter mismatch: {info.Source} has {title.Chapters}, MakeMKV says {info.Chapters}";
        }

        RecordContents(record, discPlaylists, log);
        return problems;
    }

    // For each title, the other titles whose own playlist's clips are all
    // among its playlist's clips (and not the very same set). A title's own
    // playlist is the one MakeMKV built it from, or for a clip title the
    // playlist of that clip alone (DiscPlaylist); a title with neither, or
    // whose playlist could not be read, has no contents and is in none.
    private static void RecordContents(DiscRecord record, SortedDictionary<string, MplsPlaylist> playlists, TextWriter log)
    {
        var clipsOf = new Dictionary<TitleRecord, HashSet<string>>();
        foreach (var title in record.Titles)
        {
            var own = PlaylistFile(title.Playlist) ?? title.DiscPlaylist;
            if (own != null && playlists.TryGetValue(own, out var playlist))
                clipsOf[title] = playlist.Clips.ToHashSet(StringComparer.OrdinalIgnoreCase);
        }

        SetContents(clipsOf);
        LogContents(record, log);
    }

    // Each title's contents from what it plays (a Blu-ray title's clips, a
    // DVD title's playing cells): the other titles whose parts are all among
    // its own and are not the very same set. A title with no parts contains
    // nothing and is in none.
    public static void SetContents(Dictionary<TitleRecord, HashSet<string>> parts)
    {
        foreach (var (title, own) in parts)
        {
            title.Contains = own.Count == 0
                ? new List<int>()
                : parts.Where(o => o.Key != title && o.Value.Count > 0 && o.Value.IsProperSubsetOf(own))
                       .Select(o => o.Key.Number)
                       .OrderBy(n => n)
                       .ToList();
        }
    }

    private static void LogContents(DiscRecord record, TextWriter log)
    {
        foreach (var title in record.Titles.Where(t => t.Contains.Count > 0).OrderBy(t => t.Number))
            log.WriteLine($"title {title.Number} contains titles {string.Join("+", title.Contains)}");
    }

    // Every playlist on the Blu-ray by file name, in name order. One that
    // can't be read is reported and left out.
    private static SortedDictionary<string, MplsPlaylist> ReadPlaylists(
        string backupPath, TextWriter log, List<string> problems)
    {
        var playlists = new SortedDictionary<string, MplsPlaylist>(StringComparer.OrdinalIgnoreCase);
        var folder = Path.Combine(backupPath, "BDMV", "PLAYLIST");
        foreach (var file in Directory.GetFiles(folder, "*" + PlaylistExtension))
        {
            try
            {
                playlists[Path.GetFileName(file)] = MplsReader.Read(file);
            }
            catch (InvalidDataException ex)
            {
                problems.Add($"{Path.GetFileName(file)} could not be read: {ex.Message}");
            }
        }
        log.WriteLine($"{playlists.Count} playlists read from {folder}");
        return playlists;
    }

    // A row MakeMKV built from a clip, or from no named source: matched to
    // the disc's playlists and checked by runtime against the one made of
    // its clip alone. See the header.
    private static void CheckClip(
        TitleRecord title, InfoTitle info, SortedDictionary<string, MplsPlaylist> playlists,
        TextWriter log, List<string> problems)
    {
        if (!info.Source.EndsWith(ClipExtension, StringComparison.OrdinalIgnoreCase))
        {
            title.Note = info.Source.Length == 0
                ? "MakeMKV named no source for it, so it could not be checked"
                : $"built from {info.Source}, which is neither a playlist nor a clip";
            problems.Add($"title {title.Number}: {title.Note}");
            return;
        }

        var clip       = info.Source[..^ClipExtension.Length];
        var containing = playlists.Where(p => p.Value.Clips.Contains(clip, StringComparer.OrdinalIgnoreCase)).ToList();
        title.OnPlaylist = containing.Count > 0;
        if (containing.Count == 0)
        {
            title.Note = $"built from clip {info.Source}, which no playlist on the disc plays";
            problems.Add($"title {title.Number}: {title.Note}");
            return;
        }

        var own = containing.FirstOrDefault(p => p.Value.Clips.Count == 1);
        var checkedAgainst = own.Key;
        if (own.Key == null)
        {
            own = containing.FirstOrDefault(p =>
                p.Value.MainClip() is { } main && main.Clip.Equals(clip, StringComparison.OrdinalIgnoreCase));
            if (own.Key == null)
            {
                title.Note = $"built from clip {info.Source}, played only inside longer playlists " +
                             $"({string.Join(", ", containing.Select(p => p.Key))}), so it can't be checked on its own";
                problems.Add($"title {title.Number}: {title.Note}");
                return;
            }
            checkedAgainst = $"its clip in {own.Key}";
        }

        title.DiscPlaylist = own.Key;
        var length = own.Value.Clips.Count == 1
            ? own.Value.Length.TotalSeconds
            : own.Value.MainClip()!.Value.Length.TotalSeconds;
        title.Verified = Math.Abs(info.Seconds - length) < 1;
        log.WriteLine($"title {title.Number} {info.Source}: runtime {info.Seconds} s, {checkedAgainst} {length:0.00} s" +
                      (title.Verified ? "" : " - MISMATCH"));
        if (!title.Verified)
            title.Note = $"runtime mismatch: {checkedAgainst} runs {length:0.00} s, MakeMKV says {info.Seconds} s";
    }

    // What every row adds to its title, on either kind of disc.
    public static void Fill(TitleRecord title, InfoTitle info)
    {
        title.MakeMkvTitle = info.Row;
        title.Playlist     = info.Source.Length > 0 ? info.Source : null;
        title.Duration     = info.Duration;
        title.Seconds      = info.Seconds;
        title.SourceBytes  = info.SourceBytes;
        title.Segments     = info.Segments;
        title.RipName      = info.RipName;
        title.VideoSize    = info.VideoSize.Length > 0 ? info.VideoSize : null;
    }

    private static string Get(Dictionary<int, string> values, int id) =>
        values.TryGetValue(id, out var v) ? v : "";

    // "h:mm:ss" to seconds; 0 when it is not in that form.
    private static int Seconds(string duration)
    {
        int total = 0;
        foreach (var part in duration.Split(':'))
        {
            if (!int.TryParse(part, out var n)) return 0;
            total = total * 60 + n;
        }
        return total;
    }

    // Field 11 is the exact byte count. Field 10 is the human-readable
    // size ("4.4 GB") and is no use here.
    private static long Bytes(string value)
    {
        var digits = value.Replace(",", "").Replace(" ", "").Trim();
        return long.TryParse(digits, out var n) ? n : 0;
    }
}
