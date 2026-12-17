// ============================================================
// ToolPaths.cs
// ------------------------------------------------------------
// Which outside programs each mode needs, finding them, and the check
// made when a folder is set or work starts in a mode (Andy, 2026-12-15).
// Nothing is checked at start-up, so someone who only transcodes is never
// asked for MakeMKV. The paths are set in Preferences -> Tool Paths.
//
//   Rip        MakeMKV, mkvmerge (a Blu-ray's chapter check)
//   Remux      mkvmerge, ffprobe
//   Transcode  ffmpeg, ffprobe
//
// A needed tool that isn't there is looked for first (Search):
//   no path set         a copy found is saved and used without asking
//   path to no file     a copy found elsewhere is offered: OK uses it
//   no copy found       a box lists it and offers Preferences
//
// Subtitle Edit is optional: without it, its button is greyed
// (MainWindow.UpdateSubtitleEditButton). Only Preferences' Where looks for it.
// ============================================================

using System.ComponentModel;
using System.Diagnostics;
using System.IO;

namespace TranscodeTools;

internal enum Tool
{
    MakeMkv,
    MkvMerge,
    FFprobe,
    FFmpeg,
    SubtitleEdit
}

internal static class ToolPaths
{
    private static readonly Tool[] RipTools       = [Tool.MakeMkv, Tool.MkvMerge];
    private static readonly Tool[] RemuxTools     = [Tool.MkvMerge, Tool.FFprobe];
    private static readonly Tool[] TranscodeTools = [Tool.FFmpeg, Tool.FFprobe];

    private const string BoxTitle = "Tools Not Set Up";

    private enum FoundChoice { Cancel, OpenPreferences, Use }

    // A path to a file that isn't there counts as not set.
    public static bool Found(string path) => File.Exists(path);

    // Everything the mode needs.
    public static bool Ready(MainWindow owner, UserMode mode) =>
        Ready(owner, $"{mode}", mode switch
        {
            UserMode.Rip       => RipTools,
            UserMode.Transcode => TranscodeTools,
            _                  => RemuxTools,
        });

    // True when every tool is there. Otherwise asks, again after each
    // answer, until everything is there or the user cancels.
    public static bool Ready(MainWindow owner, string work, params Tool[] tools)
    {
        while (true)
        {
            var missing = tools.Where(t => !Found(PathOf(t))).ToList();
            if (missing.Count == 0) return true;

            var copies = missing
                .Select(t => (Tool: t, Path: Search(t)))
                .Where(c => c.Path != null)
                .ToDictionary(c => c.Tool, c => c.Path!);

            var unset = copies.Where(c => string.IsNullOrWhiteSpace(PathOf(c.Key))).ToList();
            if (unset.Count > 0)
            {
                Use(unset);
                continue;
            }

            if (copies.Count > 0)
            {
                switch (AskToUse(owner, copies))
                {
                    case FoundChoice.Cancel:          return false;
                    case FoundChoice.OpenPreferences: owner.OpenPreferences(); break;
                    case FoundChoice.Use:             Use(copies); break;
                }
                continue;
            }

            if (!ConfirmDialog.Show(owner,
                    $"{work} can't start without:\n\n{string.Join("\n", missing.Select(Describe))}\n\n" +
                    "Set it up in Preferences → Tool Paths.",
                    BoxTitle, "Open Preferences"))
                return false;

            owner.OpenPreferences();
        }
    }

    // The tool's program on this PC, or null: on PATH first, then in the
    // folder its installer uses. ffmpeg and ffprobe have no installer of
    // their own, so PATH is the only place to look.
    public static string? Search(Tool tool)
    {
        var (program, folder) = tool switch
        {
            Tool.MakeMkv      => ("makemkvcon64", "MakeMKV"),
            Tool.MkvMerge     => ("mkvmerge", "MKVToolNix"),
            Tool.FFprobe      => ("ffprobe", null),
            Tool.FFmpeg       => ("ffmpeg", (string?)null),
            Tool.SubtitleEdit => ("SubtitleEdit", "Subtitle Edit"),
            _                 => throw new ArgumentOutOfRangeException(nameof(tool)),
        };

        if (OnPath(program).FirstOrDefault() is { } onPath) return onPath;
        if (folder == null) return null;

        return new[] { Environment.SpecialFolder.ProgramFiles, Environment.SpecialFolder.ProgramFilesX86 }
            .Select(root => Path.Combine(Environment.GetFolderPath(root), folder, program + ".exe"))
            .FirstOrDefault(File.Exists);
    }

