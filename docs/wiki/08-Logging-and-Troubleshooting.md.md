# Part 8: Logging & Troubleshooting

When something goes wrong — an encode fails, an output file looks weird, the app misbehaves — logs are where you find out why. This page covers where logs live, what's in them, the major things to look for when reading one, and a catalog of common issues with their fixes.

For the toggles that control what gets logged, see [Logging Preferences](06e-Preferences-Logging.md). This page assumes logging is enabled (the default).

## 8.1 Where Logs Live

Logs are written to a timestamped session folder inside your output directory:

```
<OutputDirectory>\Logs\yyyyMMdd_HHmmss\<FolderName>\<n>.log
```

A few specifics worth knowing:

- **One session folder per Run.** Every time you click Start Remux or Start Transcode, a new session folder is created with the current timestamp. Logs from different runs never mix.
- **One subfolder per source folder.** Inside a session folder, each movie/show folder gets its own subfolder.
- **One `.log` file per file processed.** If a folder has multiple titles (a main movie plus extras, or a TV season with episodes), each file gets its own numbered log.

So a transcode run that processes "Beetlejuice (1988)" and "Dune (2021) (with one extra)" produces something like:

```
D:\Library\Movies\Logs\20260425_143022\
  Beetlejuice (1988)\
    1.log                        ← the main title transcode
  Dune (2021)\
    1.log                        ← the main title transcode
    2.log                        ← the featurette transcode
```

### Opening logs from the app

The fastest way to get to a log is from the **Run window** while logs are still fresh. Right-click any folder in the file list and choose **View Log** to open that folder's session subfolder in Windows Explorer. From there, double-click the `.log` you want.

The View Log option is hidden when [Write Log Files](06e-Preferences-Logging.md) is disabled — there's nothing to view.

## 8.2 What's in a Log File

Logs are plain text. Open them in Notepad, Notepad++, VS Code, or any text editor. Notepad is fine for normal logs but starts to choke on verbose ffmpeg logs that can run into many megabytes — pick something heftier for those.

Each log file has a predictable structure:

### The header

Every log starts with a few timestamped header lines: when the run started, which file was being processed, and which mode (Remux or Transcode) the app was in.

### The full command

Right after the header, the **exact command line** that was executed is written verbatim. This is the single most useful thing in the log — it's the source of truth for what the app actually told mkvmerge or ffmpeg to do.

If output is wrong (a track that should be there is missing, a filter you expected isn't applied, a flag you set isn't reflected), the command line will tell you. Compare what's in the log against what you expected based on your UI selections.

### The program output

The bulk of the log is whatever mkvmerge or ffmpeg wrote to stdout/stderr. For mkvmerge that's a relatively small amount of text — track summaries, container information, progress bars (which are stripped in the saved log so they don't dominate the file). For ffmpeg, it's whatever the log level was set to in [Preferences](06e-Preferences-Logging.md) — at the default `verbose`, that's frame-level decisions, filter init details, and codec configuration.

### Progress lines are stripped

Both mkvmerge's progress percentage and ffmpeg's `-stats` line update constantly during processing. If they were written verbatim into the log, you'd have a million lines of `frame=10234 time=...` before getting to anything useful. The app strips these. Logs are readable.

## 8.3 What to Look For When Reading a Log

When something didn't work as expected, here's the order to scan a log in:

### 1. Check the command line first

Scroll past the header and look at the command. Three things to verify:

- **Did your UI selections actually make it into the command?** If you unchecked an audio track but it still appears in `--audio-tracks` (mkvmerge) or `-map 0:a:N` (ffmpeg), there's a UI/save issue. Re-save the settings and try again.
- **Are the right tools being invoked?** The command starts with the path to mkvmerge or ffmpeg. If that path looks wrong (old version, wrong folder), check [Tool Paths](06a-Preferences-Tool-Paths.md).
- **Are filters / quality flags what you expect?** For transcode, your [NVENC or QSV quality flags](06c-Preferences-Encode.md) should appear right after the encoder name.

### 2. Look for the word "error" or "failed"

Both ffmpeg and mkvmerge are pretty consistent about printing the literal word `error` or `failed` near the actual problem. Use Ctrl+F. The line containing the error usually points at the cause directly.

A few common patterns:

- `error opening input file` — your source file is missing, locked, or unreadable
- `error opening output file` — your output directory is missing, full, or read-only
- `Encoder did not produce proper pts` — usually a sign of a corrupted source or a filter chain issue
- `Unknown encoder 'hevc_nvenc'` — your ffmpeg build doesn't have NVENC support
- `Cannot load nvcuda.dll` — NVIDIA driver isn't installed or isn't current

### 3. Look for the word "warning"

Warnings often don't break the encode but explain unexpected results. ffmpeg in particular issues warnings about filter mismatches, color-space conversions, and metadata it couldn't preserve. If your output looks slightly off (wrong colors, missing metadata, soft picture), search the log for `warning`.

