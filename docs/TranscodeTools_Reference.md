# Transcode Tools WPF — Project Reference & Scope

## Overview

Transcode Tools is a personal media processing utility migrated from VB.NET WinForms to C# WPF (.NET 10). The application uses mkvmerge, ffmpeg, ffprobe, and robocopy to remux and transcode MKV video files. The core goal is maximum file size reduction without unacceptable compromise to video or audio quality, leveraging NVIDIA GPU hardware acceleration throughout the processing pipeline.

## Migration Status

| Step | Status | Notes |
| --- | --- | --- |
| Step 1 — Basic layout | **✓ Complete** | |
| Step 2 — User Preferences | **✓ Complete** | other-transcode and Ruby removed |
| Step 3 — File browser / TreeView | **✓ Complete** | |
| Step 4 — ffprobe integration | **✓ Complete** | |
| Step 5 — Settings save/load | **✓ Complete** | CommandBuilder.cs |
| Step 6a — Run window: Remux | **✓ Complete** | |
| Step 6b — Run window: Transcode | **✓ Complete** | Direct ffmpeg CUDA pipeline; confirmed optimal settings `-preset p5 -cq 19 -spatial-aq 1 -aq-strength 10` |
| Step 7 — Style MessageBoxes | **✓ Complete** | Aero2 ControlTemplate override |
| Step 8 — TV show folder hierarchy | **✓ Complete** | Show/Season TreeView nodes |
| Step 9 — Right-click rename from TreeView | **✓ Complete** | File rename + settings record rename; case-only fix with two-step temp rename |
| Step 10 — Adjustable splitter | **✓ Complete** | Three-dot grip, shared column layout |
| Step 11 — App opens centered | **✓ Complete** | `WindowStartupLocation=CenterScreen` |
| Step 12 — Code refactor/cleanup | **Pending** | Includes dark mode/Fluent theme, DataGrid conversion |

### UI Enhancements