    // Every copy of the program on PATH, in PATH's order, as Windows' own
    // `where` finds them; none when it isn't there.
    public static IReadOnlyList<string> OnPath(string program)
    {
        var info = new ProcessStartInfo("where.exe", program)
        {
            CreateNoWindow         = true,
            UseShellExecute        = false,
            RedirectStandardOutput = true,
            RedirectStandardError  = true,
        };
        try
        {
            using var process = Process.Start(info)!;
            var answer = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            return answer.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                         .Where(Found)
                         .ToList();
        }
        catch (Win32Exception)
        {
            return [];   // no where.exe: the install folder is still tried
        }
    }

    // One box for every tool whose path is wrong and which was found
    // somewhere else.
    private static FoundChoice AskToUse(MainWindow owner, IReadOnlyDictionary<Tool, string> copies)
    {
        var choice = FoundChoice.Cancel;

        var cancel = ThemedDialog.MakeButton("Cancel", accent: false);
        cancel.IsCancel = true;
        var preferences = ThemedDialog.MakeButton("Open Preferences", accent: false);
        var ok = ThemedDialog.MakeButton("OK", accent: true);
        ok.IsDefault = true;

        var lines = copies.Select(c => $"{Label(c.Key)} isn't at {PathOf(c.Key)}\nIt was found at {c.Value}");
        var win = ThemedDialog.Build(owner, BoxTitle,
            $"{string.Join("\n\n", lines)}\n\n{(copies.Count == 1 ? "Use that one?" : "Use those?")}",
            DialogIcon.Question, cancel, preferences, ok);
        void Choose(FoundChoice chosen)
        {
            choice           = chosen;
            win.DialogResult = true;
        }
        preferences.Click += (_, _) => Choose(FoundChoice.OpenPreferences);
        ok.Click          += (_, _) => Choose(FoundChoice.Use);

        win.ShowDialog();
        return choice;
    }

    private static void Use(IEnumerable<KeyValuePair<Tool, string>> copies)
    {
        foreach (var (tool, path) in copies) SetPath(tool, path);
        AppSettings.Instance.Save();
    }

    private static string Describe(Tool tool)
    {
        var path = PathOf(tool);
        return string.IsNullOrWhiteSpace(path)
            ? $"{Label(tool)}: no path set"
            : $"{Label(tool)}: not found at {path}";
    }

    private static string PathOf(Tool tool) => tool switch
    {
        Tool.MakeMkv      => AppSettings.Instance.MakeMKV_Path,
        Tool.MkvMerge     => AppSettings.Instance.MKVMerge_Path,
        Tool.FFprobe      => AppSettings.Instance.FFprobe_Path,
        Tool.FFmpeg       => AppSettings.Instance.FFmpeg_Path,
        Tool.SubtitleEdit => AppSettings.Instance.SubtitleEdit_Path,
        _                 => throw new ArgumentOutOfRangeException(nameof(tool)),
    };

    private static void SetPath(Tool tool, string path)
    {
        switch (tool)
        {
            case Tool.MakeMkv:      AppSettings.Instance.MakeMKV_Path      = path; break;
            case Tool.MkvMerge:     AppSettings.Instance.MKVMerge_Path     = path; break;
            case Tool.FFprobe:      AppSettings.Instance.FFprobe_Path      = path; break;
            case Tool.FFmpeg:       AppSettings.Instance.FFmpeg_Path       = path; break;
            case Tool.SubtitleEdit: AppSettings.Instance.SubtitleEdit_Path = path; break;
            default: throw new ArgumentOutOfRangeException(nameof(tool));
        }
    }

    public static string Label(Tool tool) => tool switch
    {
        Tool.MakeMkv      => "MakeMKV",
        Tool.MkvMerge     => "mkvmerge",
        Tool.FFprobe      => "ffprobe",
        Tool.FFmpeg       => "ffmpeg",
        Tool.SubtitleEdit => "Subtitle Edit",
        _                 => throw new ArgumentOutOfRangeException(nameof(tool)),
    };
}
