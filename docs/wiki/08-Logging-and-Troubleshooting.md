# Part 8: Logging & Troubleshooting

When something goes wrong — an encode fails, an output file looks weird, the app misbehaves — logs are where you find out why. This page covers where logs live, what's in them, the major things to look for when reading one, and a catalog of common issues with their fixes.

For the toggles that control what gets logged, see [Logging Preferences](06e-Preferences-Logging). Logging is **off** until you turn it on there.

## 8.1 Where Logs Live

Remux and Transcode logs are written to a timestamped session folder inside your output directory. (Rip's are per disc; see [below](#rip-logs).)

```
<OutputDirectory>\Logs\yyyyMMdd_HHmmss\<FolderName>\<FileName>.log
```

A few specifics worth knowing:

- **One session folder per Run.** Every time you click Start in the Run window, a new session folder is created with the current timestamp. Logs from different runs never mix.
- **One subfolder per source folder.** Inside a session folder, each movie/show folder gets its own subfolder.
- **One `.log` file per file processed.** If a folder has multiple titles (a main movie plus extras, or a TV season with episodes), each file gets its own log, named after it.

So a transcode run that processes "Beetlejuice (1988)" and "Dune (2021) (with one extra)" produces something like:

```
D:\Library\Movies\Logs\20260425_143022\
  Beetlejuice (1988)\
    Beetlejuice (1988).log       ← the main title transcode
  Dune (2021)\
    Dune (2021).log              ← the main title transcode
    The Making Of-featurette.log ← the featurette transcode
```

### Opening logs from the app

After a run, right-click in the Run window's **OUTPUT** pane and choose **View Log**. It opens that run's log folder in Windows Explorer. There is no View Log when [Write Log Files](06e-Preferences-Logging) is off.

### Rip logs

Rip keeps one folder per disc in the Backup Directory, `Logs\<disc>\`, with a file for each kind of work. New lines are added at the end each time.

| File | What's in it |
|---|---|
| `backup.log` | Backing up the disc |
| `info.log` | Reading its titles |
| `naming.log` | Matches and names you saved |
| `player.log` | Playing the disc and the titles you chose |
| `rip.log` | Ripping |
| `bd_debug.log`, `vlc.log` | Only with Rip Verbose Logging on |

Right-click a disc in Rip's disc list and choose **View Log** to open its folder. **Show Output** in the same menu shows what has happened since you started the app, whether or not logging is on.

## 8.2 What's in a Log File

Logs are plain text. Open them in Notepad, Notepad++, VS Code, or any text editor. Notepad is fine for normal logs but starts to choke on verbose ffmpeg logs that can run into many megabytes — pick something heftier for those.

Each log file has a predictable structure:

### The header

Every log starts with a few timestamped header lines: when the run started and which file was being processed.

### The full command

Right after the header, the **exact command line** that was executed is written verbatim. This is the single most useful thing in the log — it's the source of truth for what the app actually told mkvmerge or ffmpeg to do.

If output is wrong (a track that should be there is missing, a filter you expected isn't applied, a flag you set isn't reflected), the command line will tell you. Compare what's in the log against what you expected based on your UI selections.

### The program output

The bulk of the log is whatever mkvmerge or ffmpeg wrote to stdout/stderr. For mkvmerge that's a relatively small amount of text — track summaries, container information, progress bars (which are stripped in the saved log so they don't dominate the file). For ffmpeg, normally only errors. With [ffmpeg Verbose Logging](06e-Preferences-Logging) on, it's also filter and codec details.

### Progress lines are stripped

Both mkvmerge's progress percentage and ffmpeg's `-stats` line update constantly during processing. If they were written verbatim into the log, you'd have a million lines of `frame=10234 time=...` before getting to anything useful. The app strips these. Logs are readable.

## 8.3 What to Look For When Reading a Log

When something didn't work as expected, here's the order to scan a log in:

### 1. Check the command line first

Scroll past the header and look at the command. Three things to verify:

- **Did your UI selections actually make it into the command?** If you unchecked an audio track but it still appears in `--audio-tracks` (mkvmerge) or `-map 0:a:N` (ffmpeg), there's a UI/save issue. Re-save the settings and try again.
- **Are the right tools being invoked?** The command starts with the path to mkvmerge or ffmpeg. If that path looks wrong (old version, wrong folder), check [Tool Paths](06a-Preferences-Tool-Paths).
- **Are filters / quality flags what you expect?** For transcode, your [NVENC or QSV quality flags](06c-Preferences-Encode) should appear right after the encoder name.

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

### "Tools Not Set Up" when choosing a folder

**Symptom:** A box lists one or more tools, and the folder doesn't load.

**Cause:** The mode you're in needs a tool the app couldn't find, at its saved path or anywhere it looks.

**Fix:**
1. Install the tool if you haven't (see the [README](https://github.com/asheimo/Transcode-Tools#requirements))
2. Click **Open Preferences**, then **Where** beside the tool. If that doesn't find it, **Browse** to the `.exe`
3. Click **OK**

If the tool is found but fails when it runs, try it in a Command Prompt: `"C:\Program Files\MKVToolNix\mkvmerge.exe" --version`. If that doesn't work either, reinstall it.

### The app closed before a job finished

**Symptom:** When you start the app, a box called **Interrupted Jobs** opens:

```
The app closed before these were finished:
 [x] Rip: STAR_TREK_PICARD_S3_D1, 3 of 7 titles done
 [x] Transcode: Dexter (2006), 4 of 12 files done
 [ ] Backup: TOY_STORY_5 (put the disc in a drive to continue)

Unfinished files were deleted; finished ones are kept.

Continue: do what is left of the checked jobs.
Cancel: leave them as they are.
```

**Cause:** The app crashed, the PC lost power, or the app was ended in Task Manager while it was working.

**Fix:** Leave the jobs you want checked and click **Continue**. The app picks up where it stopped and asks nothing again:

- **Remux and Transcode** open the Run window and run the files that weren't finished.
- **Rip** rips the titles that weren't finished, then moves the whole disc into place.
- **Backup** starts over from the beginning. Its line can't be checked unless the disc is in a drive. To continue it, close the app in Task Manager without answering the box, put the disc in, and start the app again.

**Cancel**, or unchecking a job, takes it off the list for good. Nothing that finished is lost, and you can still do the rest yourself: click **Rip Disc** or **Backup** again, or run the files again.

If the box says some files were **left in the working folders by an earlier run**, they are in `Processing\` or `Ripping\` and the app doesn't know what they belong to. It tells you once and doesn't touch them. Delete them if you don't need them.

### A file is red and won't run

**Cause:** Its saved settings can't be used. Point at the file to see why. The usual reasons are that they were saved for the other GPU vendor, or that the file has changed since and no longer has the same tracks.

**Fix:** Select the file, check the choices, and save again.

### A Blu-ray plays without its menus

**Cause:** The disc's menus need Java, and it isn't installed. The app says so when you load the disc.

**Fix:** Click **Get Java** in that box, install the 64-bit Java runtime (JRE), and restart the app.

### A Blu-ray stays on its loading screen and Stop does nothing

**Cause:** A rare bug in VLC, the player Transcode Tools uses. VLC can lock up while a Blu-ray's menu is starting. Stop, Load Disc and closing the window then wait for VLC and never finish.

**Fix:** If a backup or rip is running, let it finish; it isn't affected. Then open Task Manager, end Transcode Tools, start it again and load the disc again. It will usually play normally.

### Choosing Play All selects the first episode

On some TV Blu-rays, Play All and episode 1 start in exactly the same place, and the app can't tell which you chose. It selects episode 1. Nothing is wrong with the disc or the rip; Play All itself is rarely worth ripping.

### Encode fails immediately with "Cannot load nvcuda.dll" or similar

**Symptom:** Transcode mode fails the moment ffmpeg starts, with errors mentioning `nvcuda`, `cuda`, or `nvenc`.

**Cause:** NVIDIA drivers aren't installed, or the installed drivers are too old for the ffmpeg build you're using.

**Fix:**
1. Update to the latest NVIDIA Game Ready or Studio driver from [nvidia.com](https://www.nvidia.com/Download/index.aspx)
2. Reboot
3. Try again

If you're on a system without an NVIDIA GPU at all, switch [GPU Vendor](06c-Preferences-Encode) to Intel.

### Encode fails with "Unknown encoder 'hevc_nvenc'" or "Unknown encoder 'hevc_qsv'"

**Symptom:** ffmpeg refuses to start, complaining the encoder doesn't exist.

**Cause:** Your ffmpeg build doesn't include the encoder for your selected GPU vendor. Most Windows ffmpeg distributions include both NVENC and QSV, but minimal builds don't.

**Fix:**
1. Download a full-featured Windows ffmpeg build from [gyan.dev](https://www.gyan.dev/ffmpeg/builds/) (the "release full" or "release essentials" build)
2. Update the [ffmpeg path](06a-Preferences-Tool-Paths) in Preferences to point at the new build
3. Try again

### Output file has washed-out colors or crushed blacks (Intel/QSV)

**Symptom:** QSV output looks subtly wrong — blacks aren't black, shadows have less detail than the source, the picture has a slightly milky quality.

**Cause:** A common QSV pitfall — `scale_qsv` doesn't preserve limited-range pixel values correctly during 8-bit→10-bit conversion. The app uses `vpp_qsv` with `out_range=tv` to avoid this, but this issue can still appear if you've manually overridden the filter chain.

**Fix:** This is unusual on default settings. If you've added custom filter arguments to your [QSV Quality Flags](06c-Preferences-Encode), revert to the defaults and try again.

### Output is much larger than expected

**Symptom:** A transcode produces a file that's 70%+ the size of the source, when you expected something closer to 30%.

**Cause:** Several possibilities:
- The source is **Dolby Vision** — DoVi files are stream-copied, not re-encoded. This is intentional. Look for the [amber Track Info highlight](07-HDR-and-Special-Cases) in the video panel.
- The source is **already heavily compressed** (e.g., a streaming service rip with bitrate already low). There's not much room for further compression without quality loss.
- The source is **interlaced and being deinterlaced to double frame rate** — 1080i60 → 1080p60 means twice as many frames to encode, which can offset compression savings.
- The source is **HEVC and you're transcoding to HEVC at high quality** — you're not necessarily going to shrink.

**Fix:** Check the video panel for the amber DoVi highlight first. For non-DoVi sources, consider raising your `-cq` value (e.g., 22 instead of 19) to favor smaller files at slight quality cost.

### Output is missing audio tracks

**Symptom:** Output file is missing audio tracks you expected to see.

**Cause:** Several possibilities:
- The track wasn't checked in the Audio panel before save
- The settings file was saved before you made your final selection (common when bouncing between files quickly)

**Fix:**
1. Re-load the file in the right pane
2. Verify the track checkboxes are correct
3. Use **View Command** to confirm what will be processed
4. Save again

If the View Command output looks right but the actual run drops tracks, that's a bug worth reporting — see [filing a bug report](#86-when-to-file-a-bug-report) below.

### Subtitle burn-in produces a green bar on the video

**Symptom:** Burned-in subtitles work, but there's a thin green bar across the bottom of the video or down its right side.

**Cause:** The GPU works on pictures padded to multiples of 32, and a burn can leave the padding in view. The app crops it for all HEVC output, and for H.264 output from 1080p sources. H.264 output from a DVD, 720p or 4K source can't be cropped safely, so the bar can show there.

**Fix:** Set **Output Format** to `hevc (default)` and run the file again. If you see a bar with HEVC output, file a bug.

### Subtitles burn but appear at the wrong time

**Symptom:** Burned-in subtitles are visible but lag behind the dialog.

**Cause:** Subtitle frame rate mismatch with the main video. The app handles this by matching subtitle fps to the video fps automatically.

**Fix:** Same as above — this shouldn't happen on default settings. If you see it, file a bug with a sample of the source and the saved settings file.

### Run window says "Job cancelled. Waiting for folder moves to complete…" and won't close

**Symptom:** You clicked Cancel, but the Close button is disabled and the message persists.

**Cause:** One or more finished folders are still being moved to `Completed\`. The app waits for these to finish before allowing close.

**Fix:** Wait. The folder moves usually take seconds, not minutes — though large folders on slow storage can take longer. If it appears truly stuck (10+ minutes), check that no other process has locked the source folder, then if necessary, force-close the app and verify the folder state on disk.

### Amber warning in View Command

**Symptom:** You opened a file with saved settings, made a change, and View Command shows an amber warning.

**Cause:** Your current UI selections differ from what's in the saved settings file. Not an error — a warning.

**Fix:** If you intended the change, click Save Settings again. If you didn't intend it, reset by clicking the file again to reload its saved state.

### Settings preset/quality flags mismatch (amber Preset field or a warning)

**Symptom:** Loading a previously-saved file shows the Preset field in amber, or a warning shows under the video table.

**Cause:** The saved settings file uses preset/quality flags that differ from your current defaults in [Preferences](06c-Preferences-Encode). This usually means you changed your defaults at some point after saving the file.

**Fix:**
- **If you want to use the saved settings as-is:** ignore the warning. The saved file will run with its own values regardless of current defaults.
- **If you want to update the file to use current defaults:** load the file, choose the preset you want, and save. Saving takes the current quality flags from Preferences.

DoVi files are exempt from this check (they always copy, so quality flags don't apply).

## 8.5 Verbose Logging for Stubborn Issues

When standard logs don't give you enough information, [verbose logging](06e-Preferences-Logging) is your next step. Three toggles, each gated by the master Write Log Files switch:

- **mkvmerge Verbose Logging** — adds `-v` to mkvmerge invocations. Roughly triples log file size; surfaces Matroska element details and per-track read/write info. Useful for: track ordering issues, default flag issues, subtitle title preservation issues.
- **ffmpeg Verbose Logging** — drops the `-stats` ticker and runs ffmpeg at the configured log level (default verbose). The Run window shows a simple ticker animation while logs fill up on disk. Useful for: encode quality issues, filter init issues, codec configuration issues.
- **Rip Verbose Logging** — adds MakeMKV's raw output, the player's steps, and the Blu-ray library's and player's own logs. Useful for: discs that won't read, menus that don't work.

Verbose modes are intended for diagnosis, not normal operation. Enable, reproduce the problem, capture the log, then turn verbose back off.

A small caveat: ffmpeg verbose logs can be **very large**. A 90-minute movie at log level `verbose` can produce a 50+ MB log file. At log level `debug` it can be hundreds of MB. Don't keep verbose mode on indefinitely.

## 8.6 When to File a Bug Report

If you've checked your settings, looked at the log, and the issue still seems like the app's fault rather than a configuration problem, file a bug. The project's GitHub Issues page is at:

**[https://github.com/asheimo/Transcode-Tools/issues](https://github.com/asheimo/Transcode-Tools/issues)**

A useful bug report includes:

- A clear description of what happened vs. what you expected
- The exact source file's container, codec, audio formats, and HDR/DoVi state (ffprobe output is gold)
- The relevant `.log` file from the failed run (verbose if you can capture it)
- The saved settings file (right-click the file → **Open Settings Folder**), if relevant
- The app version and your GPU/driver info

Don't attach the app's own `settings.json`: it holds your TMDB and TheTVDB keys.

Before filing, do a quick search of existing issues — many common problems are already tracked.

## What's Next

- **[Auto-Move and Output Verification](09-Auto-Move)** — How auto-move interacts with logs, and what the various status indicators mean.
- **[Logging Preferences](06e-Preferences-Logging)** — The toggles that control what gets logged.
- **[User Preferences overview](06-User-Preferences)** — All the other settings that affect run behavior.
