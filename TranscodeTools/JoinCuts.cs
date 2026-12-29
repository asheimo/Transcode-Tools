// ============================================================
// JoinCuts.cs
// ------------------------------------------------------------
// Cutting the start or end off the parts of a joined title, such as
// credits in the middle (Andy, 2026-12-28), and the preview of a join.
//
// mkvmerge cuts and joins in one command (--split parts:) without
// encoding anything, so a cut can only fall on a start point: a picture
// stored whole, about every half second on a disc. It takes the first
// start point at or after the time given, on the joined file's clock.
// Each time given is therefore half way between the wanted start point
// and the one before it, which leaves room for the clock being a few
// hundredths out where one file follows another.
// ============================================================

using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace TranscodeTools;

// A file to join, with its cuts in seconds; null for none.
internal sealed record JoinInput(string Path, double? Start, double? End);

internal static class JoinCuts
{
    // Seconds searched each side of a time for start points.
    private const double Reach = 15;

    // ── Cuts ─────────────────────────────────────────────────────────

    // The start point after the time, or before it; null when there is none.
    // orAt: one at the time itself counts too.
    public static async Task<double?> NextStartPointAsync(string path, double time, bool forward, bool orAt = false)
    {
        // The time may be a start point's own, a hair off.
        var past   = orAt ? -0.02 : 0.02;
        var points = await FfprobeService.ProbeStartPointsAsync(path, time - Reach, time + Reach);
        var beyond = points.Where(point => forward ? point > time + past : point < time - past).ToList();
        return beyond.Count == 0 ? null : forward ? beyond[0] : beyond[^1];
    }

