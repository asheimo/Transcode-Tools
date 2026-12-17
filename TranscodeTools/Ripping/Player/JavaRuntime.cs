// ============================================================
// JavaRuntime.cs
// ------------------------------------------------------------
// Java for the Blu-rays whose menus are written in it (Andy, 2026-12-15).
//
// VLC (libbluray) finds Java through JAVA_HOME, which Adoptium's installer
// sets only when asked; by default it adds Java to PATH. So with no
// JAVA_HOME, PassToVlc looks for java on PATH and gives VLC the install it
// leads to, for this run of the app only.
//
// When VLC still finds none, libbluray says so in its log, and only for a
// disc that needs Java (BdLogReader.JavaMissing): the disc then plays
// without its menus, and ShowMissing tells the user.
// ============================================================

using System.IO;
using System.Windows;

namespace TranscodeTools;

internal static class JavaRuntime
{
    private const string HomeVariable = "JAVA_HOME";
    private const string DownloadSite = "https://adoptium.net/temurin/releases";

    // Where an install keeps the library VLC loads: a JRE or a newer JDK,
    // and a JDK 8, which has its JRE inside.
    private static readonly string[] Libraries = [@"bin\server\jvm.dll", @"jre\bin\server\jvm.dll"];

    // Call before LibVLC is created.
    public static void PassToVlc()
    {
        if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(HomeVariable))) return;

        // java.exe is in the install's bin folder. A java.exe that only
        // starts another one has no install around it and is passed over.
        var home = ToolPaths.OnPath("java")
            .Select(java => Path.GetDirectoryName(Path.GetDirectoryName(java)))
            .FirstOrDefault(folder => folder != null && Libraries.Any(l => File.Exists(Path.Combine(folder, l))));
        if (home != null) CrtEnvironment.Set(HomeVariable, home);
    }

    public static void ShowMissing(Window? owner)
    {
        var get = ThemedDialog.MakeButton("Get Java", accent: false);
        var ok  = ThemedDialog.MakeButton("OK", accent: true);
        ok.IsDefault = true;
        ok.IsCancel  = true;

        var win = ThemedDialog.Build(owner, "Java Not Found",
            "This disc's menus need Java, which wasn't found on this PC. The disc will play without its menus, " +
            "so you can't pick titles from them. You can still name and rip from the title list.\n\n" +
            "Install the 64-bit Java runtime (JRE), then restart Transcode Tools.",
            DialogIcon.Information, get, ok);
        get.Click += (_, _) =>
        {
            win.DialogResult = true;
            WebLink.Open(DownloadSite);
        };
        win.ShowDialog();
    }
}
