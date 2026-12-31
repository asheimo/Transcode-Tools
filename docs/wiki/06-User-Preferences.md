# Part 6: User Preferences

The User Preferences window is where you configure how Transcode Tools behaves across all your work. Most settings are "set once and forget," but a few — like default encode quality flags or the list of words written exactly as shown — are worth revisiting as your library and tastes evolve.

To open Preferences: **File → Preferences**.

## The Six Tabs

The Preferences window is organized into six tabs:

- **[Tool Paths](06a-Preferences-Tool-Paths)** — Where the external tools (MakeMKV, mkvmerge, ffprobe, ffmpeg, Subtitle Edit) live on your system.
- **[Rip](06f-Preferences-Rip)** — Automatic backup and eject, extras types, TMDB and TheTVDB keys, shows whose discs span seasons, and how many discs rip at once.
- **[Remux](06b-Preferences-Remux)** — Extra options for mkvmerge.
- **[Encode](06c-Preferences-Encode)** — GPU vendor selection (NVIDIA vs Intel) and per-vendor quality settings. The one most worth tuning if you care about output quality.
- **[File Management](06d-Preferences-File-Management)** — File-name corrections, the list of words written exactly as shown, and whether finished files are moved.
- **[Logging](06e-Preferences-Logging)** — Master logging toggle, verbose options for each mode, and the size of the folder history.

## How Settings Are Saved

Settings are saved in `settings.json`, in the same folder as `TranscodeTools.exe`. Click **OK** to save your changes, or **Cancel** to leave everything as it was.

When you update the app, keep that file and your settings come with you. It also holds your TMDB and TheTVDB keys, so take it out before you give anyone a copy of the folder.

To go back to the defaults, close the app, delete `settings.json` and start the app again. That clears your keys, tool paths and word list too.

## What's Next

Pick a tab to dive into:

- **[Tool Paths](06a-Preferences-Tool-Paths)**
- **[Rip](06f-Preferences-Rip)**
- **[Remux](06b-Preferences-Remux)**
- **[Encode](06c-Preferences-Encode)**
- **[File Management](06d-Preferences-File-Management)**
- **[Logging](06e-Preferences-Logging)**
