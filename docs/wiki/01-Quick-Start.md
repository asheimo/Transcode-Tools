# Part 1: Quick Start

Goal: get you from "I just downloaded this" to your first finished file in about 15 minutes. No deep dives — just enough to see the workflow end-to-end. The [Concepts](02-Concepts) page picks up where this leaves off.

## 1.1 Welcome & Overview

Transcode Tools is a Windows GUI that drives a handful of media command-line tools (MakeMKV, `mkvmerge`, `ffmpeg`, `ffprobe`, `robocopy`) so you don't have to. It's built for people who rip their own movies and TV shows and want to clean them up for a media server like Plex without memorizing a dozen ffmpeg flags.

There are three modes you'll switch between:

- **Rip** — backs up a DVD or Blu-ray and turns it into properly named MKV files.
- **Remux** — repackages an existing MKV file. Picks the audio and subtitle tracks you want to keep, drops the rest, and writes a new file. No re-encoding, so it's fast (a few minutes per movie) and lossless.
- **Transcode** — actually re-encodes the video, usually with hardware acceleration (NVIDIA NVENC or Intel QSV). Slower than remux, but produces dramatically smaller files. This is where the disk space savings come from.

The recommended workflow is **remux first**, then transcode the remuxed output. Remux gives you a clean archive master with only the tracks you care about; transcode gives you the smaller delivery copy. This page assumes you'll do both — but plenty of people only ever remux, and that's fine too.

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

If you don't have a ripped file ready, start with [Rip: Back Up and Play a Disc](02a-Rip-Backup-and-Play), then come back here.

## 1.2 First Run

Launch `TranscodeTools.exe`. The app opens in **Rip** mode. The mode buttons — **Rip**, **Remux**, **Transcode** — are at the top of the window. Click **Remux**: your folders are listed on the left, the files in the selected folder on the right, and the track tables at the bottom.

### Set the tool paths

You may not need to do anything. The first time a mode needs a tool, the app looks for it on your `PATH` and in its usual install folder, and remembers where it found it.

If it can't find one, a box says which, and **Open Preferences** takes you to the right place. You can also go there yourself: **File → Preferences**, **Tool Paths** tab.

**Where** searches for the tool again. **Browse** lets you point at the `.exe` yourself.

### Pick your GPU vendor

Go to the **Encode** tab in Preferences.

Set **GPU Vendor** to either **NVIDIA** or **Intel**. The panel below the dropdown swaps to show vendor-specific settings (preset, quality flags, etc.). The defaults are tuned for typical use — leave them alone for now.

Click **OK** to save and close Preferences.

### Choose input and output folders

Back on the main window, you'll see two folder fields at the top. Click the **Input Directory** or **Output Directory** button to choose a folder. Each has a dropdown with history — once you've used a folder before, it'll be in the list.

- **Input directory** — the folder containing your *folders of movies/shows*. Not the movie folder itself — the folder *above* it. So if your movie is at `D:\MyRips\Beetlejuice (1988)\Beetlejuice (1988).mkv`, your input directory is `D:\MyRips`.
- **Output directory** — where finished files will go. An empty folder is ideal but not required.

Once both are set, the left pane fills with the folders inside your input directory.

### Before a long job

Windows can go to sleep in the middle of a backup, rip, remux or transcode, even while the PC is busy. The app doesn't prevent that. Before you leave a job running, do one of these:

