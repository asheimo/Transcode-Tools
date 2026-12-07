# Part 1: Quick Start

Goal: get you from "I just downloaded this" to your first finished file in about 15 minutes. No deep dives — just enough to see the workflow end-to-end. The [Concepts](02-Concepts.md) page picks up where this leaves off.

## 1.1 Welcome & Overview

Transcode Tools is a Windows GUI that drives a handful of media command-line tools (`mkvmerge`, `ffmpeg`, `ffprobe`, `robocopy`) so you don't have to. It's built for people who rip their own movies and TV shows and want to clean them up for a media server like Plex without memorizing a dozen ffmpeg flags.

There are two modes you'll switch between:

- **Remux** — repackages an existing MKV file. Picks the audio and subtitle tracks you want to keep, drops the rest, and writes a new file. No re-encoding, so it's fast (a few minutes per movie) and lossless.
- **Transcode** — actually re-encodes the video, usually with hardware acceleration (NVIDIA NVENC or Intel QSV). Slower than remux, but produces dramatically smaller files. This is where the disk space savings come from.

The recommended workflow is **remux first**, then transcode the remuxed output. Remux gives you a clean archive master with only the tracks you care about; transcode gives you the smaller delivery copy. The guide assumes you'll do both — but plenty of people only ever remux, and that's fine too.

**Before you start, you'll need:**

