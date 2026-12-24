// ============================================================
// ResolutionLabel.cs
// ------------------------------------------------------------
// The resolution label Plex reads at the end of a file name ("-1080p"),
// from a video size ("1920x1080"). Remux's resolution append and Rip's
// naming both use it, so the two always agree (Andy, 2026-12-22).
//
// Rip labels main titles and editions, as Remux does, so two releases of
// one movie (BLUESBROTHERS_UPK1 and BLUES_BROTHERS_DOM) are two versions
// in Plex, not one file written over the other. Extras are not labelled;
// when two discs carry the same extra, the copy kept goes by ExtraRank.
// ============================================================

namespace TranscodeTools;

public static class ResolutionLabel
{
    // Andy's order for keeping one copy of an extra (2026-12-22): 1080p
    // first, then 2160p, 720p, 576p, 480p. 576p (PAL) sits between 720p
    // and 480p.
    private static readonly string[] ExtraOrder = ["1080p", "2160p", "720p", "576p", "480p"];

    // The label for a video size ("1920x1080"), or "" for none. Width
    // counts as well as height, since a film stored without its black bars
    // has fewer lines than its disc: 1920x800 is 1080p (Andy, 2026-12-15).
    // The widths are a little under 3840, 1920 and 1280, for one trimmed at
    // the sides. DVD sizes share a width, so go by height.
    public static string For(string size)
    {
        var parts = size.Split('x');
        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out var width) ||
            !int.TryParse(parts[1], out var height)) return "";

        return (width, height) switch
        {
            ( >= 3000, _) or (_, >= 2160) => "2160p",
            ( >= 1800, _) or (_, >= 1080) => "1080p",
            ( >= 1200, _) or (_, >= 720)  => "720p",
            (_, >= 576)                   => "576p",
            (_, >= 480)                   => "480p",
            _                             => "",
        };
    }

    // Where a label stands in the order for extras: lower is kept. A label
    // not in the order, or none, comes last.
    public static int ExtraRank(string label)
    {
        var place = Array.IndexOf(ExtraOrder, label);
        return place < 0 ? ExtraOrder.Length : place;
    }
}