A useful pattern: `[Parsed_overlay_cuda_0 @ 0x...] Filter input formats do not match` is a warning you'll see if subtitle burn-in is misconfigured. Usually benign, but if your subtitles aren't appearing it's a clue.

### 4. Check the last 50 lines

When an encode fails, the last few lines of the log usually contain the fatal error or signal that caused the failure. Scroll to the bottom and read up. The last "real" output line before the log ends abruptly is almost always the smoking gun.

### 5. Compare against a known-good log

If you've successfully processed similar files before, find one of those logs and diff it against the failed one. Differences in the command line, in encoder version, in filter init — these are usually the cause. A quick visual diff in any decent text editor will surface them.

## 8.4 Common Issues and Fixes

A catalog of issues people run into, with the fix for each. Roughly ordered from most-common to less-common.

### "Tool not found" errors when running

**Symptom:** You click Start Remux or Start Transcode and get an error pointing to a missing tool path.

**Cause:** [Tool Paths](06a-Preferences-Tool-Paths.md) are empty, point at a deleted file, or point at the wrong tool.

**Fix:**
1. Open Preferences → Tool Paths
2. Click Browse next to each path and verify it points at the correct `.exe`
3. Save and try again

If the path looks correct but the error persists, try the path in a Command Prompt directly: `"C:\Program Files\MKVToolNix\mkvmerge.exe" --version`. If that doesn't work either, the install is corrupt — reinstall the underlying tool.

### Encode fails immediately with "Cannot load nvcuda.dll" or similar

**Symptom:** Transcode mode fails the moment ffmpeg starts, with errors mentioning `nvcuda`, `cuda`, or `nvenc`.

**Cause:** NVIDIA drivers aren't installed, or the installed drivers are too old for the ffmpeg build you're using.

