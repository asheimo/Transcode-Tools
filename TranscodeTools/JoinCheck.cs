// ============================================================
// JoinCheck.cs
// ------------------------------------------------------------
// Whether files can be joined into one title (JoinedTitles), as the
// rows of the table JoinCompareDialog shows.
//
// Measured on test clips, 2026-12-28:
//   - mkvmerge refuses parts whose format, picture size or audio
//     channels differ, or with a track the first part doesn't have
//   - it joins mixed frame rates with every frame kept, but a
//     transcode then forces them all to the first part's rate and
//     loses some (961 of 1080 left). ffprobe only names the first
//     rate, so the join is tagged (RatesTag) for Transcode to know
//   - it warns when the video's setup data differs. Such a file plays
//     when each part carries its setup in the video itself, and breaks
//     at the join when the setup is only in the file's header. Discs
//     carry it in the video; AddSetupCommand adds it where it's missing
// ============================================================

using System.Globalization;

namespace TranscodeTools;

// One track of a part. Setup: the decoder setup data in the file's header.
internal sealed record JoinTrack(
    int Index, string Type, string Format, string Profile, int Level, string Size, double FrameRate,
    bool Interlaced, int Channels, string Layout, string SampleRate, string Language, byte[] Setup);

internal enum JoinVerdict
{
    Same,
    Differs,      // joins, but the result should be checked
    CannotJoin,
}

// One line of the table: a value per part.
internal sealed record JoinRow(string Label, IReadOnlyList<string> Values, JoinVerdict Verdict);

internal static class JoinCheck
{
    // parts: each part's tracks, in the order they are joined.
    public static List<JoinRow> Compare(IReadOnlyList<List<JoinTrack>> parts)
    {
        var videos = parts.Select(VideoOf).ToList();
        var rows   = new List<JoinRow>
        {
            Row("Video format", videos, v => v?.Format,                        JoinVerdict.CannotJoin),
            Row("Picture size", videos, v => v?.Size,                          JoinVerdict.CannotJoin),
            Row("Frame rate",   videos, v => v == null ? null : Rate(v),       JoinVerdict.Differs),
            Row("Scan",         videos, v => v == null ? null : v.Interlaced ? "Interlaced" : "Progressive",
                JoinVerdict.Differs),
        };
        // The setup data holds these too, so it only says more when they match.
        if (rows.All(row => row.Verdict != JoinVerdict.CannotJoin)) rows.Add(SetupRow(videos));

        // Tracks are matched by their number, as mkvmerge does.
        var counts = new Dictionary<string, int>();
        foreach (var index in parts.SelectMany(p => p).Where(t => t.Type != "video").Select(t => t.Index).Distinct().Order())
        {
            var tracks  = parts.Select(p => p.FirstOrDefault(t => t.Index == index && t.Type != "video")).ToList();
            var type    = tracks.First(t => t != null)!.Type;
            var number  = counts[type] = counts.GetValueOrDefault(type) + 1;
            var verdict = tracks.Select(t => (t?.Type, t?.Format, t?.Channels, t?.SampleRate)).Distinct().Count() > 1
                ? JoinVerdict.CannotJoin
                : tracks.Select(t => t!.Language).Distinct().Count() > 1 ? JoinVerdict.Differs : JoinVerdict.Same;

            var showRate = tracks.OfType<JoinTrack>().Select(t => t.SampleRate).Distinct().Count() > 1;
            rows.Add(new JoinRow($"{(type == "audio" ? "Audio" : "Subtitle")} {number}",
                                 tracks.Select(t => Describe(t, showRate)).ToList(), verdict));
        }
        return rows;
    }

    // Whether the parts' video setup data differs in a way that matters to
    // the decoder.
    public static bool SetupDiffers(IReadOnlyList<List<JoinTrack>> parts) =>
        parts.Select(VideoOf).Select(SetupKey).Distinct().Count() > 1;

    // The tag a join has when its parts' frame rates differ, naming them.
    public const string RatesTag = "MIXED_FRAME_RATES";

