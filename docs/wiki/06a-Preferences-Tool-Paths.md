# Preferences: Tool Paths

The Tool Paths tab is where you tell Transcode Tools where the external command-line tools live on your system. The app doesn't bundle these tools — it shells out to them — so it needs to know where to find them.

You often don't need to set anything here. When a mode needs a tool that has no path, the app looks for it on your `PATH` and in its usual install folder, and fills in what it finds.

## Required Tools

Each mode needs only its own tools:

| Tool | Rip | Remux | Transcode |
|---|---|---|---|
| MakeMKV | ✅ | | |
| mkvmerge | ✅ | ✅ | |
| ffprobe | | ✅ | ✅ |
| ffmpeg | | | ✅ |

### MakeMKV

Reads and decrypts your discs, and saves their titles. Used by Rip.

- **Filename:** `makemkvcon64.exe`
- **Typical install path:** `C:\Program Files (x86)\MakeMKV\makemkvcon64.exe`
- **Source:** [MakeMKV](https://www.makemkv.com/download/)

### mkvmerge

The MKV manipulation backbone. mkvmerge is part of the MKVToolNix suite and handles every Remux operation in the app. Rip uses it to check Blu-ray titles.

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

## Optional Tool

### Subtitle Edit

A subtitle inspection and editing tool. Used for Remux's **Open in SubtitleEdit** button, which is greyed out without it. Helpful for figuring out whether a subtitle track is full or just forced narrative captions.

- **Filename:** `SubtitleEdit.exe`
- **Source:** [Subtitle Edit on GitHub](https://github.com/SubtitleEdit/subtitleedit/releases)

When to change this: rarely. Set it once after installing.

## Where, Browse and Typing

**Where** searches for the tool and fills in its path. If it can't be found, the app says so and leaves the path as it was.

**Browse** opens a standard Windows file picker. You can also type or paste paths directly into the text fields.

## What Happens If a Path Is Wrong or Empty

The app checks a mode's tools when you choose a folder in that mode, and again when you start work, so it doesn't stop you half way.

- **No path.** The app searches for the tool and uses what it finds, without asking.
- **The path points to a file that isn't there.** The app searches. If it finds the tool somewhere else, it shows you both paths and asks before it uses the new one.
- **The tool can't be found.** A box lists what is missing, with **Open Preferences**. If you cancel, the folder isn't loaded.
- **The path points to the wrong program** (e.g., `mkvtoolnix-gui.exe` instead of `mkvmerge.exe`). The app can't tell. The work fails, with the error in the output.

Clicking OK in Preferences always saves, whatever the paths are.

## When You Move or Update Tools

Two scenarios you'll hit eventually:

**Updating ffmpeg/ffprobe to a new build.** The simplest pattern: extract the new build over the old folder (so the path stays the same). If you want to keep old builds around, extract to a versioned folder (`ffmpeg-2026-04-01\`) and update the paths in this tab to point at the new `bin\` directory. The app picks up the new tools immediately.

**Moving the whole tools install to a new drive.** Update each path. The app doesn't follow shortcuts or symlinks for these — they need to be real `.exe` paths.

## What's Next

- **[Remux Preferences](06b-Preferences-Remux)** — Defaults for the Remux side.
- **[Encode Preferences](06c-Preferences-Encode)** — GPU vendor selection and quality flags.