- Recently loaded folders: history dropdowns for input and output, persisted, configurable size in User Preferences
- Adjustable splitter with three-dot grip handle between folder list and file tree
- App opens centered on screen
- ComboBox full Aero2 ControlTemplate override with rounded corners
- TreeViewItem full ControlTemplate override — eliminates Aero2 RelativeSource binding errors
- GridViewColumnHeader full ControlTemplate override (2026-12-01) — Aero2's own template less its hover and pressed highlight, since no list sorts by header; the resize gripper and its divider line are unchanged. Applies to every list header in the app [J-T8]
- Default window width: 1000px, 50/50 panel split
- About box (2026-12-08): the app's own box style (ThemedDialog) with the lookup sources' credits (Rip Mode — Lookup Sources) [Q-T8]
- App-styled boxes (2026-12-01): MessageDialog (a message with Windows' own information, warning or error icon and one accented OK) and ConfirmDialog (the question-mark icon, Cancel and a button named for what it does) share one layout, ThemedDialog. Every box in Rip mode uses them; Remux, Transcode and Preferences still use the stock Windows MessageBox [K-T1..K-T6]
- Dark title bars (2026-12-01): Windows draws the title bar, so the theme never reached it; DarkTitleBar asks Windows for the dark title bar on every window as it loads, and again on open windows when the Windows theme changes. App-wide (Andy) [K-T6]
- Run window: episode-level checkboxes show white (no settings) or green (has settings), matching movie-level behaviour
- Run window: full command displayed before each file processes (with blank line separator). A Transcode file with no settings runs from defaults without saving them, or is copied as it is when Always Convert to HEVC is off (2026-12-15; before that the setting did nothing). Test Mode always encodes [AF-T3].
- Log files: written to `<OutputDir>\Logs\yyyyMMdd_HHmmss\<FolderName>\<n>.log`. Contains timestamped header, command, and run output. Progress lines stripped from plain logs. View Log right-click opens session folder in Explorer (hidden when logging off). Logs folder excluded from folder tree.
- Verbose logging — split into two independently toggled settings under Write Log Files. mkvmerge Verbose Logging (Remux): invokes mkvmerge with `-v`, raising verbosity to level 2 and adding Matroska element detail to the log file. ffmpeg Verbose Logging (Transcode): ffmpeg runs at user-selected log level (warning/info/verbose/debug, default verbose); all output redirected to log file; Run window shows animated text ticker "Processing… [---- ] Details in log file". Ticker clears on completion. Log level resets to verbose when ffmpeg verbose logging is disabled. Both settings are gated by Write Log Files and are applied when the command is built at run time.
- Right-click rename from folder list (folder-level rename) — completed
- Audio drag disabled state: no cursor feedback when fewer than 2 tracks selected — completed
- Delete Settings File (right-click a file) removes its settings record, with confirmation — completed
- Open Settings Folder (right-click a file) opens its Remux\ or Transcode\ settings folder — completed
- User Preferences: NVENC Quality Flags field added to Default Options — completed
- User Preferences: Default NVENC Preset dropdown (None, p1–p7) added to Default Options — completed
- Auto-move completed folders — on a successful run, only the files that ran move to the same place under `<InputDirectory>\Completed\` (`File.Move`, a rename on the same drive), so a later disc of a season merges into the folder an earlier one left there. The move unit is the selected folder — a movie folder or a show's season folder; a season or (with Show Files on) a file that wasn't ticked stays in Input. A source folder, and a show folder left with no seasons, is removed once empty. Moves run in parallel with processing; each folder is queued as soon as all its files have run (see Run Window - Output Safety for one with a failed file). Files already in Completed\ under the same name are listed in one Yes/No box at Start, before anything runs: Yes overwrites them as their folders move, with no second warning; No runs anyway and leaves the folders holding them in Input ("Move skipped (files already in Completed)", purple). A file that appears in Completed\ during the run is not overwritten; its folder fails, red and logged. Row colours: see Run Window - Output Safety. Cancel waits for in-flight moves to finish before enabling Close. (Group G part 4, 2026-11-28: G-T13..G-T18.) Opt-out checkbox in User Preferences ("Disable automatic move of completed folders") defaults off. MainWindow tree refreshes on Run window close.
- Run window output checkmarks — on open and after each run, an async background scan compares input folder .mkv files against the output folder. Appends an amber ✓ to folder labels where all files are present, and to individual file labels in Show Files mode. Label text colour is unchanged. Cancels and restarts on Show Files toggle.
- Subtitle order (2026-12-15) — dragging subtitle rows sets their order in the output, as it does for audio (mkvmerge `--track-order`), and a saved order is restored when the file is opened or run. Before this the order was saved but never used [AF-T2]
- Subtitle track naming — Title column added to the Remux subtitle list. Display-only cell; edited via right-click → "Edit Title…" which opens a modal dialog. Probed from `tags.title` on load. Emitted as `--track-name TID:"value"` to mkvmerge when non-empty. Saved in the settings record and restored from it. Carries through any subsequent transcode automatically because `-c:s copy` preserves the Matroska Name element mkvmerge writes. Scope is subtitles only — audio Title remains display-only for now.
- Title metadata (2026-12-15, Andy) — Remux writes the title inside the .mkv (mkvmerge `--title`) from the file's name: its `{...}` tags are dropped, then the ending after the last dash when that is a resolution or an extras type; any other dash stays ("Sergeant York (1941) {tmdb-16442}-1080p" -> "Sergeant York (1941)"). It was cut at the first dash before. File and folder names are not changed. An edition's title doesn't say which edition. Files with no Remux settings are copied as they are and keep the title they came with; Transcode carries the title through. [U-T1, U-T2]
- View Command — builds from the on-screen choices (the Output Directory box stands in for the run's Output); blocking conditions (no output directory, no audio selected) fire normally. When the file has a settings record and the on-screen choices differ from it (GPU vendor and quality flags left out), an amber warning says so: "The current selections differ from the saved settings file." [H-T6]
- Settings mismatch detection — on loading a Transcode settings record: Preset field turns amber when the saved preset differs from `AppSettings.DefaultPreset`. Warning column appears in the video table when the record's quality flags differ from the active vendor's flags in Preferences (compared as `-flag value` pairs, in any order). Both exempt for DoVi streams. Column removed automatically when switching to a file with no mismatch, and cleared by saving.
- Screen-sleep / system-sleep keep-awake — while a Run window is processing, the app calls `SetThreadExecutionState` with `ES_CONTINUOUS | ES_SYSTEM_REQUIRED | ES_DISPLAY_REQUIRED` to prevent Windows idle-timer sleep and keep the display on. Released on run completion, cancel, or window close. Fixes the NVENC stall observed when the display sleeps mid-job (NVIDIA driver drops the GPU to a low-power state and the encode session stalls until the display wakes), and the latent risk of full system sleep mid-job. Implemented in `PowerKeepAwake.cs`; acquired/released around the run loop in `RunRemux.StartBtn_Click`. Applies to both remux and transcode runs.
- Single-instance enforcement — `App.OnStartup` acquires a named mutex (`Local\TranscodeTools_SingleInstance_v1`) before any other initialisation. A second launch detects the existing instance, brings its main window to the foreground via `SetForegroundWindow` (with `ShowWindow` restore if minimised), shows an "Already Running" message box, and exits cleanly without constructing MainWindow. Mutex released in `OnExit`. `Local\` scope means concurrent instances are blocked per Windows user session — different users on the same machine each get their own. Single Run window per app instance is already enforced by `MainWindow.Run_Click` using `ShowDialog` (modal); no additional guard needed.

## Run Window — Output Safety

Group H, 2026-11-29 (Andy). Shared by Remux and Transcode (`RunRemux.xaml.cs`).

- Every file goes to `<Output>\<folder>\<file>`, the Run window's Output. The command is built at run time from the file's settings record (see Settings Records), so no path is ever saved. [H-T1]
- Files are written to `<Output>\Processing\<folder>\<file>` and moved into place (a rename on the same drive) only when they finish cleanly. Cancel or failure deletes the staged file, so no partial file is left and the file already in Output is untouched. Each file's staging path is emptied before it runs, which clears anything a crash left. `Processing\` is in the global exclusion list and is removed once empty. [H-T1, H-T3, H-T7]
- Output files that already exist are listed in one box at Start, each by its display name (Andy, from H-T2: the movie or show folder without its {tags}, year kept so remakes stay apart, then "- Privy" for an extra, "- Director's Cut" for an edition, the episode part for an episode, nothing more for a main title; the Completed\ box lists the same way), capped at 20 lines: "N files already exist. Overwrite?", buttons Continue / Cancel, Cancel the default. Continue replaces them as each file finishes; Cancel means nothing runs. It is asked before the Completed\ box. A file that appears in Output during the run is not replaced: that file fails (red, logged) and the finished file stays in `Processing\` with its path in the log. [H-T2, H-T3, H-T4]
- mkvmerge's exit code 1 (finished with warnings) counts as done, logged "mkvmerge finished with warnings"; 2 is an error. ffmpeg: 0 is done. robocopy: 0-7 is done. [not tested: no file at hand that makes mkvmerge warn]
- A settings record that can't be read is a failure (logged), not a silent pass.
- Short transcodes (Andy, 2026-12-17): ffmpeg ends with 0 even when a damaged file lost most of its frames, or all of them. The frames it says it wrote (the last `frame=` line; `-stats` is on in verbose logging too) are set against the source's own count, the NUMBER_OF_FRAMES tag MakeMKV and mkvmerge write. More than one second missing makes it short: it stays in `Processing\`, and when the whole run has ended, so a batch never waits, a box per file asks Keep (into Output) or Delete (the default; Esc and closing the box too). The source stays in Input either way. No frames at all is a plain failure. Test Mode, Remux and copies are not checked. [AI-T1, AI-T2]
  - What to expect (`CommandBuilder.ExpectedFrames`): the source's count, doubled for an interlaced source on NVIDIA (`yadif_cuda=mode=1` makes a picture of each half). A few interlaced files already store, and count, each half on its own; those are not doubled. Intel's deinterlacing is taken as one picture out for one in, not tested.
  - A count that doesn't fit the file's length is not used: a clip cut with ffmpeg keeps the tag of the film it came from. With no usable count the output says "Frames not checked".
  - Measured 2026-12-17: 790 of 790 readable files in F:\Remux, H:\Video and F:\remux_test carry a count; none of 215 finished transcodes was short.
- Rows after a run (Andy, 2026-12-17). Each file that ran has a row under its folder (added at Start when Show Files is off) and a state: Done green, Left purple (the user said No to the Completed\ box), Kept yellow (a short file kept), Failed red. The folder takes its most serious file's colour; amber while it moves. Kept and Failed open the folder and its show. Cancelled: no colour. [AI-T1, AI-T2]
  - Details are on the file only, on hover, kept short and impersonal: "Done, source file moved" / "not moved", "Source file not moved by choice", "Only N of N frames written", "Deleted, N of N frames written", "Failed, see the log", "The file could not be read", "Short, waiting for the batch run to complete". View Log on a file's right-click menu opens its own log; there is none with Write Log Files off.
  - Colours and check marks never share a row: Start takes the marks off the rows that run. A mark says an output exists, maybe from an earlier run; a colour says how this run went.
  - After a run Start reads Refresh, which builds the tree again (nothing ticked), so files that moved can't be run from a stale list and a stray Start can't wipe the colours.
  - The brushes are in `RunRemux.xaml`, named `<state>Row`, shared with LEGEND, the label right of OUTPUT that explains them on hover. Tooltips app-wide take the theme's colours.
- A folder's good files move even when another in it fails; only the failed, short and kept ones stay (Andy, 2026-12-17; before, the whole folder stayed). Opt-out in Preferences, File Management: "Disable automatic move of completed files when another in the folder fails" (`DisableMoveCompletedFiles`, default off; greyed and cleared while folder moves are off, since that setting turns off every move). [AI-T1, AI-T4]
- The OUTPUT box works as Rip's output window does (2026-12-16, Andy; `RunOutput.cs`): lines go into memory as the tool prints them and the box takes them in one go, four times a second, keeping about the last 20,000 (`JobOutput`); the log keeps them all. It follows new lines only while scrolled to the bottom. The progress line (frame=, Progress:, robocopy's percentage, the verbose ticker) is the last line and is replaced by each update; a folder's move is shown above it. Before that every line rebuilt the box's whole text, and a tool printing errors on every frame froze the window [AG-T1..AG-T3]
- Cancel is the default (Enter answers No / Cancel, and in the app-styled boxes Cancel carries the accent colour, since the accented button reads as the default) on the boxes asked before a job runs or overwrites: Rip's backup "already exists" and "processed before", Complete's "older backup in Completed", "Files already exist" and both Complete confirms; the Run window's overwrite and Completed\ boxes. Apply, Clear names and Clear History keep their old default. [H-T4, H-T8]

## Settings Records

Group H, 2026-11-29 (Andy). A file's Remux and Transcode settings are JSON records of the choices made for it (`FileSettings.cs`), replacing the old settings .txt files that held a finished command line. The command is built from the record each time the file runs.

- Kept at `<Input>\Remux\<folder>\<file>.json` and `<Input>\Transcode\<folder>\<file>.json`. Saved through a temporary file swapped into place. Saving no longer needs an Output Directory. [H-T1]
- Remux records hold the audio tracks kept (in output order, with the default), and the subtitle tracks kept (default, forced, title). Transcode records hold output format, preset, every audio row in table order (kept or not, format, width, bitrate, derived sub-rows after their parent), the burned subtitle track, and the GPU vendor with its quality flags at save time. Tracks are named by their stream number in the source. No paths, tool locations or titles are saved. [H-T1, H-T12]
- The quality flags belong to the file: a run uses the record's flags, not the current Preferences. A record saved for the other GPU vendor won't run until saved again: the main window shows the file red with the reason as its tooltip; in the Run window Show Files is switched on and locked while any such file is listed, and those files are greyed so they can't be ticked. A record that can't be read is treated the same way. [H-T10]
- A record naming tracks the file doesn't have: on selecting the file, a "Settings Don't Match" box lists them, the tracks that match are applied, and the file shows red until saved again. In a run, each file with a record is probed just before it runs (one ffprobe per file) and such a file fails, logged. [H-T11]
- Old settings .txt files: choosing an Input folder in Remux or Transcode looks under its `Remux\` and `Transcode\` for .txt files; if any, one box says they are no longer used and offers Delete / Cancel, Delete the default (Andy: what users should be encouraged to do). Cancel leaves them, and they are offered again the next time the folder is chosen. They are never read. Loose .txt files elsewhere are not touched. [H-T9]

## Files in a Show's Own Folder

Andy, 2026-12-15 (`ShowFolder.cs`). A folder with subfolders is listed as a show, each subfolder a season. Files directly in it, such as the extras Rip puts there for a disc that spans seasons, are listed under the show as "Not in a season", in the main window and the Run window. They are treated as a season folder is: their settings are at `<Input>\Remux\<Show>\<file>.json`, and they run and move to `Completed\<Show>\` on their own. Before this they were never listed or run. [AF-T7]

## File Name Corrections

All three features are grouped under 'File Name Corrections' in User Preferences. Load-time order: title case first, resolution append second. Title case and resolution append are suppressed in Transcode mode — folder names are assumed correct on the transcode side. Missing year detection runs in both modes.

### Title Case Correction

- Summary dialog on folder load shows proposed renames with per-item checkboxes
- Permanent dialog — user reviews and selectively applies on every load
- Renames folder on disk + matching settings folders
- User-editable acronym list in preferences (HDR, UHD, DTS, etc.), matched as whole words only
- The rules (`TitleCase.cs`, Andy 2026-12-15): small words (a, of, the, with, ...) are lowercase unless first, last, or first after a dash, colon or bracket; Roman numerals II to XXXIX are uppercase; what follows the last dash is left alone. Before this every word was capitalised ("The Lord Of The Rings", "Rocky Iii") and the acronym list matched inside words ("IsAAC Asimov") [AF-T1]
- Preference checkbox to disable (default: on)
- Case-only renames use two-step temp folder as intermediate step (Windows case-insensitive FS)
- Plex tags in braces (`{tmdb-9334}`, `{edition-Extended}`) are left exactly as written; a dash inside one is never taken for the category dash (2026-11-23, for Rip mode's TMDB names)
- Movie files are renamed the same way as extras: on folder select, no dialog. One that starts with its folder's name takes the folder's spelling, any other is title cased (asked for 2026-04-18, missed then; built 2026-12-15) [AF-T1]
- Extras/featurette .mkv files auto-renamed on folder select (no dialog) — applies `ToTitleCase` to files with a known category suffix (`-featurette`, `-deleted`, `-behindthescenes`, etc.) in both movie and TV season folders. Skips episode files (S01E01, S01E100, S1940E017, S01E01E02: two to four season digits, two or three episode digits). Matching settings records renamed automatically.

### Auto-Append Resolution

- Probes main title files with ffprobe on folder load (movies only, not TV)
- Appends resolution label (`-1080p`, `-2160p` etc.) to filenames that lack one
- The label goes by width as well as height (2026-12-15): 3000 wide or 2160 lines is 2160p, 1800 or 1080 is 1080p, 1200 or 720 is 720p, then 576 and 480 by height. By height alone, a film stored without its black bars (1920x800) was labelled 720p [AF-T6]
- Skips files with existing resolution suffix by default
- 'Always verify via ffprobe' option in preferences (default: off)
- Renames matching settings records
- Per Plex docs: resolution label comes after edition tag — e.g. `Title (Year) {edition-X}-1080p.mkv`

### Missing Year Detection

- Amber ⚠ warning on FolderNode (left panel) when folder name has no (YYYY)
- Amber ⚠ warning on FileLeafNode (right panel) for main title files only
- Tooltip: 'Missing Year Label'
- Visual flag only — no auto-correction
- TV episode files under SeasonNode are exempt from the warning

## Video Pipeline

### Hardware Acceleration

- `-hwaccel cuda -hwaccel_output_format cuda`
- `-c:v <codec>` (2026-12-16, Andy: one kind of decoder for every format) — ffmpeg's own decoder, named as ffprobe names the codec (h264, hevc, mpeg2video, vc1, vp8, vp9, av1). With `-hwaccel cuda` it decodes on the card and the frames stay there for the encoder. Measured on ten minutes of 4K HEVC: 114 fps against cuvid's 115, card traffic about 78 against 65 MB/s (about 4,060 when decoding on the processor), output the same size [AF-T9, AF-T10]
- The `<codec>_cuvid` decoders used until then pass on no HDR10 mastering display or light level, and label a DVD that names no color format `gbr`. When such a disc names one later, ffmpeg sees the format change, can't convert it on the card and stops (Dexter S05E01, after 18 frames). Compared over three minutes of H.264 (1080p, 1080i, 480i) and MPEG-2 (480p, 480i both field orders) and short VP8, VP9 and AV1 clips, every decoded picture was identical. VC-1 has not been tested: no file at hand
- `-filter:v scale_cuda=format=yuv420p` (non-burn path uses p010le; burn path uses yuv420p — overlay_cuda requires yuv420p input)
- `-c:v hevc_nvenc` (hardware encode — primary target)
- `-profile:v main10` (replaces `-highbitdepth`; faster at 286fps vs 278fps on h264 1080p). Enough for 10-bit output without a burn; with one, `-highbitdepth 1` is added (see Subtitles)

*Note: `-colorspace:v bt709` is omitted when encoding HEVC — it breaks the CUDA pipeline.*

### Output Codec — OPEN ITEMS

- Default: HEVC (H.265) Main 10 via hevc_nvenc
- Optional: H.264 via h264_nvenc (secondary)

### Confirmed Optimal Encode Settings — Nvidia (Pixel-Level Tested)

- `-preset p5`
- `-cq 19` (constant quality; cq16/17 indistinguishable from cq19)
- `-spatial-aq 1` (spatial adaptive quantisation)
- `-aq-strength 10` (sweet spot for detail retention)
- `-profile:v main10` (10-bit output; a burned subtitle also needs `-highbitdepth 1`)

*~36% sharpness loss vs source is the RTX 3060 NVENC hardware ceiling. No flag combination improves it further at acceptable FPS.*

### HDR Passthrough (4K) — OPEN ITEMS

- HDR10: the color format is passed with `-color_primaries`, `-color_trc`, `-colorspace`. The mastering display and light level need no options: the decoder reads them and the encoder writes them. On NVIDIA that takes ffmpeg 8.0 or newer (February 2025 in its development builds) and HEVC output; with an older one the file transcodes without them. Intel's decoder and encoder do the same by ffmpeg's source, not tested [AF-T9]
- `-master_display` and `-max_cll` were removed 2026-12-16: ffmpeg has no such options, so a file they were added to failed to transcode
- HDR10+: dynamic metadata — shelved. Detected at probe time and flagged with solid blue cell highlight (#3498DB) in the Track Info column so files with HDR10+ data can be identified when implementation is revisited.
- Dolby Vision: NVENC cannot preserve RPU — stream copy only. Detected via `side_data_list` DOVI configuration record. OutputFormat locked to copy (DoVi), hwaccel/nvenc bypassed. Track Info cell highlighted amber (#FFE08A) with black text.

### Deinterlace / Telecine

- ffprobe reads `field_order`; sets `IsInterlaced` on TranscodeVideoTrack for tt/bb/tb/bt values
- CommandBuilder adds `yadif_cuda=mode=1` to filter chain when `IsInterlaced` is true; correctly chains with `scale_cuda=format=p010le` when both needed: `yadif_cuda=mode=1,scale_cuda=format=p010le`
- Track Info cell highlighted purple (#9B59B6) when interlaced; amber (#FFE08A) for DoVi; blue (#3498DB) for HDR10+. Cell-only highlight — does not affect dropdown controls.
- Notice column added dynamically when any interlaced track is detected; removed automatically when switching to a non-interlaced file
- Tooltip on Track Info cell shows full text when truncated

## Audio Pipeline

### Per-Track Decision Model — COMPLETED

- AAC → Copy
- AC3 → Copy
- EAC3 → Copy or re-encode at different bitrate (user choice)
- DTS-HD / TrueHD / Atmos → Encode to EAC3/AC3/AAC at user-selected bitrate
- PCM / FLAC → Encode to EAC3/AC3/AAC at user-selected bitrate

### NOTE: Lossless as Encode Source

A lossless track must be used as the source when encoding to lossy, even when an existing lossy track is present. Lossy-to-lossy re-encoding compounds quality loss and must be avoided. When both a lossless copy and a derived lossy track are wanted in the output, use the + expander sub-row on the lossless track. Parent and sub-rows act independently — unchecking the parent does not affect sub-rows, allowing the lossless to be excluded while keeping only the derived lossy track.

### Audio Track Controls

- Phase 1 — `IsSelected` checkbox per audio track (default true, opposite of remux). Lossless tracks (TrueHD, DTS-HD MA, FLAC, PCM) get + expander for derived lossy sub-rows. Multiple sub-rows allowed per parent. Parent row Format and BitRate locked to Keep (copy only) when sub-rows exist. Parent and sub-rows act independently. Sub-rows default to eac3/640k. Output order: lossless first, then derived lossy in order added. Validation blocks save/view when no tracks selected.
- Phase 2 — Width dropdown enabled (Keep, 5.1, Stereo). Stereo auto-applies `-af aresample=matrix_encoding=dplii`. Width options capped at source channel count — no upmixing. BitRate dropdown dynamic per Width: Stereo capped at 640, 5.1 and above up to 1536. Bitrate ceiling enforced on lossy sources. 768 removed as non-standard. Cascade resets: Width change resets BitRate if now out of range; Format change to Keep resets both.
- BitRate options: 1536, 1024, 640, 448, 384, 320, 256, 192. (768 removed — non-standard)
- Archiving strategy: keep remuxed version as archive master (not raw rip, not transcode). Preferred output audio: lossless source encoded to eac3 for maximum Plex compatibility. DTS vs eac3 distinction is largely folklore at equivalent bitrates — eac3 wins on device compatibility.
- Derived lossy sub-rows are saved in the settings record (each after its lossless parent) and rebuilt from it on load.

## Subtitles

- Default: copy selected subtitle tracks
- The burned subtitle track is saved in the settings record (by stream number) and restored from it on load
- The cancel message reads "Job cancelled.", and adds "Waiting for folder moves to complete…" only when a folder's move is queued or under way (2026-12-16; before that it said so whenever auto-move was on) [AG-T4]
- PGS/VOBSUB confirmed working filter chain (GPU overlay): `[0:v]scale_cuda=format=yuv420p[main];[0:s:0]fps=24000/1001,format=yuva420p,tpad=stop=-1:stop_mode=clone,hwupload[sub];[main][sub]overlay_cuda=ts_sync_mode=nearest:shortest=1[vout]`
- The film and the subtitle share one connection to the card (2026-12-16): `-init_hw_device cuda=card -filter_hw_device card -hwaccel_device card` before the input, and `hwupload` in place of `hwupload_cuda`, which opens a connection of its own. With two, nothing keeps them in order: the next subtitle can overwrite the current one before it is drawn, and the two flicker back and forth (the jumping subtitles of April 2026, which came and went with timing). Measured over two minutes of Cloudy with a Chance of Meatballs 2: 120 to 215 flashes before in every variant tried, 14 with May's own command, none after, each of the 84 subtitle changes in its place, and two runs gave the same picture in every frame. `hwupload` needs the named connection: without it ffmpeg has none yet when it sets up the filters [AF-T11]
- The output ends with the film (2026-12-16): `tpad` holds the last subtitle frame so the subtitle side never ends first, and `shortest=1` stops at the film's last frame. Before that a Blu-ray burn never finished: a PGS subtitle names no end, ffmpeg gives the last one an end about 50 days on, and `fps` fills the time with frames (Cloudy with a Chance of Meatballs 2: two overnight runs of over 9 hours). A DVD burn ran about 2 seconds over. `shortest=1` alone dropped 2 frames when the subtitles ended early [AF-T11]
- The `fps=` filter on the subtitle branch is critical — sub2video emits at its own frame rate; matching fps to the main video corrects ~1.5s caption timing lag
- overlay_cuda does not support p010le input, so the picture is 8-bit through a burn; `-highbitdepth 1` has the encoder write 10-bit (2026-12-16; `-profile main10` alone was thought to and didn't). An HDR source still passes through 8-bit, so some banding is possible; drawing the subtitle in 10-bit on the processor was considered and left (Andy) [AF-T11]
- An interlaced source gets `yadif_cuda=mode=1,` before `scale_cuda` on the burn path too (2026-12-15) [AF-T5]
- NPP not required; scale_npp deprecated. CommandBuilder.cs updated to confirmed chain; outSubIdx fix in place
- Green bar (cause found 2026-12-16): scale_cuda keeps its frames in buffers rounded up to 32 both ways. When overlay_cuda has to copy a frame before drawing on it, the copy takes the buffer's size, and the added part is green: 8 lines under 1080, 16 under 720p and 4K, 16 columns beside a DVD's 720. Whether it copies the first frame, which sets the file's size, depends on whether the next subtitle frame has come yet, so it can't be foreseen (the 4K HDR test burn had no bar) [AF-T5, AF-T8, AF-T12]
- Fix: `-bsf:v hevc_metadata=crop_right=N:crop_bottom=N` (`h264_metadata` for H.264 output), from the source's width and height. Metadata only, no re-encode. It replaces the crop the encoder wrote, so it doesn't cut into a picture with no bar: NVENC stores HEVC in multiples of 32 either way (checked on 4K, 1080p and DVD files without a bar: same pictures before and after). H.264 is stored in multiples of 16, so it is trimmed only where the multiple of 16 is the multiple of 32 too, as at 1080 (`CommandBuilder.BurnCrop`). Until then only the height was trimmed, worked out from 16, and only for HEVC
- QSV has no burn path, so none of this applies to it
- `-s12m_tc 0` on every NVIDIA HEVC transcode (2026-12-16) leaves out the source's timecodes. A workaround for an ffmpeg fault: hevc_nvenc writes them in a form hevc_metadata can't read, so a burn into a film that has them on every frame (Cloudy with a Chance of Meatballs 2) failed on every frame. The cuvid decoders never passed them on, so nothing is lost against earlier transcodes. Still needed on ffmpeg 9.1 (2026-12-17): without it a one-minute burn of that film had an error on every frame and an empty output (797 bytes), and ffmpeg still exited with 0 [AF-T11]
- `-profile main10` ambiguity warning from ffmpeg — use `-profile:v main10` (fix pending in CommandBuilder.cs)
- Text-based (SRT/ASS): can't be burned. ffmpeg's filter chain takes picture subtitles only, so it would draw nothing and give no error. Their Burn box is greyed out, with a tooltip saying why (2026-12-15); before that the burned track was lost from the output. A saved burn of a text track is ignored and the track kept [AF-T5]

## Intel GPU / QSV Support — OPEN ITEMS

- CommandBuilder branches on `AppSettings.GpuVendor` ("NVIDIA" or "Intel")
- Intel QSV pipeline: `-hwaccel qsv -hwaccel_output_format qsv`
- Hardware decoders: `_qsv` variants (h264_qsv, hevc_qsv, mpeg2_qsv, etc.)
- Hardware encoders: hevc_qsv / h264_qsv
- `-highbitdepth` flag is NVENC-only and is omitted from the QSV path
- For 8-bit→10-bit conversion and deinterlace, vpp_qsv is used (not scale_qsv — see QSV filter notes below)
- Default QSV quality flags: `-global_quality 23 -scenario 3 -mbbrc 1 -rdo 1 -adaptive_i 1 -adaptive_b 1`
- All confirmed valid for both hevc_qsv and h264_qsv
- `-look_ahead` is h264_qsv only
- `-look_ahead_depth` requires `-extbrc 1` for hevc_qsv
- `-global_quality` activates ICQ mode and requires `-preset` to be set
- QSV 8-bit→10-bit conversion and deinterlace use vpp_qsv (the oneVPL Video Processing Pipeline filter), not scale_qsv
- scale_qsv has no range control and expands limited-range (16–235) pixel values to full range during yuv420p→p010le conversion, washing out blacks
- vpp_qsv provides documented `out_range=tv` support which preserves limited-range values correctly
- Filter used: `-filter:v vpp_qsv=format=p010le:out_range=tv:scale_mode=hq`
- `scale_mode=hq` is required — the default auto mode resolves to low_power, producing visibly softer output
- Deinterlace is combined in the same filter pass via `deinterlace=2` when the source is interlaced
- Pixel-level analysis confirmed 1.14/255 average difference in dark areas vs source, with true black preserved — the remaining visual difference when comparing in mpv is a player rendering artifact between MPEG-2 and HEVC color paths, not an encode problem

## Tabbed Preferences

- User Preferences window has six tabs: Tool Paths, Rip, Remux, Encode, File Management, Logging. MKVMerge Defaults was removed from Remux (2026-12-15): no command ever used it [AF-T3]
- Encode tab shows vendor-specific panels (PnlNvidia / PnlIntel) that swap dynamically when GPU Vendor is changed; each vendor has its own preset combo and quality flags field
- Logging tab groups verbose logging settings into two sub-sections under Write Log Files — Remux (mkvmerge Verbose Logging) and Transcode (ffmpeg Verbose Logging + ffmpeg Log Level dropdown) — each gated by the master Write Log Files toggle
- ThemeResources.xaml adds full TabControl and TabItem ControlTemplate overrides matching the flat Aero2 theme

## Tool Paths

Andy, 2026-12-15 (`ToolPaths.cs`). Nothing is checked at start-up. Each mode asks for its own tools when a folder is set or its work starts. [Z-T1..Z-T9]

| Tool | Rip | Remux | Transcode |
| --- | --- | --- | --- |
| MakeMKV | Required | | |
| mkvmerge | Required (a Blu-ray's chapter check) | Required | |
| ffprobe | | Required | Required |
| ffmpeg | | | Required |
| Subtitle Edit | | Optional (one button) | |

- **When:** Remux and Transcode check when an Input folder is chosen and again at Run; Rip checks for both its tools when a Backup or Output folder is chosen, and again at Backup (mkvmerge only for a Blu-ray) and Rip Disc, in case one has gone since. The check is up front so that no box interrupts work under way
- **Search:** a missing tool is looked for before anything is asked (`ToolPaths.Search`): Windows' `where` (PATH), then the folder its installer uses, `MakeMKV`, `MKVToolNix` or `Subtitle Edit` under Program Files or Program Files (x86). With no path set, what is found is saved and used without a box. A path to a file that isn't there is never replaced unasked: a box gives both paths, with Cancel, Open Preferences and OK (use the one found)
- **Where buttons:** the same search, for all five tools. When nothing is found a box says so and the path box keeps what it has
- **The box when nothing is found:** one box lists what is missing ("no path set", or "not found at <path>": a path to a file that isn't there counts as missing), with Cancel and Open Preferences. It comes back after Preferences until everything is there. Cancel stops what was asked for: the folder isn't loaded and its box goes back to the folder it showed
- **Preferences:** OK always saves. Each path has a line saying which modes need it
- **Optional tool:** without Subtitle Edit its button is greyed, with a tooltip saying why
- MKVPropEdit's and MPV's paths are gone: mkvpropedit was never run, and the play window took MPV's place. An old settings.json's entries are ignored
- Nothing else needs a path: Java is found as below, and robocopy and PowerShell (DVD backups are mounted with it) come with Windows

## The Play Window

Andy, 2026-12-15 (`PlayWindow.xaml`), in MPV's place. Remux's Play button plays the selected file on the VLC that ships with the app, to hear and see its tracks before ticking them. [AE-T1..AE-T4]

- **Controls:** play/pause, a seek bar (a click seeks at once, a drag when it is let go), volume, and Audio and Subtitles lists with every track in the file, numbered in the file's order under VLC's names for them. Subtitle files lying beside the video are left out. Space plays and pauses, Left and Right skip 10 seconds, Esc closes
- **One window:** Play on another file reuses it. It stays open beside the main window. While a file is open in it Windows won't let the file be renamed or moved; closing the window lets it go, and closing the app closes it first
- **VLC starts the same way whoever needs it first** (`VlcStart`): the Blu-ray log, Java and VLC's folder are set before the play window's or Rip's first use, since VLC's Blu-ray library takes its settings when it loads
- VLC is stopped on a worker thread, as in `DiscPlayer`, and the window asks VLC how things stand four times a second instead of following its events

## The DVD Plugin and Licenses

Andy, 2026-12-15. VideoLAN's LibVLC package has no DVD plugin (it is GPL), so the app brings its own `libdvdnav_plugin.dll`. [AD-T1, AD-T2]

- **Our own build:** made by `tools/dvd_plugin/build.sh` from VLC 3.0.24's source, with libdvdnav 6.1.1, libdvdread 6.1.3 and VLC's fixes to them, without libdvdcss. The backups are already decrypted by MakeMKV. The one before it, from a VLC install, had libdvdcss built in. libdvdread still looks for a `libdvdcss-2.dll` on the PC, as it does everywhere, and carries on without one
- **One plugin:** VLC's other DVD plugin (`libdvdread_plugin.dll`) was only its fallback, and plays no menus, so it is gone
- **A new VLC package** needs the plugin built again: set `VLC_VERSION` in `build.sh` to match, and its library versions to that VLC's (`contrib/src/dvdread` and `dvdnav`)
- **Licenses:** `licenses\` beside the exe has the texts and what each covers. The app's code is MIT; the release as a whole goes out under the GPL because of the plugin. The GPL wants the plugin's source offered wherever the plugin is, so `dvd_plugin_source.tar.gz` (written by `build.sh`) is attached to each release

## Java for Blu-ray Menus

Andy, 2026-12-15 (`Ripping/Player/JavaRuntime.cs`). Some Blu-rays write their menus in Java. [AC-T1..AC-T3]

- **Finding it:** VLC (libbluray) uses `JAVA_HOME`. Adoptium's installer adds Java to PATH by default but sets `JAVA_HOME` only when asked, so with no `JAVA_HOME` the app looks for `java` on PATH before VLC starts and gives VLC that install (its folder holds `bin\server\jvm.dll`), for that run of the app only. A `JAVA_HOME` already set is left alone
- **Not found:** libbluray's log has "BD-J check: Failed to load JVM library", and only for a disc that needs Java (measured on six discs). A box then says the disc plays without its menus, with Get Java (adoptium.net) and OK. It comes up every time such a disc is loaded until Java is there
- **Java installed while the app is open** is seen after a restart: a program gets its PATH and `JAVA_HOME` when it starts
- `CrtEnvironment` sets the variables VLC's plugins read, which must be in their C runtime (msvcrt) before LibVLC is made

## Click Selection in Text Boxes

Andy, 2026-12-15 (`TextBoxClicks.cs`, registered once in `App.xaml.cs` for every TextBox). [AA-T1]

- Two clicks select the word (WPF's own). Three select the whole line; four or more keep it selected
- The line runs from one line break to the next, not just the row clicked on, so a wrapped command in the Run, Show Output or View Command window is selected whole. In a one-line box it is everything in the box
- WPF acts on a third click only in a RichTextBox, and the app's boxes are all plain text

## Test Mode

- Test Mode checkbox in the Run Transcode toolbar
- Only enabled in transcode mode when "Show individual files" is checked and exactly one file is selected
- Encodes 5 minutes of output starting at the 10-minute mark using output-side seek (`-ss 00:10:00 -t 00:05:00` placed after the input file path)
- Output file is renamed with a `[test-qsv]` or `[test-nvenc]` moniker (e.g. `Beetlejuice (1998)-480p [test-qsv].mkv`) and written to the normal output folder
- If the user checks a second file while test mode is on, a warning is shown and test mode is cleared

## Rip Mode — Title Contents

- The info run records, for each title, the other titles it plays in full; the title's tooltip shows them ("Contains titles 2+3+4") and info.log lists them. A recorded fact, not a play-all verdict (2026-11-27). The TV pick rule reads it
- Blu-ray: every clip of the other title's own playlist is among this title's playlist's clips
- DVD (2026-11-30): every playing cell of the other title (by VOB id and cell id, in the same title set) is among this title's cells, read from the title set's VTS_xx_0.IFO with the title table. A playing cell has more than 0 seconds of playback; the 0-second cell that ends most program chains is that chain's own menu jump or still and is left out (Andy, measured on SB30NNW1). MakeMKV's segment field can't be used: on a DVD it numbers each title's segments from 1 [I-T6]

## Rip Mode — Find First

- Naming waits for Find (2026-11-27). Until the disc is matched, the title list is locked (Name and Type don't edit, Apply is off) and a line above it says to Find the disc first. The disc name box, Find and Multiple Titles stay usable; a Multiple Titles disc doesn't wait, since each main title is matched in its own row
- Find searches the first active lookup source's movies and TV shows together (TMDB `search/multi`, TheTVDB `search`; people and other kinds dropped); each result is marked Movie or TV. See Rip Mode — Lookup Sources. The list ends with "No match: name it as a Movie / TV show", which then asks Movie or TV show; the titles are then named from the typed name with no year or id. The list opens even when the source finds nothing, for that line
- The record keeps `Kind` (`Movie` / `Tv`) beside the match. A record saved before this with a match reads as a movie (Find searched movies only then); one with names but no match waits for Find
- The match records its source (2026-12-08, ripping item 7 part 1): disc.json holds it as `Match` (`Source` `Tmdb` or `Tvdb`, `Id`, `Title`, `Year`), on the disc and on a Multiple Titles disc's main titles; the folder tag follows the source (`{tmdb-N}` / `{tvdb-N}`). `SchemaVersion` 2. A schema 1 record (`Tmdb`) is converted as it is read, marked TMDB, and written in the new shape at its next save (Andy: converted, not dropped). naming.log's disc line names the source; with no match it reads "no match" [N-T1..N-T3]. Part 2 adds `TmdbId` (a TheTVDB movie's TMDB id) and `Read` (when the source was asked) to the match; a match saved before has no `Read`
- Typing in the disc's name drops the match and the Movie/TV choice, so naming locks until Find again
- Picking a TV show also reads every season's episodes from the source it was picked from, Specials (season 0) included; they are saved in disc.json with the match, so naming works offline, and Find again refreshes them. If they can't be read the show isn't matched
- A TV disc then asks which season it holds (Andy, 2026-11-30): the show's seasons from its source, Specials (Season 00) last for a bonus disc; with No match as a TV show the season number is typed, 0 for Specials. Cancel takes nothing from that Find. The season is saved in disc.json (`Season`) and shown on the match line ("..., Season 1"); typing in the disc name drops it with the match. A TV disc saved before this takes its season from its named episodes, or waits for Find again when it has none [I-T2, I-T4, I-T5]

## Rip Mode — Lookup Sources

Ripping item 7 part 2 (Andy, 2026-12-08). Find's sources are TMDB (`Tmdb.cs`) and TheTVDB (`Tvdb.cs`), behind `Lookup.cs`. [Q-T1..Q-T11]

- **Preferences → Rip → Lookup sources:** one row per source: its Active box, name, key, and a button; Up/Down, left of the list, move the highlighted row and grey out at the ends (Andy, 2026-12-08). With no key, the row's key cell is a box to paste into and the button is Set (Enter in the box too): Set asks the site whether it accepts the key (TMDB's `authentication` check, a TheTVDB login) and keeps it only if it does, saying so in a popup. With a key, the cell shows it like a card number, `•••• •••• •••• ` and the last four characters, and the button is Remove, which clears the key and unticks the source. Only Set changes a key: text left in a row's box without it isn't saved [Q-T2]. A source's Active box is greyed until it has a key. The highlighted row's hint (where to get its key) is under the list. Saved in settings.json as `LookupSources` (Source by name, Active, Key), the order being the search order; every source is always listed once. Cancel undoes it. A settings.json from before (`TmdbReadAccessToken`) is converted as it is read: the token becomes the TMDB row, ticked when it had one
- **Find** searches the first active source. Its list's title names the source ("Find: Looney Tunes (TheTVDB)"); while another source is active the list offers "Search <next source>" beside the No match line, which searches that one and opens its list. A Multiple Titles row searches movies only, with the same "Search <next>" line (its list opens empty only to offer it). With no active source Find says to set one up in Preferences → Rip
- **The match's source first** (Andy, 2026-12-09): a disc, or Multiple Titles row, already matched searches its match's source first, then the other active sources in Preferences' order. When that source is turned off, a box says "<name> was matched on <source>, which is turned off in Preferences → Rip. Find will search <first active source> instead.", and Find searches in Preferences' order. A disc with no match, or No match, follows Preferences' order [R-T7]
- **Both sources, movies and shows.** A show's episodes come from the source it was picked from. Folder tags follow the kind: a show's folder takes its source's id (`{tmdb-N}` or `{tvdb-N}`); a movie's takes a TMDB id only — a TheTVDB movie takes the TMDB id from its TheTVDB record (the search result's remote ids), and with none has no tag (Andy, 2026-12-08)
- **TheTVDB:** v4 API. Login with the user's key gives a token kept in memory for the app session, fetched again once if refused. Search drops everything but series and movies. Episodes in aired order (`episodes/default`), 500 a page, followed to the end. Names, plots and episode titles are taken in English (the search's `eng` translation, the `/eng` episode list): without it a show comes back in its own language (SPY x FAMILY's episodes in Japanese, measured 2026-12-08). DVD order is part 4
- **The match line** names the source and when it was read: "Matched: Looney Tunes (1929) (TV show, TheTVDB), Season 1939, read 2026-12-08"; a match saved before the date was recorded reads "read: unknown". On a Multiple Titles disc: "Matched: Title (Year) (TMDB), read ..."
- **More information** (Andy, 2026-12-17): a link to the user guide's Lookup Keys page (`WebLink.LookupKeys`) at the end of the Preferences hint, and under the message when no source is set up or a site refuses the key. Other failures (offline, no answer) have none, since the page can't help there. `MessageDialog.Show` takes the link's address as an option. [AJ-T1, AJ-T2]
- **Keeping the data:** TMDB's API terms forbid keeping its data longer than 6 months. The user manages it (Andy, 2026-12-08): the Preferences hint, the README (and the Rip pages of the user guide when written, Step 6) say the data in each disc's record must be deleted, or refreshed with Find, within 6 months; the match line's read date shows its age
- **Attribution** (both sites' terms): Help → About shows the app's name, then TMDB's logo (smaller than the name; `Themes\Logos.xaml`, drawn from TMDB's "Alt short (blue)" SVG, kept as `Resources\tmdb_alt_short_blue.svg`) with the required notice "This program uses TMDB and the TMDB APIs but is not endorsed, certified, or otherwise approved by TMDB.", then "Metadata provided by TheTVDB: TheTVDB.com" with the link. Find's list shows its source's credit under the list. The logo links to themoviedb.org

## Rip Mode — Discs That Span Multiple Seasons

Ripping item 7 part 3 (Andy, 2026-12-08/09). For shows whose discs hold episodes from more than one season, such as Looney Tunes' year-seasons grouped by character. [R-T1..R-T6]

- **Find's box:** above Cancel and Pick in the disc's Find list, "This series has episodes from more than one season on a single disc". It follows the selected line: enabled only on a TV show, greyed on a movie, the "Search <next>" line and the No match line (a No match show has no id to list it by); ticked when the selected show is on the list. Its answer takes effect on Pick: ticked puts the show on the list, unticked takes it off; Cancel changes nothing. A Multiple Titles row's list (movies only) has no box (Andy, 2026-12-09)
- **Preferences → Rip → Discs that span multiple seasons:** the listed shows, "Looney Tunes (1929), TheTVDB", each with Remove; "No shows listed." when empty. Shows are added only from Find. Saved in settings.json as `MultiSeasonShows` (Source, Id, Title, Year); keyed by source and id. OK saves, Cancel undoes
- **A disc that spans seasons:** Find asks no season; the record keeps `SpansSeasons` (no `Season`), so a later change to the list doesn't change a disc already named. An Episode row offers every season's episodes (Specials stay on Special rows); Apply's one-season check doesn't apply. Each episode rips into its own season's folder (`Show (Year) {tvdb-N}\Season 1939\`), extras into the show's folder itself ("if they are truly extras, the show level", Andy). The match line, status line and naming.log say "more than one season" in place of the season. Typing a new disc name drops it with the match
- **TheTVDB's DVD order** (part 4, Andy 2026-12-09): on a disc that spans seasons, matched on TheTVDB, Find also reads the show's DVD order (`/episodes/dvd/eng`, joined to aired order by episode id; its season 0 is no disc and is left out), saved as `DvdOrder` (disc, position, aired season and episode). No disc is asked: once any row holds a cartoon on one of its discs, every other Episode row offers only that disc's cartoons in disc order, a Special row that disc's specials; each narrowed list ends with "Show every season" for a cartoon the DVD order left out. A row is narrowed only by the other rows, so clearing the rows that set the disc brings the full list back. Apply saves the disc as `DvdDisc`; the status line and naming.log say "DVD order on N discs" and "DVD disc N". A show with no DVD order keeps the full list (about 1,076 regular episodes for Looney Tunes) [S-T1..S-T5]
- **DVD seasons on any TheTVDB show** (Andy, 2026-12-09): Find reads the DVD order for every TheTVDB show that has one (saved in `DvdOrder`). On a disc that doesn't span seasons, the season box lists the DVD seasons, "DVD Season 1 (aired seasons 1-2)", with the aired Specials last; the record keeps `SeasonIsDvd`. Episode rows offer that DVD season's episodes in DVD order, each named and filed by its aired season and number (a Futurama DVD 1 disc rips into Season 01 and Season 02); Special rows offer every special as before. Apply refuses an episode not in the DVD season ("This disc is set to DVD Season N, but these episodes are not"). Extras rip into the folder numbered like the DVD season (DVD Season 3 -> Season 03). The match line, status and naming.log say "DVD Season N". A show TheTVDB has no DVD order for, and any TMDB show, keeps aired seasons [S-T6, S-T7]

## Rip Mode — Clearing a Title

Plan item 12 (Andy, 2026-12-09). [T-T1..T-T4]

- **The blank line:** every Type list starts with a blank line (`TitleType.None`). Picking it empties the row's type, name and (Multiple Titles) match, so the row looks as it did before a type was chosen. On a row never saved nothing is left to save. On a saved title (`NamingRow.Cleared`) Apply clears it like a misfit: the confirm says "Names cleared, not ripped until named again: title N" (button Clear when nothing else is saved), naming.log "title N name cleared (was ...)", and Rip Disc no longer rips it. A null pushed by the dropdown itself (its list changed with the disc's kind) only empties the type, as before (MisfitNames)
- **A ripped title cleared:** its file is left on disk; the record drops FileName, FileBytes and RipError, so the row is no longer green, and naming.log adds "file left on disk: <path>". The same applies to misfit names Apply clears
- **A type with no name:** any row with a type and an empty Name (not a main title named from the disc) is refused at Apply: "Title X with Type Episode has no name. Either enter a name or clear the type." Emptying a saved name counts as a change (Apply enabled) but never clears it; only the blank line does

## Rip Mode — Player Start-up and Skips

Blu-ray only unless stated. Group O and P, 2026-12-08 (Andy). Every line below is in player.log.

- **Starting** (both disc types): Load Disc turns the row to Starting at the click (drawn before the player opens, since the first load of Java can hold the window), then Active once VLC lists the disc's titles. The button reads Stop while Starting; Stop then also cancels a Load Disc still on its way to the player [O-T1, O-T2]. A later load is fast because Windows keeps Java's files cached; the slow one returns after a restart
- **M and S keys:** in the player, M asks the disc for its top menu (VLC title 0, libbluray's menu call) and S skips the playing Blu-ray playlist to 1 s before its end. Not mentioned to users (Andy). A Debug build always takes them; a Release build only when started with `--player-keys` (at the end of a shortcut's Target), otherwise they do nothing [P-T1, AB-T1..AB-T3]
- **Start-up asking:** at each playlist start the player asks for the top menu until the disc takes the call. An Enter no longer ends it (Drunken Master's language Enter did, so its 6-minute trailer reel played): after an Enter it goes on only while non-content plays (time search blocked in the .mpls), and ends at the first content playlist (where a pick lands) or an accepted call [P-T2, P-T3] It also ends when a playlist is seen to loop, i.e. the menu is reached (Andy, 2026-12-20: MARVEL_STUDIOS_THUNDERBOLTS_HD blocked every call, so the asking went on past its menu 00149 and a call sent as the first extra started was accepted, bouncing the disc back to the menu) [AN-T4]
- **Start-up skip, after an Enter:** a non-content playlist that blocks the menu call is skipped to 1 s before its end [P-T4, P-T5, P-T6]
- **Start-up skip, before the first Enter:** a non-content playlist that blocks the call and has no menu graphics (an IG stream in its .mpls, read by MplsReader: HDMV menus and screens asking for input, e.g. Picard's menus and Drunken Master's language screen) is skipped. If, after it played to its end ("End of title"), the disc does not move on to a different playlist (the same one selected again, or a seek, play mark or play item past 0 before any selection), it is a menu loop and is never skipped again. A Java menu has no menu graphics (Blues Brothers' 00020): it is skipped once (its intro is cut), then seen to loop [P-T10..P-T12]
- **Held pick** (Andy, 2026-12-20): after an Enter, the first playlist that allows time search is the pick, as before. A playlist that blocks time search is held as the pick when it is one of the disc record's titles that passed the info check (Load Disc hands the player that list), isn't the playlist the Enter was pressed on, hasn't been seen to loop and has no menu graphics; if several play, the longest is held. It is skipped at once with the push-back-watched skip below, and reported as the pick when the disc next plays a menu (the Enter playlist, one seen to loop, or one with menu graphics). A content playlist after it takes the pick instead. Found on MARVEL_STUDIOS_THUNDERBOLTS_HD, where 7 of 333 playlists allow time search and no extra does; no flag in a playlist tells an extra from an intro or menu clip on every disc (subtitles, time search and length were each measured to fail on one), the order does. Checked against all 29 Blu-ray picks in the logs: none changed [AN-T5, AN-T6]
- **After a pick comes back,** until the next Enter: a non-content playlist is skipped unless it is the playlist the last Enter was pressed on (the menu picked from), has menu graphics, or has been seen to loop (Blues Brothers' post-movie bumper 00012) [P-T7..P-T9]
- **Push back:** a disc's own program can move playback back after a skip (a lower play item on the same playlist: Blues Brothers' 00050). The skip is tried again, at most 2 tries, then the playlist plays (Andy: more would be pushing our luck). A playlist under 2 s is left to play. A bumper the disc restarts itself (Blues Brothers' 00055) reads as a loop and plays
- Measured on the three test Blu-rays: Blues Brothers Enter to movie 21 s (was 54 s), Drunken Master language Enter to menu 6 s (was ~7 min), Picard's 29 s of logos ~1 s

## Rip Mode — DVD Return to the Menu

Andy, 2026-12-18 (`Ripping/Player/DvdPicks.cs`). [AM-T1..AM-T6]

- A DVD title that starts after Enter is the pick. One second in, its length is read from VLC and it is jumped to 3 s before its end, so the disc's own end-of-title commands return to the menu it was picked from. It was 1 s until 2026-12-18: on the Looney Tunes discs every title ends with its copyright card and then about 2 s of pure black (measured from the ISO, 11 titles), and the 1 s jump landed in that black, where it was ignored or, on a title made of other titles, overshot into the next title stored on the disc (34 into 31). At 3 s every one of those returned by itself 1.8-2.1 s after the jump (Andy) [AM-T5, AM-T6]. About a second of the copyright card shows before the menu; Andy: fine as it is
- Backstop: a jump that works is back on the menu shortly after. Before the 3 s change, on the Looney Tunes Golden Collection discs a jump could be ignored (the title plays on from the start; not tied to a title) or, on a title made of other titles, land somewhere else (title 34, made of 29 + 30, jumped into title 31's cartoon while VLC reported title 34, chapter 2, 5:51). VLC's position can't be trusted there, so the jump is judged by its result (Andy, 2026-12-18): still on the title 5 s after the jump (the 3 s left and 2 s), the disc is sent to its menu (title 0, as the M key does), which returns to the menu the title was picked from. player.log gives where VLC says the title is, for reference. The pick is still recorded: the Played box comes up as usual. Seen only on the Looney Tunes discs; THE_CENTENNIAL plays correctly (Andy)
- Sending the jump again was built first and never took: 0 of 12 ignored jumps took on a second or third try, so it was dropped (Andy, 2026-12-18, AM-T2)

## Rip Mode — TV Naming

- A TV disc's Type list is Episode, Special and the extras types; Main title and Edition aren't offered
- An Episode or Special row's Name cell opens a list of the show's episodes (or Specials) as "s01e03 - Title", less those on other rows; typing narrows it, Up/Down move, Enter or a click picks. Text that isn't picked stays as typed and must read "s01e03 - Title"; Apply and Complete list such episodes as typed, not picked (a warning). With no match there is no list, so episodes are typed
- Files: `Show (Year) {tmdb-N}\Season 01\Show (Year) - s01e03 - Title.mkv`; specials in `Season 00`; three episode digits when the season has 100 or more on its source. A source's title is made file-safe as a movie's is (a colon becomes " -"); in an episode title "/" and "|" become " - ", and symbols such as ■ and ♥ are kept
- A disc holds one season, the one chosen on Find: Episode rows list only that season (none on a Specials disc; Specials aren't bound), and Apply refuses an episode outside it ("This disc is set to Season 1, but these episodes are not: ...") or one episode on two rows [I-T2]
- Extras go in the disc's season folder, Season 00 on a Specials disc; a disc of only specials and extras can be named [I-T3, I-T4]
- "Did you mean": at Apply, each typed episode with a suggestion is listed in a box like Remux's Title Case Corrections, ticked. The suggestion is the show's entry with the same season and number, or else the one in that season whose title matches ignoring case and punctuation; unticked lines are saved as typed
- On a TV disc, closing the Played box for an unnamed title opens its Name cell with the episode list (Type set to Episode if none). Nothing is chosen for it, since disc and source orders differ on some shows. The player gives up the keys until clicked
- Names that don't fit the disc's kind (a main title or edition on a TV disc, an episode or special on a movie disc, from before the kind was known) make Apply ask "Clear names" or Cancel; cleared titles are unnamed and won't rip
- Two episodes in one title (s01e01e02) isn't handled; such files are split by hand

## Rip Mode — Complete

- The button is **Rip Disc** (Andy, 2026-12-01; it read Complete before, and older entries here and in the plan say Complete). It rips the named titles, then marks the disc complete. Starting it clears the title list as Stop does; clicking the disc's row lists it again, locked, to watch the rip. A disc in the player reads **Active** on its row (was Playing)

- Complete stays disabled until the disc has names saved by Apply, and refuses a disc with none (2026-11-27)
- When target files already exist, an overwrite box comes first and lists them as Remux and Transcode's box does (FileListing: display names, at most 20), buttons Cancel and Continue, Cancel the default; then the Rip Disc confirm (Andy, 2026-12-01: two boxes, the overwrite first; one box holding both was too busy). Every overwrite question in Rip mode reads Continue (the older-backup-in-Completed box too), except Backup's boxes, which read Overwrite (2026-12-15) [L-T1..L-T3]
- Its confirm lists what has no match (the disc's name, or each main title on a Multiple Titles disc): those are named from the typed name with no year or id. A warning, not a block
- Each title rips into its own folder, `<Output>\Ripping\<DISC>\t<N>\`, emptied first, so the one `.mkv` that appears there is that title's whatever else is ripping. It is renamed to its Plex name and moved into its movie folder, and the title's folder is deleted; a rejected or cancelled title's folder is deleted with whatever is in it. `Ripping\` is in the global exclusion list and is removed once empty
- The backup is opened once and its titles are then saved one after another (Andy, 2026-12-15), each checked and moved before the next. One `makemkvcon` run per title opened the whole backup again every time, about half a minute a title on a DVD ("Decrypting data"). The app starts `makemkvcon guiserver`, the mode MakeMKV's own window uses, and sends it commands through shared memory (MakeMkvLink the connection, MakeMkvSession the commands). MakeMKV doesn't document this; the code is our own, following two open projects, makemkvcon-guiserver (MIT) and MakeMKVKit (Apache-2.0), with no MakeMKV code in it. Measured in the test program with MakeMKV 2.1.0: three titles of a DVD in 42.9 s against 115.7 s, same sizes; a Blu-ray folder opens in 2 s; two discs at once don't disturb each other [V-T1, V-T2]
- Each ripped file's size is checked against the title's size on the disc, and a title out of range is rejected: 0.95-1.00 on a DVD, 0.85-1.10 on a Blu-ray title of a minute or longer. A shorter Blu-ray title is only logged. The Blu-ray range is from 26 titles of five discs, measured 0.914-1.068 (clips under a minute: 0.05-0.86); Andy, 2026-12-15: adjust it if a good rip falls outside (`BluRaySizeRange` in MakeMkvRip.cs) [W-T1]
- When that connection can't be made, rip.log says why and each title gets a `makemkvcon mkv` run of its own, as before 2026-12-15. If MakeMKV ends part way through a disc, the title it was saving is rejected and the rest rip that way [V-T3]
- The disc row reads "(1/5) opening" while the backup is opened, then "(2/5) ripping 40%" for each title. With one run per title every title shows "opening" first, with no percentage until MakeMKV starts saving (its PRGT 5024 line, the same on DVD and Blu-ray) (2026-11-28)
- A disc rips its titles one at a time, in title order (2026-12-01: ripping them side by side was measured and not wanted; the setting and RipMonitor's rip_perf.csv are gone). Preferences → Rip → *Discs ripped at once* (default 1) sets how many discs' Complete rip together. A Complete over that limit reads Queued on its row, its titles locked, and starts by itself when a disc ahead of it finishes, in the order Complete was clicked; the row's Cancel takes it out of line with nothing ripped (the status line says so). A changed limit applies to discs not yet started; raising it in Preferences starts queued discs at once (RipQueue) [J-T1..J-T4]
- A disc row keeps how its last job ended until the disc is next used (Load Disc, a new job), instead of going back to Ready: "Taken out of queue", "Cancelled" (an info run), "Cancelled: 1 of 2 ripped", "Complete: 2 of 2 ripped" (a disc whose ISO stays in ISO\; a moved disc leaves the list, after its row has read "Moving ISO to Completed" for at least 5 seconds, since on a fast drive the move is instant and the disc would just vanish - Andy, 2026-12-01 [J-T9]). The row is where you look; the status line is too far from the list to be noticed (Andy, 2026-12-01) [J-T3, J-T6]
- Complete's end shows no message box (Andy, 2026-12-01). Finished or cancelled: the row and the status line say so (finished: "<DISC> complete, 2 titles ripped. ISO was moved to Completed.") (`ShowCompleteMessages` in RipView brings those two boxes back, set in code only, for looking into an odd run). A failure - titles rejected, the rip stopped by an error, the ISO not moved or the record not saved when marking complete - turns the disc row red with the reason in Status and a link at the right of the cell: **View log** with Write Log Files on, opening the disc's log folder (`<Backup>\Logs\<DISC>\`) as Remux's View Log opens its run's folder; **Show Output** with it off, opening the disc's output window (group M, 2026-12-04; was: View log opened the one log file). The reason is also the last line of the disc's output and of the job's log. The same applies to every red disc row (info run, player). [J-T6, J-T7, M-T3, M-T3b]
- Disc list columns: Disc | Status | button. Status takes the width the others leave, so the button sits at the list's right edge; the drive list's Disc does the same (ListFill). The Tracks column (VLC's title count) is gone (Andy, 2026-12-01: more confusing than helpful) [J-T5]

- A title that failed the info run's check (chapter or runtime mismatch, or one that couldn't be checked) has an amber # cell with a dark number from the start, since Rip Disc refuses it; the reason stays in the row's tooltip. Ripped (green) and rip failed (red) come first (Andy, 2026-12-20; on both Thunderbolts discs the one failing title is a 2:01 main-menu loop) [AN-T2]
- Blu-ray chapter check: a playlist mkvmerge reads cleanly (no errors in its JSON, read as a playlist) but gives no playlist_chapters for has 0 chapters, so MakeMKV's 1 passes as its extra end chapter. Measured with mkvmerge v97.0 on MARVEL_STUDIOS_THUNDERBOLTS's 01129.mpls, a 1 s clip, which had stopped the whole info step. A read with errors still fails, with mkvmerge's own error text from its JSON (2026-12-20) [AN-T1]
- Load Disc reads the disc's disc.json again before listing its titles, so a change made outside the app since the Backup folder loaded is shown, the way Remux and Transcode read a file's settings each time it is selected. Not while a job runs on the disc: the job saves its own copy (2026-11-28)
- A backup is one makemkvcon run on its own drive, `-r --noscan backup --decrypt ... disc:N <iso>` (Andy, 2026-12-18). `backup` takes only `disc:N` (MakeMKV 2.1.0 refuses `dev:`), so N, MakeMKV's index for the drive letter, comes from a drive map (`MakeMkv`, drive map): read in the background with `--noscan` when Rip mode first sees the drives (at app start, or once a Rip folder's tool check finds MakeMKV) and again when a drive is added or removed, not when a disc goes in or out. Only Backup waits for it, and only while it is being read; a read that failed is said on the drive's row at Backup and read again there. `--noscan` keeps MakeMKV from reading the disc in every drive, which every makemkvcon start does without it (measured) and which is thought to have kept a second drive from starting while the first backed up. Before this each backup ran `info disc:9999` itself, scanning every drive [AL-T1..AL-T4]
- Every command-line MakeMKV run (info, backup, the drive map) ends when makemkvcon exits, not when its output closes (Andy, 2026-12-20). MakeMKV starts a java.exe for some Blu-rays; on MARVEL_STUDIOS_THUNDERBOLTS_HD it stayed running after makemkvcon exited and held its output open, and the info step waited on it for good. Once makemkvcon has exited its output gets 5 s to finish; if it is still held open the log says so ("MakeMKV exited; its output was still held open 5 s later ...") and the run goes on. The java.exe is not ended (see Known Issues) [AN-T3]
- A disc is backed up under its volume label. When that name is already used, a box says how and offers **Cancel** (the default), **Rename** and **Overwrite** (Andy, 2026-12-15; BackupNameDialog). Discs can share a label, so Rename asks for this disc's own name, which is checked the same way and becomes its name everywhere: ISO, `Rip\<DISC>\`, logs, and what Find starts from. backup.log has a `Label:` line when the name isn't the label. Checked in this order: the disc's reserve file in `Rip\<DISC>\` ("is being backed up now", without Overwrite), its ISO ("already exists"), its backup in Completed\ or its record ("has been processed before"). The reserve file is there from the moment a backup starts, where the ISO took 31 s on a Blu-ray; the folder alone can be left by a cancelled backup [X-T1, X-T2]
- Backup refuses a disc that is loaded in the player ("Stop <disc> in the player first"). "Has been processed before" is shown when the disc's backup is in Completed\ or its record is in `Rip\<DISC>\disc.json`, whether or not logs were written (Andy, 2026-12-04; it used to be judged from backup.log); once both are gone it isn't. A backup that failed part way leaves no record and doesn't count. A disc backed up again after it was completed has backups in both ISO\ and Completed\ and is listed; its Complete asks up front before replacing the older one in Completed\ [M-T2]

## Rip Mode — Logs

Step 5, group M (Andy, 2026-12-04). [M-T1..M-T6, M-T10]

- One folder per disc, `<Backup>\Logs\<DISC>\`, one file per kind: backup.log, info.log, naming.log, player.log, rip.log, and with Rip Verbose Logging bd_debug.log (libbluray) and vlc.log (VLC). A file is only ever added to at its end; each session starts with `==== <Kind> <date time> ====`. No timestamp folders, no merging; nothing moves when the disc completes (Andy chose this over one file with sections). Old `Logs\<timestamp>\` and `Logs\Backup\` folders are not read; the update notes say to delete them
- One background writer (`RipLog`) writes every Rip log, batched, so a job, the player or Apply never waits on the disk and nothing is written on the UI thread. Lines still queued are written when the app closes
- Write Log Files off: nothing is written for Rip, the same as Remux and Transcode
- Normal logs hold the app's own lines and MakeMKV's MSG lines (including "File x.mpls was added as title #n": each title is its own MakeMKV run). Rip Verbose Logging (Preferences -> Logging -> Rip, greyed with Write Log Files off) adds MakeMKV's raw data lines (SINFO, TINFO, CINFO, DRV, PRGC, PRGT, TCOUNT; measured 87% of info.log), the player's Debug lines (keys, title and chapter changes), bd_debug.log and vlc.log. VLC fixes its debug output when it starts, so the player is made again at the next Load Disc after the switch changes
- A session: a backup, an info run, a Rip Disc; for player.log one loaded disc (Load Disc to Stop); for naming.log from the first line until the disc's titles are cleared (Stop, another disc, a new Backup folder)
- Show Output: each disc's job output (backup, info run, each player session, each rip; naming lines are only in naming.log) is kept in memory for the app session and never read back from the logs, as Remux's Run window. It rolls (Andy, 2026-12-04): nothing clears it, each job starts under the same `==== <Kind> <date time> ====` header as the logs, and a backup done again carries it on. It holds at most 20,000 lines per disc (`JobOutput.MaxLines`); past that the oldest are dropped, a thousand at a time. Marking a disc complete ends its output: the Complete step is its last lines and the disc starts a new, empty one; a window showing the old one keeps it until closed. It opens from the disc row's right-click (Show Output) and the Window menu (Rip mode only; discs with output this session), one window per disc, following the jobs live, with a Close button (Esc closes too); long lines wrap to the window's width, with no sideways scrolling (Andy, 2026-12-07). A disc with nothing this session shows a note: nothing has run in this session and output is kept only while the app is open, then "Earlier runs are in its logs: right-click the disc → View Log." or "No logs were found for this disc." from whether `Logs\<DISC>\` has any files, and with Write Log Files off "Logging is currently disabled, no new logs will be written." (Andy, 2026-12-04). Several discs' info runs at once each fill their own window. A failed backup's Log button opens the disc's log folder when it was logged, its output otherwise [M-T1, M-T6, M-T6b]
- View log / View Log (right-click, always shown) opens `Logs\<DISC>\` in Explorer; with Write Log Files off it first shows "Logging is currently disabled, no new logs will be written.", then opens the folder on OK. With nothing to open it says why in a box (Andy, 2026-12-04): Write Log Files off, "Logging is not enabled, so no logs will be written for <DISC>. Turn on Write Log Files in Preferences → Logging."; on but no logs for the disc, "No logs were found for <DISC>. Logging was not enabled when this disc was processed, or its logs have been deleted." [M-T3b, M-T6, M-T6c]

## Errors and Settings Recovery

- Errors the code expects are handled where they happen: the message says what failed and things are left as they were (2026-11-27)
- An app-wide handler (`App.HookUnexpectedErrors`) catches whatever gets past that and appends it to `crash.log` beside the exe (group M; was `%LocalAppData%\TranscodeTools`). Judged by type: a recoverable error (file, access, process, network, lookup source, MakeMKV, ISO mount, DVD read) shows a message and the app keeps running; anything else is a bug, so the app shows a message and closes, since its own data can no longer be trusted. An error on a background thread always ends the process; it is logged and shown first
- Tasks started without being awaited go through `App.Forget`, so a failure in one reaches the handler straight away
- `settings.json` lives beside the exe (group M, Andy 2026-12-04: the app ships as a folder with no install, the exe with VLC's `libvlc\` beside it (2026-12-15, Creating_a_Release.md) [Y-T1], so it is portable; was `%AppData%\TranscodeTools`, not read any more). A folder the app can't write to is reported at start-up and the app closes [M-T8, M-T9]. It is written to a temporary file and swapped into place. A file that can't be read whole is recovered setting by setting: when it still parses as JSON each setting is read on its own; when it is cut off, the lines are read for single-line values and complete lists. The damaged file is kept as `settings.json.bad-<date>`, a message lists the settings that went back to defaults, and Preferences opens to confirm or fix them
- Rip mode's Apply writes `disc.json` first; only a saved record moves the rows on and writes `naming.log`. A failed save puts the record back and leaves every change showing. Complete moves the ISO, then saves; a failed save moves the ISO back. A Rip log that can't be written undoes nothing and is reported on the status line, once per file
- libbluray's debug log, `bd_debug.log`, is beside the exe: one working file for the app session, cleared at start-up; with Rip Verbose Logging each disc's part is copied into its own `Logs\<DISC>\bd_debug.log` when the disc closes [M-T5]
- Closing the app with a disc loaded: the close waits while the disc is stopped off the UI thread (as a disc switch does), then VLC is released and the window closes; disposing VLC with a disc loaded would stop it on the UI thread, which can hang on VLC's video window (2026-11-30) [I-T1]

## Known Issues

- **MakeMKV can leave a java.exe running after a Blu-ray info run.** Seen on MARVEL_STUDIOS_THUNDERBOLTS_HD: every info run leaves one until it is ended by hand or the PC restarts. The app no longer waits on it (AN-T3). Ending what the app's back-end processes leave behind (Windows job objects; Andy, 2026-12-20) is queued for the next Transcode Tools session.
- **Rip mode: an S press on a Blu-ray intro can be read as a menu.** The loop check counts a seek after a skipped playlist ends, and it can't yet tell the player's own seeks (S) from the disc's. On Picard S1 D2 an S on the 00006 logos made 00006 the menu and ended start-up there; the real menu came next, so nothing went wrong. Fix (the loop check ignores the player's own seeks) queued for the next Transcode Tools session.
- **MakeMKV counts one chapter more than the Blu-ray playlist.** MakeMKV adds a chapter mark at the very end of a title, so on a Blu-ray its chapter count (TINFO field 8) is one higher than the playlist's own count from `mkvmerge -J`. Reported on the MakeMKV forum as an empty chapter at the end of Blu-ray rips (Ash vs Evil Dead S1, The Walking Dead S6, "seen this on a few blu-rays") and, for DVDs, as an extra chapter mark at the very end of each file since 1.10.3. Measured 2026-11-18 on five Blu-rays: every chapter mismatch was MakeMKV exactly one higher (BLUES_BROTHERS_DOM `00300`; LEGEND OF DRUNKEN MASTER `00001`, `00012`, `00022`; LOGICAL_VOLUME_ID `00002`, `00004`), never any other difference. The info stage's Blu-ray chapter check therefore accepts MakeMKV's count equal to mkvmerge's or one higher (`MakeMkvInfo`).
- **Rip mode: no extras on a Multiple Titles disc.** A disc holding more than one movie (Multiple Titles ticked) takes main titles only; its extras can't be named, since there is no way yet to say which movie each belongs to. The box can't be ticked while any title is saved as an extra or edition.
- **Rip mode: some Blu-ray clip titles can't be checked.** A title MakeMKV built from a clip is checked by runtime against the playlist made of that clip alone (MakeMKV reports 0 chapters for clips). A clip played only inside longer playlists has no such playlist, so it stays unverified and Complete rejects it with the reason. Measured 2026-11-26: 7 such titles on six test Blu-rays, all 1:00 or shorter.
- **Rip mode: Play All and episode 1 can't be told apart on some TV Blu-rays.** On SPYxFAMILY_P1_D1 both play the Play All playlist (00008) from the start; up to that point the only difference is which menu button was pressed, which is the disc's own numbering and no rule for other discs (measured in bd_debug.log, 2026-11-28). On a TV disc such a pick goes to the episode, so choosing Play All selects episode 1's row. Discs that play an episode from its own playlist (STAR TREK PICARD S1 D1) aren't affected: only their Play All is ambiguous. Passed on 2026-11-28 (Andy): telling them apart would mean letting playback run past the first clip to see whether the disc returns to its menu.
- **Rip mode: a Java Blu-ray menu could be skipped after a pick.** After a pick comes back, a non-content playlist is skipped unless it is the menu picked from, has menu graphics or has been seen to loop. A Java disc that comes back to a different menu playlist (no menu graphics, not yet seen to loop) would have that menu skipped once. None of the test discs do; Andy accepted the risk (2026-12-08), to be dealt with if it comes up.
- **Rip mode: a title renamed or cleared after it was ripped leaves its old file behind.** The file stays in Rip's Output folder, which is Remux's Input, so Remux would pick it up. Apply doesn't delete it, and the path in the disc's record and naming.log can be out of date: Remux renames files in that folder (resolution, title case) and moves them to `Completed\` without telling the record. It can happen only while the disc can still be renamed: a rip that failed or was cancelled part way, a finished disc's ISO moved back by hand, or the move to `Completed\` turned off in Preferences. Closed 2026-12-15 (Andy): not worth a delete step; the old file is removed by hand.
- **MakeMKV counts one chapter fewer than the DVD title table.** On a DVD MakeMKV drops the trailing menu-jump cell, so its count is TT_SRPT's or one fewer; the DVD chapter check accepts both.
- **A subtitle burned into H.264 output can leave a green bar on a DVD, 720p or 4K source.** 16 lines at the bottom (720p, 4K) or 16 columns at the right (DVD). It depends on timing, and H.264 stores those sizes with nothing over, so trimming would cut into the picture when there is no bar (measured 2026-12-16). 1080p and all HEVC output are trimmed. Use HEVC, the default, for these burns.

## User Guide

Andy, 2026-12-15. `docs\wiki\` is the master copy; the wiki on GitHub, which Help → User Guide opens, is a copy of it. `tools\publish_wiki.bat` copies it over, as a step of each release (Creating_a_Release.md). Change the pages here, not on GitHub: the .bat replaces what is there. Page links have no `.md`, which is how GitHub's wiki wants them, so they work there and not in the repo.

## Active Backlog

- Intel presets (2026-12-15, from reading the code): Preferences offers "faster" and "slower", which the file's own Preset list doesn't have
- H.264 output from a 10-bit source (2026-12-15, from reading the code, not tested): nothing converts it to 8-bit, so it may fail on NVIDIA cards whose H.264 encoder takes 8-bit only
- HDR10+ dynamic metadata passthrough — shelved pending implementation; visual flag (blue cell #3498DB) implemented at probe time for identification
- Tearing seen playing back a 1080p transcode of A View to a Kill (2026-11-18, RTX 5060 Ti, first run on .NET 10, ~525 fps). Probably the playback, not the file: on 2026-12-15 the same thing on Sergeant York was G-SYNC splitting the picture in full-screen video. That transcode's frames were whole and matched the disc's motion in the scene checked; with Plex set to Fixed Refresh (NVIDIA App, Program Settings, Monitor Technology) it stopped. Close this once A View to a Kill has been played with that setting
- Auto-move testing — pending (a cancel with no folder moving passed, AG-T4): TV show colouring (multi-season row colours up); partial TV show failure (show row stays default); cancel mid-run (waiting message, completed folders still move); cancel before any folder completes (no moves, straight to Close); same folder run twice (now merges or asks, see G-T13..G-T18); `Completed\`/`Logs\`/`Remux\`/`Transcode\` hidden in both trees.
- robocopy verbose logging — deferred pending assessment of practical value (mkvmerge verbose logging implemented)
- Rip mode's logs follow the verbose logging settings (Andy, 2026-12-01) - built in group M (Rip - Logs), 2026-12-04; all group M tests passed by 2026-12-07
- Run window messages review (queued 2026-11-29, Andy: list every circumstance first, then model the wording): the move-result lines ("Move skipped…"), the "Files Already in Completed" box buttons (Yes/No read as stop after the overwrite box), a Test Mode "Seeking to 10:00…" line, and "--- Complete ---" printed after a failed file
- View Command's quality flags: it builds with the current Preferences flags (what saving gives), not the record's flags (what a run uses) — a future question Andy wants to return to (2026-11-29)
- Replace robocopy with a copy done in the app (stream copy with its own progress) — raised by Andy 2026-11-29; kept out of group H to keep that change small
- IsDefault/IsForced checkbox rework (currently read-only)
- Debug/comparison tool: time definition input for frame captures at same timestamp for source vs transcode
- CPU encoding (x264/x265) — rough implementation next, followed by design discussion on how to handle encode method selection (NVENC vs QSV vs CPU) in the UI
- Resolution dropdown (pending ffmpeg scaling)
- Fallback hardware decoder revisit (Intel only since 2026-12-16: NVIDIA names the decoder after the codec)
- Remux/Transcode window resizing — how the two views' layouts behave when the window is resized, and whether they should remember their size the way Rip mode does (they currently always open at 1000 × 820)
- Code refactor/cleanup (Step 12)
- Dark mode / Fluent polish (Step 12)
- DataGrid conversion from ListView+GridView (Step 12)

## Development Rules

Rules are maintained in a separate document: [Development_Rules.md](Development_Rules.md). Read that document at the start of every session.
