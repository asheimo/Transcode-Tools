# Part 4: Transcode Workflow

This is the full walkthrough of the Transcode side of the app. The [Quick Start](01-Quick-Start.md) gave you the abbreviated version; this is the same workflow with all the options explained, including the audio decision model that's at the heart of how the app handles soundtracks. If you haven't read [Concepts](02-Concepts.md) yet, do that first.

This page is structured to stand on its own — there's some overlap with [Part 3](03-Remux-Workflow.md) where the UI behaves the same, but you don't need to bounce back and forth.

## 4.1 Switching to Transcode Mode

Transcode Tools opens in Remux mode by default. To switch, use the mode toggle in the UI.

[Image: mode-toggle.png]

A few things change visually when you switch:

- The lower panels show transcode-specific options (Format/Width/BitRate dropdowns become active)
- The save button changes to **Save Transcode Settings**
- The File menu's run option changes to **Run Transcode**
- Audio tracks default to **all checked** (opposite of remux), since you're producing a delivery copy and usually want everything that came through the remux step
- The settings folder the app reads from / writes to changes from `Remux\` to `Transcode\`

You can switch modes mid-session without losing anything. Saved Remux settings stay where they are; saved Transcode settings live in their own folder. The app reads from whichever folder matches the current mode.

## 4.2 Selecting Input and Output Folders

The two dropdowns at the top of the main window — **Input Directory** and **Output Directory** — drive everything else.

[Image: input-output-fields.png]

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

[Image: folder-list-and-tree.png]

### The folder list (left pane)

This is just the list of folders in your input directory. Click one to load its contents into the right pane.

Visual cues:

- **Amber ⚠ icon** next to a folder name — the folder is missing a `(YYYY)` year label. Visual flag only, not auto-corrected.
- **Color flashes during runs** — folders flash amber while in progress, green on success, red on failure.

The three-dot grip handle between the panes resizes the split.

### The file tree (right pane)

The right pane organizes the contents of the selected folder by file type:

- **Main title** at the top
- **Featurettes**, **Deleted scenes**, **Behind-the-scenes**, **Trailers**, etc. — extras grouped by filename suffix
- **Other** — anything that doesn't match a known category

For TV shows, this hierarchy gets one extra level: **Show** → **Season** → **Episodes**.

[Image: tv-show-tree.png]

A note specific to transcode: in transcode mode, **title case correction and resolution append are suppressed** on folder load. The assumption is that folder names are already correct from the remux side — if you remuxed first, names got cleaned up then. Missing year detection still runs in both modes (it's just a visual flag, no rename happens).

### Show Files mode

There's a Show Files toggle in the toolbar (confirm and adjust this line if needed) that switches between showing folders or showing individual files in the tree. Folder mode is faster for batch operations; file mode lets you set settings on individual extras.

## 4.4 The Video Panel

When you click a file in the right pane, the bottom of the window populates with three tables. Unlike Remux mode, the video panel is now **interactive** — there are decisions to make.

[Image: video-panel-transcode.png]

### Output format

The Format dropdown is your main choice:

- **HEVC** (H.265) — the default and recommended choice. Smaller files at equivalent quality. Plays on virtually all modern devices.
- **H.264** — older but more universally compatible. Good fallback for very old hardware. Larger files than HEVC at equivalent quality.

The codec dropdown also includes a **Copy** option that gets used automatically for Dolby Vision sources (more on that below). You don't normally select Copy yourself.

### Resolution and frame rate

The dropdowns for resolution and frame rate are present in the UI but currently **non-functional** — they're placeholders for upcoming work. For now, the output resolution and frame rate match the source.

### Track Info colors

You may see the Track Info column highlighted in one of three colors:

- **Purple** — interlaced source. The CommandBuilder will automatically add `yadif_cuda=mode=1` (NVIDIA) or `vpp_qsv ... deinterlace=2` (Intel) to the filter chain. You don't need to do anything; deinterlace is handled.
- **Amber** — Dolby Vision detected. NVENC can't preserve DoVi RPU metadata, so the output format is automatically locked to **Copy** for these files. Hardware acceleration is bypassed — DoVi files stream-copy through, just like a remux. (More in [Part 7](07-HDR-and-Special-Cases.md).)
- **Blue** — HDR10+ dynamic metadata detected. Currently flagged for identification only; HDR10+ passthrough is a known limitation. The transcode will still work but the dynamic metadata won't carry through.

When any tracks in your selection are interlaced, a **Notice column** appears in the video table. It disappears automatically when you switch to a file with no interlaced tracks. Tooltip on the cell shows the full text when truncated.

HDR10 (static metadata) passes through cleanly without special handling — no color highlight, no warnings. It just works.

## 4.5 The Audio Panel — The Decision Model

This is where most of the per-file thinking happens, and it's worth taking the time to understand it. The audio decision model is built around one core principle: **never re-encode lossy to lossy.**

[Image: audio-panel-transcode.png]

### Why "never lossy to lossy"

Lossy audio codecs (AC3, EAC3, AAC, MP3, etc.) work by throwing away information you're unlikely to hear. Each generation of lossy encoding throws away more. If you take a lossy AC3 track and re-encode it to a lossy EAC3 track, the second encoder is making decisions based on already-degraded input — the artifacts compound. Even at the same bitrate, the result is worse than the original.

The rule of thumb in the audio community (and Lisa Melton's documentation specifically): **transcode from lossless sources only.** If your source is already lossy, copy it through unchanged. If you want a smaller lossy track, go back to the lossless original and encode from there.

The app's audio panel is built around this rule.

### Per-track decision logic

Here's how each format type is handled. The defaults match the rule above — the app does the right thing automatically for almost every track type.

| Source format | Default behavior | Why |
|---|---|---|
| **AAC** | Copy | Already lossy; re-encoding compounds loss |
| **AC3 (Dolby Digital)** | Copy | Already lossy; re-encoding compounds loss |
| **EAC3 (Dolby Digital Plus)** | Copy (or re-encode at different bitrate, user choice) | Already lossy, but EAC3 → EAC3 at different bitrate is sometimes useful for size tuning |
| **DTS-HD MA** | Encode to EAC3/AC3/AAC | Lossless source — safe to encode to lossy |
| **TrueHD / Atmos** | Encode to EAC3/AC3/AAC | Lossless source — safe to encode to lossy |
| **PCM / FLAC** | Encode to EAC3/AC3/AAC | Lossless source — safe to encode to lossy |

The dropdowns let you override the defaults track by track if you really need to, but in practice you rarely should.

### Per-track controls

Each row in the Audio panel has the following controls:

- **IsSelected** — include this track in the output (default true; opposite of remux)
- **Format** — output codec for this track (`Keep`, `eac3`, `ac3`, `aac`)
- **Width** — channel layout for this track (`Keep`, `5.1`, `Stereo`)
- **BitRate** — target bitrate for the encoded output, in kbps
- **Default** flag — this track is the default
- **Order** — drag rows to reorder

`Keep` means "copy this track as-is, no re-encoding." When all three of Format, Width, and BitRate are set to Keep, the track is a stream copy.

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

Lossless tracks (TrueHD, DTS-HD MA, FLAC, PCM) get a **+ expander** on the left of the row. Click it to add a sub-row:

[Image: audio-sub-row-expander.png]

The sub-row defaults to `eac3 / 640 kbps` and represents a derived lossy version. You can have **multiple sub-rows per parent** if you want, e.g., one EAC3 640 kbps track and one AAC stereo 256 kbps track derived from the same Atmos source.

Some important rules about sub-rows:

- **Parent and sub-rows act independently.** Unchecking the parent row doesn't affect sub-rows. This means you can choose to *not* include the lossless track in the output but still include the derived lossy track — useful when you want a smaller delivery copy that has only the EAC3, but you want it derived from the high-quality lossless source rather than from a lossy track.
- **Parent Format and BitRate lock to Keep when sub-rows exist.** Once you've added a derived lossy sub-row, the parent must be a stream copy (Keep). The encoder runs once on the lossless source to produce the sub-row; the parent itself is just copied through if it's selected.
- **Output order:** lossless first, then derived lossy in the order added. Players that auto-pick by track order get the lossless first.
- **Validation:** the app blocks save if no audio tracks are selected at all — neither parents nor sub-rows. You need at least one audio track in the output.

### Sub-row restore on settings load

When you reload a saved settings file that contains derived lossy tracks, the app detects duplicate `-map 0:a:N` entries in the saved command and synthesizes the sub-rows automatically. So your sub-row work survives a save-and-reload cycle correctly.

### Common scenarios, end to end

A few worked examples to make this concrete:

**Scenario 1: Source is a typical streaming rip with AC3 5.1 + AC3 commentary**
- Track 1 (AC3 5.1 main): leave on Keep / Keep / Keep — copies through unchanged
- Track 2 (AC3 commentary): leave on Keep / Keep / Keep — copies through unchanged
- Output: same audio as source, just inside the smaller transcoded video container

**Scenario 2: Source is a Blu-ray with TrueHD Atmos main + AC3 commentary**
- Track 1 (TrueHD Atmos): change Format to `eac3`, leave Width on Keep, set BitRate to 640. Encodes Atmos → EAC3 640 kbps. Plex-friendly. Don't keep the original TrueHD if delivery is the goal — it bloats the file.
- Track 2 (AC3 commentary): leave on Keep / Keep / Keep
- Output: clean EAC3 main + commentary

**Scenario 3: Same as Scenario 2 but you want both Atmos and EAC3 in the output**
- Track 1 (TrueHD Atmos): leave parent on Keep / Keep / Keep (it'll copy through). Click the + expander, add a sub-row at `eac3 / Keep / 640`.
- Track 2 (AC3 commentary): leave on Keep / Keep / Keep
- Output: TrueHD Atmos + derived EAC3 640 + commentary

**Scenario 4: Source is DTS-HD MA 7.1 and you want a stereo downmix only**
- Track 1 (DTS-HD MA): uncheck the parent row. Click the + expander, add a sub-row: `eac3 / Stereo / 256`. Sub-row stays included even with parent unchecked.
- Output: a single stereo EAC3 track derived from the lossless source

If this all feels like a lot, remember: for most streaming rips, the right answer is "leave everything on Keep / Keep / Keep" and let the audio copy through. The decision model only really matters when you've got lossless tracks to play with.

## 4.6 The Subtitle Panel

In transcode mode, all subtitle tracks are included automatically — there's no per-track "include or not" decision. The thinking is that you already trimmed the subtitle list at the remux stage, so by the time you're transcoding, every remaining subtitle should make it through.

[Image: subtitle-panel-transcode.png]

The one option you do have on each subtitle track is the **Burn** checkbox (covered in 4.7 below).

The Default and Forced flags in the panel are display-only here — they came through from the source and aren't editable in transcode mode. Edit them at remux time if you need to.

Subtitle titles set during remux carry through automatically. The transcode uses `-c:s copy` for subtitle streams, which preserves the Matroska Name element mkvmerge wrote at remux. You don't need to re-set titles; just save.

## 4.7 Subtitle Burn-In

"Burning" a subtitle means rendering its text directly into the video pixels — once burned, the subtitle is part of the picture and can't be turned off. There's a checkbox per subtitle row.

[Image: subtitle-burn-checkbox.png]

### When to burn a subtitle

The most common reason: **forced narrative captions** for foreign-language passages or on-screen text. Imagine a movie where most of the dialogue is in English but there's a 30-second scene with characters speaking in another language. You want subtitles for that scene to show automatically, without the viewer having to enable subtitles.

Two ways to handle that:

1. **Track-based forced subtitles** — leave the subtitle as a separate track, mark it Forced + Default. Most modern players honor this and auto-display the forced track. This is the cleaner approach because it's reversible.
2. **Burn-in** — render the text into the video so it always shows, regardless of player capabilities. Use this when you don't trust the playback target to honor the Forced flag (older devices, web players, some streaming setups).

Subtitle burn-in is permanent and irreversible. Once burned, you can't turn the subtitle off without re-encoding from a clean source.

### What's supported

The app supports burning all common subtitle types:

- **PGS** (the standard Blu-ray subtitle format) — image-based, rendered via the GPU overlay pipeline
- **VOBSUB** (the standard DVD subtitle format) — also image-based, same pipeline
- **SRT / ASS** (text-based) — rasterized via libass on the CPU, then composited via the same GPU overlay path

The burn-in pipeline uses `overlay_cuda` (NVIDIA) or its QSV equivalent so subtitle compositing happens on the GPU. The app handles a few edge cases automatically:

- **Subtitle frame timing** — sub2video emits at its own frame rate; the app matches subtitle fps to the main video fps to correct caption timing lag.
- **Color space** — `overlay_cuda` requires `yuv420p`, so the app uses `-profile:v main10` on the encoder to handle 10-bit promotion correctly without needing `p010le` on the overlay input.
- **The 1080p green-bar fix (SPS crop)** — for sources whose height isn't 16-aligned (like 1080), the GPU pads the surface to 1088 lines, leaving uninitialized memory at the bottom that renders as a green bar. The app appends `-bsf:v hevc_metadata=crop_bottom=N` to the NVENC HEVC burn path to set the display crop correctly. Metadata-only — no re-encode penalty.

### Burn-in restore on settings load

When you reload a settings file that has a subtitle marked for burn-in, the app detects this by scanning the saved command for the bracketed `[0:s:N]` token inside `filter_complex`. (Token-scanning on `command.Split(' ')` doesn't work because the quoted filter_complex value collapses into a single token.) Burn-in settings survive a save-and-reload correctly.

## 4.8 Saving Settings

When you've got the file the way you want it, click **Save Transcode Settings**. As with remux:

1. A `Transcode\` folder is created in the input directory (separate from `Remux\`), with a subfolder for the movie and a `.txt` file containing the ffmpeg command.
2. The file's title in the right pane turns **green**.
3. The file is now eligible to be processed when you click Run Transcode.

You don't have to save settings for every file. Files without saved settings get processed using the app's defaults — for transcode that means the default NVENC/QSV preset and quality flags, all audio and subtitle tracks copied through, no burn-ins. The transcode no-settings path runs from defaults without saving a `.txt` file.

### Visual indicators worth knowing about

A few things to spot when something doesn't match expectations:

- **Green file titles** — file has saved settings.
- **Amber warning** in the View Command output — current UI selections differ from the saved settings file. Shows up when you load a file that already has saved settings, then change something without re-saving.
- **Preset field turns amber** — the saved file's preset differs from your current default in [User Preferences](06-User-Preferences.md). Useful for catching old settings files made before you changed your defaults.
- **Warning column in the video table** — the saved file's NVENC quality flags differ from your current default (compared as `-flag value` pairs). Same idea: spotting drift between old saved settings and current defaults. The column appears only when there's a mismatch and disappears automatically when switching to a file with no mismatch. DoVi files are exempt (they always copy, so quality flags don't apply).

These mostly come into play when you re-open old work, not when you're saving fresh.

### View Command

The View Command option (location depends on the UI — confirm and adjust this line if needed) shows the actual ffmpeg invocation that will be run. Always built from current UI state. Useful for double-checking before running, or for debugging when output is unexpected.

If you have unsaved changes that would block a run (no output directory, no audio tracks selected), View Command surfaces those as well — same blocking conditions as Save.

## 4.9 Running the Transcode

When ready, go to **File → Run Transcode**. A new window opens listing the files in your input directory.

[Image: run-transcode-window.png]

### Selecting files to run

Right-click in the list for **Select All** / **Deselect All**, or check individual rows. Files with saved settings show a colored marker (green) so you can see which ones use customized settings vs. defaults.

Episode-level checkboxes show **white** (no saved settings — defaults will be used) or **green** (saved settings exist). Movie-level checkboxes follow the same pattern. For TV shows, you can select at the show level, season level, or per-episode.

The amber checkmark ✓ next to a folder or file label means the corresponding output file already exists in the output directory. The async background scan that produces these checkmarks runs when the Run window opens and again when you toggle Show Files mode.

### Test Mode

Worth knowing about right here — there's a **Test Mode** checkbox in the Run Transcode toolbar. When enabled, it encodes only a 5-minute slice from the 10-minute mark of the source file (using ffmpeg output-side seek with `-ss 00:10:00 -t 00:05:00` after the input). Output gets a `[test-nvenc]` or `[test-qsv]` moniker in the filename so you don't confuse it with a real encode.

Constraints:
- Only enabled in Transcode mode
- Requires Show Files mode (to pick a single file)
- Exactly one file must be selected — checking a second file while Test Mode is on shows a warning and clears Test Mode

Use it to quickly sanity-check encode quality on a complex scene, or to compare different settings without committing to a full 90-minute encode.

### Starting the run

Click **Start Transcode**. The full ffmpeg command for each file is printed before processing starts (with a blank-line separator), so you can see exactly what's about to run. The right side of the window streams live output as ffmpeg works.

When everything finishes, the window logs **Job Completed**.

### Live status during the run

- **Folder/file labels flash amber** while a folder is in progress
- **Green** when the folder finishes successfully
- **Red** if a folder fails
- For TV shows, colors apply at the show level too

[Image: run-window-color-flashes.png]

### Verbose logging behavior

Transcode has its own verbose-logging mode separate from remux's. With **ffmpeg Verbose Logging** enabled (in Preferences → Logging), ffmpeg runs at a user-selected log level (warning / info / verbose / debug, default verbose) without `-stats`. All output is redirected to the log file, and the Run window shows an animated text ticker:

> Processing… [---- ] Details in log file

The ticker clears on completion. This keeps the UI usable when ffmpeg's verbose output would otherwise spam the window with hundreds of lines per second.

When ffmpeg verbose logging is disabled, the log level resets to verbose by default. Both verbose toggles (mkvmerge's and ffmpeg's) are gated by the master **Write Log Files** setting; if that's off, no logs are written at all.

Full details on logging are in [Part 8](08-Logging-and-Troubleshooting.md).

### Auto-move on success

By default, when all files in a folder process successfully, the source folder is moved to a `Completed\` subfolder of your input directory. This runs in parallel with processing, so folder N+1 can start while folder N is being moved.

For transcode this is especially useful — once a folder is moved to `Completed\`, you know it's done and you can move on. The opt-out checkbox is in [User Preferences → Remux](06-User-Preferences.md) (**Disable automatic move of completed folders**).

Full details (cancel behavior, partial-failure handling, multi-season TV behavior) are in [Part 9](09-Auto-Move.md).

### Cancelling a run

The **Cancel** button stops new files from starting but lets the current file finish. With auto-move enabled, you'll see "Job cancelled. Waiting for folder moves to complete…" while in-flight moves complete; the Close button is disabled until then.

## 4.10 Right-Click Context Menus

A few useful actions live on right-click menus throughout the UI:

- **In the folder list** — right-click for **Rename** (renames folder + matching `.txt` settings files; case-only renames use a two-step temp rename to work around Windows case-insensitive filesystems).
- **In the file tree** — right-click for **Rename**, the preview options below, and (when the file has saved settings) a **delete saved settings** option with a confirmation prompt.
- **Preview options** in the file tree — open in mpv, open in Subtitle Edit, open folder in Explorer. Each requires the corresponding tool to be configured in [User Preferences → Tool Paths](06-User-Preferences.md); unconfigured tools show as disabled menu items.
- **In the Run window** — right-click for Select All / Deselect All. With logging enabled, a folder's right-click menu also includes **View Log** which opens the session's log directory in Explorer.

(Exact menu wording will vary slightly from what's described here — confirm and adjust as needed.)

## 4.11 What's Next

You've now got the full picture of transcoding. From here:

- **[File Name Corrections](05-File-Name-Corrections.md)** — How the title case, resolution append, and missing year features work. Mostly relevant on the remux side, but useful context.
- **[User Preferences](06-User-Preferences.md)** — Every option in the Preferences window, including the NVENC/QSV quality flags and the Default Preset dropdown that drive transcode defaults.
- **[HDR, Dolby Vision, and Special Cases](07-HDR-and-Special-Cases.md)** — The full story on the color-coded Track Info indicators (purple/amber/blue), what each means, and how the app handles each case.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting.md)** — When something goes sideways during a transcode, this is the first stop.