**Fix:**
1. Update to the latest NVIDIA Game Ready or Studio driver from [nvidia.com](https://www.nvidia.com/Download/index.aspx)
2. Reboot
3. Try again

If you're on a system without an NVIDIA GPU at all, switch [GPU Vendor](06c-Preferences-Encode.md) to Intel.

### Encode fails with "Unknown encoder 'hevc_nvenc'" or "Unknown encoder 'hevc_qsv'"

**Symptom:** ffmpeg refuses to start, complaining the encoder doesn't exist.

**Cause:** Your ffmpeg build doesn't include the encoder for your selected GPU vendor. Most Windows ffmpeg distributions include both NVENC and QSV, but minimal builds don't.

**Fix:**
1. Download a full-featured Windows ffmpeg build from [gyan.dev](https://www.gyan.dev/ffmpeg/builds/) (the "release full" or "release essentials" build)
2. Update the [ffmpeg path](06a-Preferences-Tool-Paths.md) in Preferences to point at the new build
3. Try again

### Output file has washed-out colors or crushed blacks (Intel/QSV)

**Symptom:** QSV output looks subtly wrong — blacks aren't black, shadows have less detail than the source, the picture has a slightly milky quality.

**Cause:** A common QSV pitfall — `scale_qsv` doesn't preserve limited-range pixel values correctly during 8-bit→10-bit conversion. The app uses `vpp_qsv` with `out_range=tv` to avoid this, but this issue can still appear if you've manually overridden the filter chain.

**Fix:** This is unusual on default settings. If you've added custom filter arguments to your [QSV Quality Flags](06c-Preferences-Encode.md), revert to the defaults and try again. The app's default vpp_qsv configuration handles range preservation correctly.

### Output is much larger than expected

**Symptom:** A transcode produces a file that's 70%+ the size of the source, when you expected something closer to 30%.

**Cause:** Several possibilities:
- The source is **Dolby Vision** — DoVi files are stream-copied, not re-encoded. This is intentional. Look for the [amber Track Info highlight](07-HDR-and-Special-Cases.md) in the video panel.
- The source is **already heavily compressed** (e.g., a streaming service rip with bitrate already low). There's not much room for further compression without quality loss.
- The source is **interlaced and being deinterlaced to double frame rate** — 1080i60 → 1080p60 means twice as many frames to encode, which can offset compression savings.
- The source is **HEVC and you're transcoding to HEVC at high quality** — you're not necessarily going to shrink.

**Fix:** Check the video panel for the amber DoVi highlight first. For non-DoVi sources, consider raising your `-cq` value (e.g., 22 instead of 19) to favor smaller files at slight quality cost.

### Output is missing audio tracks

**Symptom:** Output file is missing audio tracks you expected to see.

**Cause:** Several possibilities:
- The track wasn't checked in the Audio panel before save
- A sub-row was added but the parent was unchecked, and the sub-row wasn't included in the saved settings
- The settings file was saved before you made your final selection (common when bouncing between files quickly)

**Fix:**
1. Re-load the file in the right pane
2. Verify the track checkboxes are correct
3. Use **View Command** to confirm what will be processed
4. Save again

If the View Command output looks right but the actual run drops tracks, that's a bug worth reporting — see [filing a bug report](#86-when-to-file-a-bug-report) below.

### Subtitle burn-in produces a green bar at the bottom of the video

**Symptom:** Burned-in subtitles work, but there's a thin green bar across the bottom of the video.

**Cause:** A 1080-line source's height isn't 16-aligned, and the GPU pads the surface, leaving uninitialized memory visible. The app handles this automatically with a metadata crop fix.

**Fix:** This shouldn't happen on default settings — the fix is built in. If you see this, you've likely overridden the burn-in pipeline or the encoder arguments. Revert to defaults. If the issue persists with default settings, file a bug.

### Subtitles burn but appear at the wrong time

**Symptom:** Burned-in subtitles are visible but lag behind the dialog.

**Cause:** Subtitle frame rate mismatch with the main video. The app handles this by matching subtitle fps to the video fps automatically.

**Fix:** Same as above — this shouldn't happen on default settings. If you see it, file a bug with a sample of the source and the saved settings file.

### Run window says "Job cancelled. Waiting for folder moves to complete…" and won't close

**Symptom:** You clicked Cancel, but the Close button is disabled and the message persists.

**Cause:** Auto-move is enabled and one or more folders are still in the process of being moved to `Completed\`. The app waits for these to finish before allowing close, to avoid leaving folders in a partially-moved state.

**Fix:** Wait. The folder moves usually take seconds, not minutes — though large folders on slow storage can take longer. If it appears truly stuck (10+ minutes), check that no other process has locked the source folder, then if necessary, force-close the app and verify the folder state on disk.

### Settings file mismatch warning (amber color in View Command)

**Symptom:** You opened a file with saved settings, made a change, and View Command shows in amber.

**Cause:** Your current UI selections differ from what's in the saved settings file. Not an error — a warning.

**Fix:** If you intended the change, click Save Settings again. If you didn't intend it, reset by clicking the file again to reload its saved state.

### Settings preset/quality flags mismatch (amber Preset field or Warning column)

**Symptom:** Loading a previously-saved file shows the Preset field in amber, or the video table shows a Warning column.

**Cause:** The saved settings file uses preset/quality flags that differ from your current defaults in [Preferences](06c-Preferences-Encode.md). This usually means you changed your defaults at some point after saving the file.

**Fix:**
- **If you want to use the saved settings as-is:** ignore the warning. The saved file will run with its own values regardless of current defaults.
- **If you want to update the file to use current defaults:** load the file, click Save Settings (which will re-write the `.txt` with current defaults).

DoVi files are exempt from this check (they always copy, so quality flags don't apply).

## 8.5 Verbose Logging for Stubborn Issues

When standard logs don't give you enough information, [verbose logging](06e-Preferences-Logging.md) is your next step. Two toggles, each gated by the master Write Log Files switch:

- **mkvmerge Verbose Logging** — adds `-v` to mkvmerge invocations. Roughly triples log file size; surfaces Matroska element details and per-track read/write info. Useful for: track ordering issues, default flag issues, subtitle title preservation issues.
- **ffmpeg Verbose Logging** — drops the `-stats` ticker and runs ffmpeg at the configured log level (default verbose). The Run window shows a simple ticker animation while logs fill up on disk. Useful for: encode quality issues, filter init issues, codec configuration issues.

Verbose modes are intended for diagnosis, not normal operation. Enable, reproduce the problem, capture the log, then turn verbose back off.

A small caveat: ffmpeg verbose logs can be **very large**. A 90-minute movie at log level `verbose` can produce a 50+ MB log file. At log level `debug` it can be hundreds of MB. Don't keep verbose mode on indefinitely.

## 8.6 When to File a Bug Report

If you've checked your settings, looked at the log, and the issue still seems like the app's fault rather than a configuration problem, file a bug. The project's GitHub Issues page is at:

**[https://github.com/asheimo/Transcode-Tools/issues](https://github.com/asheimo/Transcode-Tools/issues)**

A useful bug report includes:

- A clear description of what happened vs. what you expected
- The exact source file's container, codec, audio formats, and HDR/DoVi state (ffprobe output is gold)
- The relevant `.log` file from the failed run (verbose if you can capture it)
- The saved `.txt` settings file (if relevant)
- The app version and your GPU/driver info

Before filing, do a quick search of existing issues — many common problems are already tracked.

## What's Next

- **[Auto-Move and Output Verification](09-Auto-Move.md)** — How auto-move interacts with logs, and what the various status indicators mean.
- **[Logging Preferences](06e-Preferences-Logging.md)** — The toggles that control what gets logged.
- **[User Preferences overview](06-User-Preferences.md)** — All the other settings that affect run behavior.
