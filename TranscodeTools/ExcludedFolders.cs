// ============================================================
// ExcludedFolders.cs
// ------------------------------------------------------------
// The folders every Input folder scan skips: the app's own folders
// rather than source titles. Remux and Transcode keep their settings
// files in Remux\ and Transcode\; Rip keeps its backups in ISO\ and
// its disc records in Rip\, and rips each title through Ripping\ in
// its Output folder; Remux and Transcode write each file through
// Processing\ in their Output folder; finished sources move to
// Completed\; run logs go to Logs\. One list, so a folder added for one mode is skipped by
// every scan.
// ============================================================

namespace TranscodeTools;

public static class ExcludedFolders
{
    private static readonly HashSet<string> Names = new(StringComparer.OrdinalIgnoreCase)
    {
        "Remux", "Transcode", "Logs", "Completed", DiscStore.IsoFolderName, DiscStore.RipFolderName,
        MakeMkvRip.StagingFolderName, RunRemux.StagingFolderName,
    };

    public static bool Contains(string? folderName) =>
        folderName != null && Names.Contains(folderName);
}