- Transcode Tools installed (see the [README](https://github.com/asheimo/Transcode-Tools#installation))
- `mkvmerge.exe`, `ffmpeg.exe`, and `ffprobe.exe` on your system (also covered in the README)
- An NVIDIA GPU with NVENC, or an Intel GPU with QSV
- At least one MKV file you've already ripped, named per Plex conventions, sitting in a folder. Something like:
  ```
  D:\MyRips\
    Beetlejuice (1988)\
      Beetlejuice (1988).mkv
  ```

If you don't have a ripped file ready, MakeMKV is the standard tool for pulling MKVs off discs. That's outside the scope of this guide.

## 1.2 First Run

Launch `TranscodeTools.exe`. The window opens centered on your screen at 1000 pixels wide, with the file browser on the left, the file tree on the right, and the track tables at the bottom.

[Image: first-launch-window.png]

The very first thing to do is point the app at your tools.

### Set the tool paths

Open **User Preferences** (File menu → Preferences, or however you've got it wired up — confirm and adjust this line if needed). Go to the **Tool Paths** tab.

[Image: prefs-tool-paths.png]

You'll see fields for `mkvmerge`, `ffmpeg`, and `ffprobe`. Click Browse next to each and point them at the `.exe` files. If you added the tools to your system `PATH` already, the app may have found them automatically — check that the paths shown are correct.

### Pick your GPU vendor

Go to the **Encode** tab in Preferences.

[Image: prefs-encode-vendor.png]

Set **GPU Vendor** to either **NVIDIA** or **Intel**. The panel below the dropdown swaps to show vendor-specific settings (preset, quality flags, etc.). The defaults are tuned for typical use — leave them alone for now.

Click **Save** to close Preferences.

### Choose input and output folders

Back on the main window, you'll see two folder fields at the top. These are dropdowns with history — once you've used a folder before, it'll be in the list.

[Image: input-output-fields.png]

- **Input directory** — the folder containing your *folders of movies/shows*. Not the movie folder itself — the folder *above* it. So if your movie is at `D:\MyRips\Beetlejuice (1988)\Beetlejuice (1988).mkv`, your input directory is `D:\MyRips`.
- **Output directory** — where finished files will go. An empty folder is ideal but not required.

Once both are set, the left pane fills with the folders inside your input directory.

### Heads-up: file name tidying

The first time you load a folder, you might see a few things happen automatically — folder names get title-cased (e.g., `the lord of the rings (2001)` becomes `The Lord of the Rings (2001)`), resolution labels get appended to filenames that lack them (`-1080p`, `-2160p`), and any folders missing a year tag get flagged with an amber ⚠ icon.

You may also see a dialog pop up listing proposed folder renames with checkboxes — that's the **Title Case Correction** review. It's letting you approve each rename before anything happens on disk.

[Image: title-case-dialog.png]

This is all on purpose. Plex (and other media servers) match files to metadata based on naming conventions, so consistent capitalization, resolution tags, and year labels make your library scrape cleanly. The app is just doing the boring cleanup work for you on the way in.

If you'd rather it didn't, every one of these features can be turned off in **User Preferences → File Names**. For now, just review the dialog, uncheck anything you don't want renamed, and click through. Part 5 covers all of this in detail.

## 1.3 Your First Remux

Make sure you're in **Remux mode** (it's the default when the app opens).

### Pick a file

Click a movie folder in the left pane. The right pane fills with a tree view of the files inside that folder, organized by type — main title, featurettes, deleted scenes, etc.

[Image: file-tree-populated.png]

Click the main title (e.g., `Beetlejuice (1988).mkv`). The three tables at the bottom — Video, Audio, Subtitles — populate with the tracks ffprobe found in the file.

### Pick the tracks you want to keep

For your first run, just keep this simple:

- **Video** — leave it alone. There's only one video track in 99% of files, and remux just copies it through.
- **Audio** — by default, all tracks are *unchecked*. Check the boxes next to the tracks you want in the output. Usually that means the main English (or your language) track and maybe a commentary if you care about it.
- **Subtitles** — same thing. Check the boxes for the subtitle tracks you want to keep.

[Image: remux-track-selection.png]

If you're not sure what a track is, right-click it and you'll see options to preview it in mpv or open it in Subtitle Edit (if you have those installed and configured in Preferences).

### Save the settings

Click **Save Remux Settings**. Two things happen:

1. A `Remux\` folder gets created inside your input directory, with a subfolder for the movie and a `.txt` file containing the command that will be run.
2. The file in the right pane turns **green**, marking it as having saved settings.

[Image: green-title-saved.png]

You can repeat this for as many files as you want before running anything. Files without saved settings will get copied through unchanged when you run the job, so it's fine to leave the boring ones alone.

### Run the remux

From the **File menu**, choose **Run Remux**. A new window opens listing the files in your input folder.

[Image: run-remux-window.png]

Right-click in the list and choose **Select All**, or check individual files. Then click **Start Remux**.

The right side of the window streams the live output as each file processes. When it's done, you'll see "Job Completed" in the log.

Your new MKV file is in the output directory. Open it in mpv or VLC to confirm it plays and has the tracks you expected.

**That's a remux.** You just turned a sprawling MKV with eight audio tracks and twelve subtitles into a clean file with exactly what you want.

## 1.4 Your First Transcode

Now the fun part — making the file smaller.

### Switch modes

Switch the app to **Transcode mode**. (There's a mode toggle in the UI — confirm and adjust this line if needed.)

[Image: mode-toggle.png]

### Set the input directory

For transcode, point your input directory at the **output of your remux step** — that's your clean archive master. So if your remuxed file ended up at `D:\Remuxed\Beetlejuice (1988)\Beetlejuice (1988).mkv`, set the input directory to `D:\Remuxed`.

Pick a different output directory than before. You don't want transcode writing back over your remuxed master.

### Pick a file and accept the defaults

Click your movie in the left pane, then click the main title in the right pane. The tables fill in just like before, but now they show *transcode* options instead of remux options.

For your first transcode, change as little as possible:

- **Video** — leave the format dropdown on its default (HEVC). The optimal NVENC settings are already set in Preferences.
- **Audio** — every audio track in your remuxed file will be included automatically (you already trimmed the list at the remux step). Format/Width/Bit Rate can stay on **Keep** — that copies the existing tracks through without re-encoding.
- **Subtitles** — every subtitle track is also included automatically. Don't tick the **Burn** checkbox unless you specifically want subtitles permanently rendered into the video.

[Image: transcode-defaults.png]

Click **Save Transcode Settings**. Same pattern as before — a `Transcode\` folder appears in your input directory, and the file turns green.

### Run the transcode

File menu → **Run Transcode**. Same window pattern as before — select your file, click Start.

This will take a while. A 1080p movie at typical NVENC speeds is usually 5–15 minutes depending on length and your GPU. The output window shows ffmpeg progress.

When it's done, check the output folder. The transcoded file should be substantially smaller than the remuxed input — often 30–50% the size for HEVC vs source H.264, sometimes more.

Play it. Make sure it looks right and the audio works.

**Congrats — you've now done a full Remux → Transcode pipeline.**

## 1.5 What to Try Next

Now that you've got the basic flow down, here's where to go for more:

- **[Concepts](02-Concepts.md)** — The mental model. Worth reading once before going deeper, especially the bits on settings files and Plex naming.
- **[Remux Workflow](03-Remux-Workflow.md)** and **[Transcode Workflow](04-Transcode-Workflow.md)** — The full version of what you just did, with all the options explained.
- **[File Name Corrections](05-File-Name-Corrections.md)** — If you have files with messy names (lowercase titles, missing resolution tags, missing years), the app can fix those automatically.
- **[User Preferences](06-User-Preferences.md)** — Every tab, every checkbox, every dropdown explained.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting.md)** — When something doesn't work, this is where to look.

If you ran into something the Quick Start didn't cover or got confused at a step, that's worth flagging — it usually means the docs need a fix.
