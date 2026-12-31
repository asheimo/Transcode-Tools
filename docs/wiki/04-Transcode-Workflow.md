# Part 4: Transcode Workflow

This is the full walkthrough of the Transcode side of the app. The [Quick Start](01-Quick-Start) gave you the abbreviated version; this is the same workflow with all the options explained, including the audio decision model that's at the heart of how the app handles soundtracks. If you haven't read [Concepts](02-Concepts) yet, do that first.

This page is structured to stand on its own — there's some overlap with [Part 3](03-Remux-Workflow) where the UI behaves the same, but you don't need to bounce back and forth.

## 4.1 Switching to Transcode Mode

Click **Transcode** at the top of the window, beside **Rip** and **Remux**.

A few things change visually when you switch:

- The lower panels show transcode-specific options (Format/Width/BitRate dropdowns become active)
- The save button changes to **Save Transcode Settings**
- The File menu's run option changes to **Run Transcode**
- Audio tracks default to **all checked** (opposite of remux), since you're producing a delivery copy and usually want everything that came through the remux step
- The settings folder the app reads from / writes to changes from `Remux\` to `Transcode\`

You can switch modes mid-session without losing anything. Saved Remux settings stay where they are; saved Transcode settings live in their own folder. The app reads from whichever folder matches the current mode.

## 4.2 Selecting Input and Output Folders

The two dropdowns at the top of the main window — **Input Directory** and **Output Directory** — drive everything else.

For transcode, the recommended pattern is to point your **input directory at the output of a previous remux step**. That gives you a clean source — remux already trimmed your tracks down to what you want, so transcode just has to make the file smaller without re-doing track selection work.

```
D:\Remuxed\                         ← input directory for transcode
  Beetlejuice (1988)\               ← these populate the folder list
    Beetlejuice (1988).mkv          (already remuxed — clean track list)
  The Lord of the Rings (2001)\
    The Lord of the Rings (2001).mkv