- In Windows' power settings, set sleep to **Never**.
- Turn on **Awake** in [Microsoft PowerToys](https://learn.microsoft.com/windows/powertoys/awake), a free download. It keeps the PC awake without changing your power settings.

The screen can turn off. It doesn't affect the job.

### Heads-up: file name tidying

The first time you load a folder, you might see a few things happen automatically — folder names get title-cased (e.g., `the lord of the rings (2001)` becomes `The Lord of the Rings (2001)`), resolution labels get appended to filenames that lack them (`-1080p`, `-2160p`), and any folders missing a year tag get flagged with an amber ⚠ icon.

You may also see a dialog pop up listing proposed folder renames with checkboxes — that's the **Title Case Corrections** review. It's letting you approve each rename before anything happens on disk.

This is all on purpose. Plex (and other media servers) match files to metadata based on naming conventions, so consistent capitalization, resolution tags, and year labels make your library scrape cleanly. The app is just doing the boring cleanup work for you on the way in.

If you'd rather it didn't, title case and resolution labels can be turned off in **Preferences → File Management**. For now, just review the dialog, uncheck anything you don't want renamed, and click through. Part 5 covers all of this in detail.

## 1.3 Your First Remux

Make sure you're in **Remux mode**.

### Pick a file

Click a movie folder in the left pane. The right pane fills with a tree view of the files inside that folder, with the main title at the top and any extras (featurettes, deleted scenes and so on) in groups below it.

Click the main title (e.g., `Beetlejuice (1988).mkv`). The three tables at the bottom — Video, Audio, Subtitles — populate with the tracks ffprobe found in the file.

### Pick the tracks you want to keep

For your first run, just keep this simple:

- **Video** — leave it alone. There's only one video track in 99% of files, and remux just copies it through.
- **Audio** — tracks start *unchecked*, unless there is only one. Check the boxes next to the tracks you want in the output. Usually that means the main English (or your language) track and maybe a commentary if you care about it.
- **Subtitles** — also unchecked to start with. Check the boxes for the subtitle tracks you want to keep.

If you're not sure what a track is, click **Play** at the bottom of the window. It plays the file, and lets you switch between its audio and subtitle tracks.

### Save the settings

Click **Save Remux Settings**. Two things happen:

1. A `Remux\` folder gets created inside your input directory, with a subfolder for the movie and a small settings file holding your choices.
2. The file in the right pane gets a **green** background, marking it as having saved settings.

You can repeat this for as many files as you want before running anything. Files without saved settings will get copied through unchanged when you run the job, so it's fine to leave the boring ones alone.

### Run the remux

From the **File menu**, choose **Run Remux**. A new window opens listing the files in your input folder.

Check the folders you want, or **Select All**. To choose single files, check **Show individual files**. Then click **Start**.

The right side of the window streams the live output as each file processes. When it's done, you'll see "--- Complete ---" at the end.

The files you just remuxed are moved from your input folder to a `Completed\` folder inside it, so you can see what's left. [Part 9](09-Auto-Move) covers that.

Your new MKV file is in the output directory. Open it in your media player to confirm it plays and has the tracks you expected.

**That's a remux.** You just turned a sprawling MKV with eight audio tracks and twelve subtitles into a clean file with exactly what you want.

## 1.4 Your First Transcode

Now the fun part — making the file smaller.

### Switch modes

Click **Transcode** at the top of the window.

### Set the input directory

For transcode, point your input directory at the **output of your remux step** — that's your clean archive master. So if your remuxed file ended up at `D:\Remuxed\Beetlejuice (1988)\Beetlejuice (1988).mkv`, set the input directory to `D:\Remuxed`.

Pick a different output directory than before. You don't want transcode writing back over your remuxed master.

### Pick a file and accept the defaults

Click your movie in the left pane, then click the main title in the right pane. The tables fill in just like before, but now they show *transcode* options instead of remux options.

For your first transcode, change as little as possible:

- **Video** — leave **Output Format** on `hevc (default)`. Good quality settings are already set in Preferences.
- **Audio** — every audio track in your remuxed file will be included automatically (you already trimmed the list at the remux step). Format/Width/Bit Rate can stay on **Keep** — that copies the existing tracks through without re-encoding.
- **Subtitles** — every subtitle track is included. Don't tick the **Burn** checkbox unless you specifically want subtitles permanently rendered into the video.

Click **Save Transcode Settings**. Same pattern as before — a `Transcode\` folder appears in your input directory, and the file goes green.

### Run the transcode

File menu → **Run Transcode**. Same window pattern as before — select your folder, click **Start**.

This will take a while. A 1080p movie at typical NVENC speeds is usually 5–15 minutes depending on length and your GPU. The output window shows ffmpeg progress.

When it's done, check the output folder. The transcoded file should be substantially smaller than the remuxed input — often 30–50% the size for HEVC vs source H.264, sometimes more.

Play it. Make sure it looks right and the audio works.

**Congrats — you've now done a full Remux → Transcode pipeline.**

## 1.5 What to Try Next

Now that you've got the basic flow down, here's where to go for more:

- **[Rip](02a-Rip-Backup-and-Play)** — Back up your own discs and turn them into files ready for Remux.
- **[Concepts](02-Concepts)** — The mental model. Worth reading once before going deeper, especially the bits on settings files and Plex naming.
- **[Remux Workflow](03-Remux-Workflow)** and **[Transcode Workflow](04-Transcode-Workflow)** — The full version of what you just did, with all the options explained.
- **[File Name Corrections](05-File-Name-Corrections)** — If you have files with messy names (lowercase titles, missing resolution tags, missing years), the app can fix those automatically.
- **[User Preferences](06-User-Preferences)** — Every tab, every checkbox, every dropdown explained.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting)** — When something doesn't work, this is where to look.

If you ran into something the Quick Start didn't cover or got confused at a step, that's worth flagging — it usually means the docs need a fix.