    // A cut's time as it is shown.
    public static string Label(double seconds) =>
        TimeSpan.FromSeconds(seconds).ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture);

    // mkvmerge's option for the files' cuts, or "" when there are none.
    public static async Task<string> SplitOptionAsync(IReadOnlyList<JoinInput> files)
    {
        if (files.All(file => file.Start == null && file.End == null)) return "";

        var option = new StringBuilder(" --split parts:");
        var from   = files[0].Start is { } first ? await AimAsync(files[0].Path, first) : 0;
        double offset = 0;   // where the file starts on the joined clock

        for (var i = 0; i < files.Count - 1; i++)
        {
            var (file, next) = (files[i], files[i + 1]);
            var length = await FfprobeService.ProbeDurationAsync(file.Path);

            // Parts that meet with nothing cut need no range of their own.
            if (file.End != null || next.Start != null)
            {
                var points = await FfprobeService.ProbeStartPointsAsync(file.Path, length - Reach, length + Reach);
                var seam   = offset + (points.LastOrDefault(length - 1) + length) / 2;
                var end    = file.End is { } cut ? offset + await AimAsync(file.Path, cut) : seam;
                option.Append($"{Clock(from)}-{Clock(end)},+");
                from = next.Start is { } start ? offset + length + await AimAsync(next.Path, start) : seam;
            }
            offset += length;
        }

        option.Append($"{Clock(from)}-");
        if (files[^1].End is { } last) option.Append(Clock(offset + await AimAsync(files[^1].Path, last)));
        return option.ToString();
    }

    // The time that makes mkvmerge cut at the start point nearest to `time`.
    internal static async Task<double> AimAsync(string path, double time)
    {
        var points = await FfprobeService.ProbeStartPointsAsync(path, time - Reach, time + Reach);
        if (points.Count == 0) return time;
        var wanted = points.MinBy(point => Math.Abs(point - time));
        return (points.LastOrDefault(point => point < wanted, wanted) + wanted) / 2;
    }

    internal static string Clock(double seconds) =>
        TimeSpan.FromSeconds(Math.Max(0, seconds)).ToString(@"hh\:mm\:ss\.fff", CultureInfo.InvariantCulture);

    // ── Preview ──────────────────────────────────────────────────────

    // Seconds shown each side of a join.
    private const double PreviewSide = 10;

    // Where previews are made; emptied before each and when its window closes.
    public static string PreviewFolder => Path.Combine(Path.GetTempPath(), "TranscodeTools", "JoinPreview");

    // Joins a short piece from each side of every place the files meet, cut
    // as the run would cut them, and returns the file. The pieces are copied
    // out with ffmpeg, which goes straight to a time; mkvmerge would read each
    // file from its beginning. Throws InvalidOperationException when a tool fails.
    public static async Task<string> MakePreviewAsync(string title, IReadOnlyList<JoinInput> files)
    {
        DeletePreview();
        Directory.CreateDirectory(PreviewFolder);

        var tracks = new List<List<JoinTrack>>();
        foreach (var file in files) tracks.Add(await FfprobeService.ProbeJoinTracksAsync(file.Path));
        var addSetup = JoinCheck.SetupDiffers(tracks);

        var pieces = new List<JoinInput>();
        for (var i = 0; i < files.Count - 1; i++)
        {
            var (file, next) = (files[i], files[i + 1]);
            var end = file.End ?? await FfprobeService.ProbeDurationAsync(file.Path);
            pieces.Add(await CopyPieceAsync(file, Math.Max(file.Start ?? 0, end - PreviewSide), null,
                                            JoinCheck.VideoOf(tracks[i]), addSetup, pieces.Count));
            pieces.Add(await CopyPieceAsync(next, null, (next.Start ?? 0) + PreviewSide,
                                            JoinCheck.VideoOf(tracks[i + 1]), addSetup, pieces.Count));
        }

        var preview = Path.Combine(PreviewFolder, title);
        await RunAsync(
            CommandBuilder.BuildKeepAllCommand(preview, pieces.Select(p => p.Path).ToList(), await SplitOptionAsync(pieces)),
            highestGoodExit: 1);   // 1: finished with warnings
        return preview;
    }

    // Copies the end of a file (from `from`, keeping its End cut) or the start
    // of one (up to `to`, keeping its Start cut), with room around the cut.
    private static async Task<JoinInput> CopyPieceAsync(JoinInput file, double? from, double? to, JoinTrack? video,
                                                        bool addSetup, int number)
    {
        // The piece begins at a start point, a little before a Start cut. Asked
        // for that point's own time ffmpeg can take the one before it, so it is
        // asked for a time half way to the next.
        var wanted = Math.Max(0, from ?? (file.Start ?? 0) - 3);
        var points = await FfprobeService.ProbeStartPointsAsync(file.Path, wanted - Reach, wanted + Reach);
        var begin  = points.LastOrDefault(point => point <= wanted, points.FirstOrDefault());
        var stop   = to ?? (file.End is { } end ? end + 3 : null);

        var seek   = begin == points.FirstOrDefault() && wanted < Reach
            ? 0   // the file's own start
            : (begin + points.FirstOrDefault(point => point > begin, begin)) / 2;

        var piece  = Path.Combine(PreviewFolder, $"piece{number}.mkv");
        var length = stop is { } until ? $" -t {Number(until - seek)}" : "";
        var setup  = addSetup && video?.Format is "h264" or "hevc" ? $" -bsf:v {video!.Format}_mp4toannexb" : "";
        await RunAsync($"\"{AppSettings.Instance.FFmpeg_Path}\" -y -hide_banner -loglevel error " +
                       $"-ss {Number(seek)} -i \"{file.Path}\"{length} -map 0 -map -0:t? -map_chapters -1 -c copy{setup} \"{piece}\"",
                       highestGoodExit: 0);

        // The piece has a clock of its own.
        var pieceBegin = (await FfprobeService.ProbeStartPointsAsync(piece, 0, Reach)).FirstOrDefault();
        var shift      = pieceBegin - begin;
        return new JoinInput(piece, from == null ? file.Start + shift : null, to == null ? file.End + shift : null);
    }

    public static void DeletePreview()
    {
        if (Directory.Exists(PreviewFolder)) Directory.Delete(PreviewFolder, recursive: true);
    }

    private static string Number(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    private static async Task RunAsync(string command, int highestGoodExit)
    {
        var (exe, args) = CommandBuilder.SplitCommand(command);
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo(exe, args)
            {
                RedirectStandardOutput = true,
                RedirectStandardError  = true,
                UseShellExecute        = false,
                CreateNoWindow         = true,
            },
        };
        process.Start();
        // Both are read at once: a tool stops when either fills up unread.
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode < 0 || process.ExitCode > highestGoodExit)
            throw new InvalidOperationException($"{Path.GetFileName(exe)} stopped with an error:\n{await errors}{await output}".Trim());
    }
}
