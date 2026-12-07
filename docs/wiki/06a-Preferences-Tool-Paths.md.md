# Preferences: Tool Paths

The Tool Paths tab is where you tell Transcode Tools where the external command-line tools live on your system. The app doesn't bundle these tools — it shells out to them — so it needs to know where to find them.

[Image: prefs-tool-paths.png]

This is the first tab to set up on a fresh install. Without these paths configured, the app won't be able to do much.

## Required Tools

Three tools are required for the app to function. Without these, you can't remux, transcode, or even load a folder.

### mkvmerge

The MKV manipulation backbone. mkvmerge is part of the MKVToolNix suite and handles every Remux operation in the app.

- **Filename:** `mkvmerge.exe`
- **Typical install path:** `C:\Program Files\MKVToolNix\mkvmerge.exe`
- **Source:** [MKVToolNix Downloads](https://mkvtoolnix.download/downloads.html)

When to change this: only if you install MKVToolNix to a non-default location, or if you have multiple versions and want the app to use a specific one.

### ffmpeg

The transcode workhorse. ffmpeg handles all video re-encoding, audio re-encoding, subtitle burn-in, and the various filter chains that make Transcode mode work.

- **Filename:** `ffmpeg.exe`
- **Source:** [FFmpeg Builds](https://www.gyan.dev/ffmpeg/builds/) (gyan.dev recommended) or [BtbN's builds](https://github.com/BtbN/FFmpeg-Builds/releases)
- **Build requirements:** Must include NVENC support (for NVIDIA users) or QSV support (for Intel users). Both major Windows ffmpeg distributions include both.

When to change this: when you update to a new ffmpeg version (download the new build, point this path at the new `ffmpeg.exe`). Worth re-pointing if you're chasing a specific bug fix or codec improvement upstream.

### ffprobe

The media analysis tool. ffprobe ships alongside ffmpeg and reads track information, codecs, frame rates, HDR metadata, and the dozens of other things the app needs to know about a file before it can build a command.

- **Filename:** `ffprobe.exe`
- **Source:** Same builds as ffmpeg — they ship together.

When to change this: typically you point ffprobe at the same folder as ffmpeg, and you update both at the same time when you grab a new build.

## Optional Tools

These tools enable convenience features in the right-click context menus. The app works without them, but right-click options that depend on them will be disabled.

### mpv

A modern, highly capable media player. Used by the app for the **Open in mpv** right-click option, which launches mpv pre-loaded to the selected file with a specific track active.

- **Filename:** `mpv.exe`
- **Source:** [mpv.io](https://mpv.io/installation/)

When to change this: typically you set this once after installing mpv and don't think about it again. mpv updates in place if you use a self-updating distribution.

### Subtitle Edit

A subtitle inspection and editing tool. Used for the **Open in Subtitle Edit** right-click option, which is helpful for figuring out whether a subtitle track is full or just forced narrative captions.

- **Filename:** `SubtitleEdit.exe`
- **Source:** [Subtitle Edit on GitHub](https://github.com/SubtitleEdit/subtitleedit/releases)

When to change this: rarely. Set it once after installing.

## Browse vs Manual Entry

Each path field has a **Browse** button next to it that opens a standard Windows file picker. You can also type or paste paths directly into the text fields if you prefer.

When you use Browse, the app remembers the folder you navigated to last time — so once you've found one tool in `C:\Program Files\MKVToolNix\`, the next browse will start there.

## What Happens If a Path Is Wrong or Empty

A few different failure modes:

- **Path is empty.** When you try to perform an operation that needs the tool, the app will surface an error. The relevant operation (a remux, a transcode, an mpv preview) won't run.
- **Path points to something that doesn't exist.** Same as empty — error when the operation runs. The error message includes the bad path so you can see what to fix.
- **Path points to the wrong tool** (e.g., you accidentally browsed to `mkvtoolnix-gui.exe` instead of `mkvmerge.exe`). The app will try to run it; the underlying tool will reject the arguments and you'll see an error in the log.

The app does **not** validate paths when you click Save in Preferences — it doesn't try to launch each tool to verify. Validation happens at use time. This is intentional: it lets you reconfigure paths even when one of the tools is currently in use, or move things around without the app fighting you.

## When You Move or Update Tools

Two scenarios you'll hit eventually:

**Updating ffmpeg/ffprobe to a new build.** The simplest pattern: extract the new build over the old folder (so the path stays the same). If you want to keep old builds around, extract to a versioned folder (`ffmpeg-2026-04-01\`) and update the paths in this tab to point at the new `bin\` directory. The app picks up the new tools immediately.

**Moving the whole tools install to a new drive.** Update each path. The app doesn't follow shortcuts or symlinks for these — they need to be real `.exe` paths.

## What's Next

- **[Remux Preferences](06b-Preferences-Remux.md)** — Defaults for the Remux side.
- **[Encode Preferences](06c-Preferences-Encode.md)** — GPU vendor selection and quality flags.