```

Make your **output directory** something different from the remux output — you don't want transcode writing back over your archive masters. A separate folder like `D:\Library\Movies` is the typical setup.

You can absolutely transcode straight from a raw rip without remuxing first. It's just less common because remux is so cheap — there's almost no reason not to do both stages.

A few hidden subfolders the app creates and ignores in the file tree: `Remux\` (settings), `Transcode\` (settings), `Completed\` (auto-moved sources), `Logs\` (per-run logs).

## 4.3 The Folder List and File Tree

Once both directories are set, the **left pane** shows your folders and the **right pane** shows the contents of whichever folder you click.

### The folder list (left pane)

This is just the list of folders in your input directory. Click one to load its contents into the right pane.

- **Amber ⚠ icon** next to a folder name — the folder is missing a `(YYYY)` year label. Visual flag only, not auto-corrected.

The three-dot grip handle between the panes resizes the split.

### The file tree (right pane)

The right pane organizes the contents of the selected folder by file type:

- **Main title** at the top
- **Featurettes**, **Deleted scenes**, **Behind-the-scenes**, **Trailers**, etc. — extras grouped by filename suffix

A file whose ending the app doesn't know is listed at the top, like a main title.

For TV shows, click the season in the left pane; its episodes are listed on the right. Files that sit in the show's own folder, such as extras, are under **Not in a season**.

A note specific to transcode: in transcode mode, **title case correction, extras renaming and resolution append are suppressed**. The assumption is that folder names are already correct from the remux side — if you remuxed first, names got cleaned up then. Missing year detection still runs in both modes (it's just a visual flag, no rename happens).

## 4.4 The Video Panel

When you click a file in the right pane, the bottom of the window populates with three tables. Unlike Remux mode, the video panel is now **interactive** — there are decisions to make.

### Output format

The **Output Format** dropdown is your main choice:

- **HEVC** (H.265) — the default and recommended choice. Smaller files at equivalent quality. Plays on virtually all modern devices.
- **H.264** — older but more universally compatible. Good fallback for very old hardware. Larger files than HEVC at equivalent quality.

It is greyed out on HEVC while [Always Convert to HEVC](06c-Preferences-Encode) is on, which is the default. Hover over the question mark beside it to see why it's locked. To choose H.264, turn that setting off.

Dolby Vision files show **copy (DoVi)** instead, and it can't be changed (more on that below).

### Bit depth

The end of **Track Info** shows the source's bit depth. The **Bit Depth** dropdown sets the output's, and changing the output format sets it to that format's usual one:

- **HEVC** — 10-bit. Smoother skies and dark scenes, and nearly everything that plays HEVC plays it.
- **H.264** — 8-bit. Many devices can't play 10-bit H.264.

It is greyed out when there is no choice: HDR sources stay 10-bit, Dolby Vision is copied, and H.264 on Intel is always 8-bit.

### Preset

The speed and quality setting for this file. It starts at your [default preset](06c-Preferences-Encode). The list goes by your GPU vendor: `p1`–`p7` for NVIDIA, `veryfast`–`veryslow` for Intel.

### Resolution and frame rate

The dropdowns for resolution and frame rate are greyed out — they're placeholders for upcoming work. For now, the output resolution and frame rate match the source.

### Track Info colors

You may see the Track Info column highlighted in one of three colors:

- **Purple** — interlaced source. The app automatically adds `yadif_cuda=mode=1` (NVIDIA) or `vpp_qsv ... deinterlace=2` (Intel) to the filter chain. You don't need to do anything; deinterlace is handled.
- **Amber** — Dolby Vision detected. NVENC can't preserve DoVi RPU metadata, so the output format is automatically locked to **copy (DoVi)** for these files. Hardware acceleration is bypassed — DoVi files stream-copy through, just like a remux. (More in [Part 7](07-HDR-and-Special-Cases).)
- **Blue** — HDR10+ dynamic metadata detected. Currently flagged for identification only; HDR10+ passthrough is a known limitation. The transcode will still work but the dynamic metadata won't carry through.

For an interlaced file, a line under the video table also says **Interlaced, will be deinterlaced**.

HDR10 (static metadata) passes through cleanly without special handling — no color highlight, no warnings. It just works.

## 4.5 The Audio Panel — The Decision Model

This is where most of the per-file thinking happens, and it's worth taking the time to understand it. The audio decision model is built around one core principle: **never re-encode lossy to lossy.**

### Why "never lossy to lossy"

Lossy audio codecs (AC3, EAC3, AAC, MP3, etc.) work by throwing away information you're unlikely to hear. Each generation of lossy encoding throws away more. If you take a lossy AC3 track and re-encode it to a lossy EAC3 track, the second encoder is making decisions based on already-degraded input — the artifacts compound. Even at the same bitrate, the result is worse than the original.

The rule of thumb in the audio community (and Lisa Melton's documentation specifically): **transcode from lossless sources only.** If your source is already lossy, copy it through unchanged. If you want a smaller lossy track, go back to the lossless original and encode from there.

The app's audio panel is built around this rule.

### Per-track decision logic

Here's how each format type is handled. Every track is copied unless you say otherwise.

| Source format | Default behavior | Why |
|---|---|---|
| **AAC** | Copy | Already lossy; re-encoding compounds loss |
| **AC3 (Dolby Digital)** | Copy | Already lossy; re-encoding compounds loss |
| **EAC3 (Dolby Digital Plus)** | Copy | Already lossy; re-encoding compounds loss |
| **DTS-HD MA** | Copy; **+** adds an EAC3 or AC3 version | Lossless source — safe to encode to lossy |
| **TrueHD / Atmos** | Copy; **+** adds an EAC3 or AC3 version | Lossless source — safe to encode to lossy |
| **PCM / FLAC** | Copy; **+** adds an EAC3 or AC3 version | Lossless source — safe to encode to lossy |

The dropdowns let you re-encode a lossy track if you really need to, but in practice you rarely should.

### Per-track controls

Each row in the Audio panel has the following controls:

- **The checkbox** on the left — include this track in the output (checked to start with; opposite of remux)
- **Format** — output codec for this track (`Keep`, `eac3`, `ac3`)
- **Width** — channel layout for this track (`Keep`, `5.1`, `Stereo`)
- **Bit Rate** — target bitrate for the encoded output, in kbps
- **+** — on lossless tracks, adds a converted version (see below)

Tracks come out in the order shown. Set the order at the remux step.

`Keep` means "copy this track as-is, no re-encoding." With Format on Keep, Width and Bit Rate are Keep too.

### What's allowed where

A few constraints the UI enforces automatically:

- **Bitrate options:** 1536, 1024, 640, 448, 384, 320, 256, 192 kbps. (768 is intentionally absent — it's a non-standard value.)
- **Width = Stereo** caps bitrate at 640 kbps.
- **Width = 5.1 (or higher)** allows up to 1536 kbps.
- **Width is capped at the source's channel count** — you can't upmix mono to 5.1, for example.
- **Lossy sources** have their bitrate ceiling enforced — you can't bump an AC3 384 kbps source up to 1536 kbps in the output (you're not adding any data, just allocating more bits to the same lossy material).
- **Stereo with -af aresample=matrix_encoding=dplii** — when you downmix to stereo, the app automatically applies Dolby Pro Logic II matrix encoding so 5.1 receivers can decode it back into surround. This is automatic; no checkbox needed.

The dropdowns cascade automatically: change Width and the BitRate dropdown reshuffles to valid values, snapping back if your previous choice is now out of range. Set Format to Keep and Width and BitRate also reset to Keep.

### The lossless + lossy sub-row pattern

Here's where it gets interesting. Sometimes you want to keep both a lossless track and a derived lossy track in the same output file. For example: "I want the Atmos track for my receiver, and a 640 kbps EAC3 track for devices that can't decode Atmos."

A lossless track (TrueHD, DTS-HD MA, FLAC, PCM) itself can only be kept as it is. It has a **+** button at the right of its row, which adds a converted version below it, called a sub-row. **—** removes a sub-row.

The sub-row starts as `eac3 / 640 kbps`; the bit rate it starts with is set in [Preferences → Encode](06c-Preferences-Encode). You can have **multiple sub-rows per parent** if you want, e.g., one EAC3 640 kbps track and one stereo 256 kbps track derived from the same Atmos source.

Some important rules about sub-rows:

- **Parent and sub-rows act independently.** Unchecking the parent row doesn't affect sub-rows. This means you can choose to *not* include the lossless track in the output but still include the derived lossy track — useful when you want a smaller delivery copy that has only the EAC3, but you want it derived from the high-quality lossless source rather than from a lossy track.
- **Output order:** lossless first, then derived lossy in the order added. Players that auto-pick by track order get the lossless first.
- **Validation:** the app blocks save if no audio tracks are selected at all — neither parents nor sub-rows. You need at least one audio track in the output.

Sub-rows are saved with the file's settings, and come back when you reopen it.

### Common scenarios, end to end

A few worked examples to make this concrete:

**Scenario 1: Source is a typical streaming rip with AC3 5.1 + AC3 commentary**
- Track 1 (AC3 5.1 main): leave on Keep / Keep / Keep — copies through unchanged
- Track 2 (AC3 commentary): leave on Keep / Keep / Keep — copies through unchanged
- Output: same audio as source, just inside the smaller transcoded video container

**Scenario 2: Source is a Blu-ray with TrueHD Atmos main + AC3 commentary**
- Track 1 (TrueHD Atmos): click **+** to add a sub-row at `eac3 / Keep / 640`, then uncheck the TrueHD row. Encodes Atmos → EAC3 640 kbps. Plex-friendly, and without the original TrueHD, which bloats the file.
- Track 2 (AC3 commentary): leave on Keep / Keep / Keep
- Output: clean EAC3 main + commentary

**Scenario 3: Same as Scenario 2 but you want both Atmos and EAC3 in the output**
- Track 1 (TrueHD Atmos): leave parent on Keep / Keep / Keep (it'll copy through). Click **+** and leave the sub-row at `eac3 / Keep / 640`.
- Track 2 (AC3 commentary): leave on Keep / Keep / Keep
- Output: TrueHD Atmos + derived EAC3 640 + commentary

**Scenario 4: Source is DTS-HD MA 7.1 and you want a stereo downmix only**
- Track 1 (DTS-HD MA): uncheck the parent row. Click **+** and set the sub-row to `eac3 / Stereo / 256`. The sub-row stays included even with the parent unchecked.
- Output: a single stereo EAC3 track derived from the lossless source

If this all feels like a lot, remember: for most streaming rips, the right answer is "leave everything on Keep / Keep / Keep" and let the audio copy through. The decision model only really matters when you've got lossless tracks to play with.

## 4.6 The Subtitle Panel

In transcode mode, all subtitle tracks are included automatically — there's no per-track "include or not" decision. The thinking is that you already trimmed the subtitle list at the remux stage, so by the time you're transcoding, every remaining subtitle should make it through.

The one option you do have on each subtitle track is the **Burn** checkbox (covered in 4.7 below).

The Default and Forced flags in the panel are display-only here — they came through from the source and can't be changed.

Subtitle titles set during remux carry through automatically. The transcode uses `-c:s copy` for subtitle streams, which preserves the Matroska Name element mkvmerge wrote at remux. You don't need to re-set titles; just save.

## 4.7 Subtitle Burn-In

"Burning" a subtitle means rendering its text directly into the video pixels — once burned, the subtitle is part of the picture and can't be turned off. There's a **Burn** checkbox per subtitle row. One track can be burned per file.

Burning needs an **NVIDIA** GPU. The checkbox is greyed out with Intel selected, for Dolby Vision files, and for text subtitles.

### When to burn a subtitle

The most common reason: **forced narrative captions** for foreign-language passages or on-screen text. Imagine a movie where most of the dialogue is in English but there's a 30-second scene with characters speaking in another language. You want subtitles for that scene to show automatically, without the viewer having to enable subtitles.

Two ways to handle that:

1. **Track-based forced subtitles** — leave the subtitle as a separate track. If the source marks it Forced, most modern players honor this and auto-display the forced track. This is the cleaner approach because it's reversible.
2. **Burn-in** — render the text into the video so it always shows, regardless of player capabilities. Use this when you don't trust the playback target to honor the Forced flag (older devices, web players, some streaming setups).

Subtitle burn-in is permanent and irreversible. Once burned, you can't turn the subtitle off without re-encoding from a clean source.

### What's supported

- **PGS** (the standard Blu-ray subtitle format) and **VOBSUB** (the standard DVD format) — both are pictures, and can be burned.
- **SRT / ASS** — these are text, and can't be burned yet. Their **Burn** checkbox is greyed out. Keep them as separate tracks.

The burn-in pipeline uses `overlay_cuda` so subtitle compositing happens on the GPU. The app handles a few edge cases automatically:

- **Subtitle frame timing** — sub2video emits at its own frame rate; the app matches subtitle fps to the main video fps to correct caption timing lag.
- **The green-bar fix** — the GPU works on pictures padded to multiples of 32, and a burn can leave that padding in view as a green bar: at the bottom (1080p, 720p, 4K) or down the right side (DVDs). The app sets the output's crop so it isn't shown. It's metadata only, with no re-encode. The exception is H.264 output from a DVD, 720p or 4K source, which can still show the bar; use HEVC for those.
- **The end of the film** — the output ends with the film, however the subtitle track ends.

The burned track is saved with the file's settings, and comes back when you reopen it.

## 4.8 Saving Settings

When you've got the file the way you want it, click **Save Transcode Settings**. As with remux:

1. A `Transcode\` folder is created in the input directory (separate from `Remux\`), with a subfolder for the movie and a settings file holding your choices. The quality flags from Preferences are saved with them.
2. The file's title in the right pane gets a **green** background.

You don't have to save settings for every file. Files without saved settings get processed using the app's defaults — for transcode that means the default NVENC/QSV preset and quality flags, all audio and subtitle tracks copied through, no burn-ins.

### Visual indicators worth knowing about

A few things to spot when something doesn't match expectations:

- **Green file titles** — file has saved settings.
- **Red file titles** — the saved settings can't be used, for example because they were saved for the other GPU vendor. Point at the file to see why, then save them again.
- **Preset field turns amber** — the saved file's preset differs from your current default in [User Preferences](06-User-Preferences). Useful for catching old settings files made before you changed your defaults.
- **Warning under the video table** — the file was saved for the other GPU vendor, or its quality flags differ from the ones in Preferences. The warning says which. Save the file again to take the current ones. Same idea: spotting drift between old saved settings and current defaults. It shows only when something differs. DoVi files are exempt (they always copy, so quality flags don't apply).

These mostly come into play when you re-open old work, not when you're saving fresh.

### View Command

The **View Command** button, next to Save, shows the ffmpeg command. Useful for double-checking before running, or for debugging when output is unexpected.

- **Saved settings** — what a run will use, with the quality flags saved with the file.
- **Current settings - Not Saved** — what's on the screen. A run won't use it until you save.

If you've changed something since saving, you see both, with the differences highlighted. If the saved settings can't be used (a red file), it says why.

If something is missing (no output directory, no audio tracks selected), View Command tells you.

## 4.9 Running the Transcode

When ready, go to **File → Run Transcode**. A new window opens listing the files in your input directory.

### Selecting files to run

Check the folders you want, or **Select All**. For TV shows, check the seasons, and **Not in a season** for files in the show's own folder.

Check **Show individual files** to see the files in each folder and choose between them. A file with saved settings has a green box, one without has a white box (defaults will be used). A red box means its saved settings can't be used until you save them again; those files can't be checked.

The amber checkmark ✓ next to a folder or file label means the output already exists in the output directory. A folder gets one when all of its files are there.

### Test Mode

Worth knowing about right here — there's a **Test Mode** checkbox at the bottom of the Run Transcode window. When enabled, it encodes only a 5-minute slice from the 10-minute mark of the source file. Output gets `[test-nvenc]` or `[test-qsv]` in the filename so you don't confuse it with a real encode.

Constraints:
- Requires **Show individual files** (to pick a single file)
- Exactly one file must be selected — checking a second file while Test Mode is on shows a warning and clears Test Mode

Use it to quickly sanity-check encode quality on a complex scene, or to compare different settings without committing to a full 90-minute encode.

### Starting the run

Click **Start**. If some of the output files already exist, the app lists them and asks first: **Continue** replaces them, **Cancel** runs nothing.

The full ffmpeg command for each file is printed before processing starts (with a blank-line separator), so you can see exactly what's about to run. The right side of the window streams live output as ffmpeg works.

Each file is written to a `Processing\` folder first, and moved into place only when it finishes cleanly. Windows can go to sleep during a long run. See [Before a long job](01-Quick-Start#before-a-long-job). If the app closes during a run, it [offers to continue](08-Logging-and-Troubleshooting#the-app-closed-before-a-job-finished) the next time you start it.

When everything finishes, the window says **--- Complete ---**.

### Live status during the run

Each file, and the folder it is in, gets a color by how it ended: **green** for done, **purple** if the source file wasn't moved by choice, **yellow** for a short file you kept, **red** if something went wrong. Hover over a file for the details, or over **LEGEND** for the list of colors. After the run, **Start** becomes **Refresh**, which lists the folders again. [Part 9](09-Auto-Move#92-folder-colors-during-a-run) has the details.

### Short files

ffmpeg can finish without an error even when a damaged file made it skip most of the picture. So the app compares the frames written with the number the source says it has. If more than one second is missing, the file is **short**.

When the whole run has ended, the app asks about each short file:

- **Keep** — put it in the output directory, replacing one already there
- **Delete** — remove it. This is the default, and closing the box does the same

The source stays in the input directory either way, so you can rip the disc again and rerun it. A file with no frames at all fails without a question.

Some sources don't say how many frames they have, such as clips cut with other tools. The output then says "Frames not checked".

### Verbose logging behavior

Transcode has its own verbose-logging mode separate from remux's. With **ffmpeg Verbose Logging** enabled (in Preferences → Logging), ffmpeg runs at a user-selected log level (warning / info / verbose / debug, default verbose). All output is redirected to the log file, and the Run window shows an animated text ticker:

> Processing… [---- ] Details in log file

The ticker clears on completion. This keeps the UI usable when ffmpeg's verbose output would otherwise spam the window with hundreds of lines per second.

Both verbose toggles (mkvmerge's and ffmpeg's) are gated by the master **Write Log Files** setting; if that's off, no logs are written at all.

Full details on logging are in [Part 8](08-Logging-and-Troubleshooting).

### Auto-move on success

By default, when a folder's files have all run, the ones that succeeded are moved to a `Completed\` subfolder of your input directory, while the next folder is being processed. The opt-out checkbox is **Disable automatic move of completed folders** in [Preferences → File Management](06d-Preferences-File-Management).

Full details (cancel behavior, partial-failure handling, multi-season TV behavior) are in [Part 9](09-Auto-Move).

### Cancelling a run

**Cancel** stops the current file straight away and starts no more. The unfinished file is deleted; files already finished are kept. The output says "Job cancelled."; if a finished folder is still being moved, it says it is waiting for the move.

## 4.10 Right-Click Context Menus

A few useful actions live on right-click menus:

- **A movie folder (left pane)** — **Rename**. Renames the folder on disk and its settings folders.
- **A file (right pane)** — **Rename** (renames the file and its settings file), **Delete Settings File** (asks first), and **Open Settings Folder**.
- **The Run window's OUTPUT pane** — **View Log**, when logging is on. Opens the run's log folder.

To play a file or look at its subtitles, switch to Remux: its **Play** and **Open in SubtitleEdit** buttons do that.

## 4.11 What's Next

You've now got the full picture of transcoding. From here:

- **[File Name Corrections](05-File-Name-Corrections)** — How the title case, resolution append, and missing year features work. Mostly relevant on the remux side, but useful context.
- **[User Preferences](06-User-Preferences)** — Every option in the Preferences window, including the NVENC/QSV quality flags and the Default Preset dropdown that drive transcode defaults.
- **[HDR, Dolby Vision, and Special Cases](07-HDR-and-Special-Cases)** — The full story on the color-coded Track Info indicators (purple/amber/blue), what each means, and how the app handles each case.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting)** — When something goes sideways during a transcode, this is the first stop.
