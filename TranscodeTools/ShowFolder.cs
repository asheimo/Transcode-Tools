// ============================================================
// ShowFolder.cs
// ------------------------------------------------------------
// A folder holding subfolders is listed as a show, each subfolder a
// season. It can hold files of its own as well: Rip puts the extras of
// a disc that spans seasons there. Those are listed as one more line
// under the show, in the main window and the Run window alike (Andy,
// 2026-12-15); before, they were never listed or run.
// ============================================================

using System.IO;

namespace TranscodeTools;

internal static class ShowFolder
{
    // The line's name. Not "Extras", which a subfolder may be called.
    public const string OwnFilesLabel = "Not in a season";

    public static bool HasOwnFiles(string showPath) =>
        Directory.EnumerateFiles(showPath, "*.mkv").Any();
}
