# Part 6: User Preferences

The User Preferences window is where you configure how Transcode Tools behaves across all your work. Most settings are "set once and forget," but a few — like default encode quality flags or the acronym list — are worth revisiting as your library and tastes evolve.

To open Preferences: (confirm and adjust this line if needed — typically a menu or toolbar button).

[Image: preferences-window-tabbed.png]

## The Five Tabs

The Preferences window is organized into five tabs:

- **[Tool Paths](06a-Preferences-Tool-Paths.md)** — Where the external command-line tools (mkvmerge, ffmpeg, ffprobe, mpv, Subtitle Edit) live on your system. This is the first tab you'll need to set on a fresh install.
- **[Remux](06b-Preferences-Remux.md)** — Defaults for the Remux side, including history dropdown size, the auto-move toggle, and how the app handles existing settings files.
- **[Encode](06c-Preferences-Encode.md)** — GPU vendor selection (NVIDIA vs Intel) and per-vendor quality flags. The biggest tab, and the one most worth tuning if you care about output quality.
- **[File Names](06d-Preferences-File-Names.md)** — The toggles for the file-name correction features and the editable acronym list.
- **[Logging](06e-Preferences-Logging.md)** — Master logging toggle and per-pipeline verbose options.

## How Settings Are Saved

Preferences are saved to your user profile (specific path depends on the .NET app's config storage — typically `%APPDATA%\TranscodeTools\` or similar). Changes apply when you click **Save** in the Preferences window. Some options (like switching GPU vendor) take effect on the next folder load or run; others (like the history dropdown size) take effect immediately.

There's no "reset to defaults" button per tab. If you want to reset, the cleanest path is to close the app, delete the config file, and relaunch — though this also wipes your Tool Paths and acronym list, so it's a last resort.

## What's Next

Pick a tab to dive into:

- **[Tool Paths](06a-Preferences-Tool-Paths.md)**
- **[Remux](06b-Preferences-Remux.md)**
- **[Encode](06c-Preferences-Encode.md)**
- **[File Names](06d-Preferences-File-Names.md)**
- **[Logging](06e-Preferences-Logging.md)**