    // The tag as the file mkvmerge's --global-tags reads, or null when the
    // parts have one rate.
    public static string? RatesTagXml(IReadOnlyList<List<JoinTrack>> parts)
    {
        var rates = parts.Select(VideoOf).OfType<JoinTrack>().Select(Rate).Distinct().ToList();
        return rates.Count < 2 ? null : $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <Tags><Tag><Targets/><Simple><Name>{RatesTag}</Name><String>{string.Join(", ", rates)}</String></Simple></Tag></Tags>
            """;
    }

    public static JoinTrack? VideoOf(List<JoinTrack> part) => part.FirstOrDefault(t => t.Type == "video");

    // ── Rows ─────────────────────────────────────────────────────────

    private static JoinRow Row(string label, List<JoinTrack?> videos, Func<JoinTrack?, string?> value,
                               JoinVerdict whenDifferent)
    {
        var values = videos.Select(v => value(v) ?? "none").ToList();
        return new JoinRow(label, values, values.Distinct().Count() == 1 ? JoinVerdict.Same : whenDifferent);
    }

    // The profile and level, with a number for each different setup when
    // those alone don't tell the parts apart.
    private static JoinRow SetupRow(List<JoinTrack?> videos)
    {
        var keys   = videos.Select(SetupKey).ToList();
        var setups = keys.Distinct().ToList();
        var values = videos.Select(SetupLabel).ToList();
        if (setups.Count > 1 && values.Distinct().Count() < setups.Count)
            values = values.Select((value, i) => $"{value} (setup {setups.IndexOf(keys[i]) + 1})").ToList();
        return new JoinRow("Video setup", values, setups.Count == 1 ? JoinVerdict.Same : JoinVerdict.Differs);
    }

    private static string SetupLabel(JoinTrack? video) => video == null ? "none" : video.Format switch
    {
        "h264" => $"{video.Profile} {Decimal(video.Level / 10.0, "0.0")}",
        "hevc" => $"{video.Profile} {Decimal(video.Level / 30.0, "0.0")}",
        _      => video.Profile,
    };

    // The setup data as text, for comparing. MPEG-2 states a bit rate and a
    // buffer size there (bytes 8 to 11), which differ from title to title on
    // one disc and make no difference to a join, so they are left out.
    private static string SetupKey(JoinTrack? video)
    {
        if (video == null) return "";
        var setup = video.Setup.ToArray();
        if (video.Format == "mpeg2video" && setup.Length > 11)
        {
            setup[8] = setup[9] = setup[10] = 0;
            setup[11] &= 0x07;
        }
        return Convert.ToHexString(setup);
    }

    private static string Rate(JoinTrack video) => Decimal(video.FrameRate, "0.###");

    private static string Describe(JoinTrack? track, bool showRate) => track == null
        ? "none"
        : string.Join(" ", new[] { track.Format, track.Layout, showRate ? $"{track.SampleRate} Hz" : "", track.Language }
                           .Where(text => text.Length > 0));

    private static string Decimal(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

    // ── Setup data missing from the video ────────────────────────────

    // Whether the video carries its own setup data, from its first picture:
    // the packet is a run of units, each a length then the unit. Only H.264
    // and HEVC keep it out of the video.
    public static bool CarriesSetup(JoinTrack video, byte[] firstPacket)
    {
        // The size of each length is in the header's setup data.
        var (sizeAt, typeOf, setupType) = video.Format switch
        {
            "h264" => (4,  (Func<byte, int>)(b => b & 0x1F),        7),
            "hevc" => (21, (Func<byte, int>)(b => (b >> 1) & 0x3F), 33),
            _      => (0,  null!,                                   0),
        };
        if (typeOf == null || video.Setup.Length <= sizeAt) return true;

        var lengthSize = (video.Setup[sizeAt] & 0x03) + 1;
        long at = 0;
        while (at + lengthSize < firstPacket.Length)
        {
            long length = 0;
            for (var i = 0; i < lengthSize; i++) length = length << 8 | firstPacket[at + i];
            at += lengthSize;
            if (typeOf(firstPacket[at]) == setupType) return true;
            at += length;
        }
        return false;
    }

    // Copies a part with its setup data added at every start point. Nothing
    // is encoded again: 480 of 480 frames came out the same.
    public static string AddSetupCommand(JoinTrack video, string inputFile, string outputFile) =>
        $"\"{AppSettings.Instance.FFmpeg_Path}\" -y -hide_banner -loglevel error -stats -i \"{inputFile}\" " +
        $"-map 0 -c copy -bsf:v {video.Format}_mp4toannexb \"{outputFile}\"";
}
