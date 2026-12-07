# Part 9: Auto-Move and Output Verification

This page covers two related conveniences in Transcode Tools: the **auto-move feature**, which relocates source folders to a `Completed\` subfolder after successful processing, and the **output verification scan**, which marks folders and files that already have outputs in your destination directory.

Both features exist for the same reason — to give you at-a-glance visibility into what's been processed without having to compare folder contents manually. Auto-move is the more visible of the two; verification scans run quietly in the background.

## 9.1 Auto-Move: The Basic Idea

When auto-move is enabled (the default), every successful run **moves the source folder** into a `Completed\` subfolder of your input directory. The move happens automatically and runs in parallel with processing — folder N+1 starts processing while folder N is being moved.

### What this looks like in practice

You start with:

```
D:\MyRips\
  Beetlejuice (1988)\
    Beetlejuice (1988).mkv
  Dune (2021)\
    Dune (2021).mkv
  The Lord of the Rings (2001)\
    The Lord of the Rings (2001).mkv
```

You run a remux job covering all three. After the run completes:

```
D:\MyRips\
  Completed\
    Beetlejuice (1988)\
      Beetlejuice (1988).mkv
    Dune (2021)\
      Dune (2021).mkv
    The Lord of the Rings (2001)\
      The Lord of the Rings (2001).mkv
  Remux\
    (settings files for the three movies)
```

Your input directory is now empty (except for the `Completed\` and `Remux\` subfolders the app maintains). Anything you add to it later — newly-ripped content, for example — appears at the top level, visually distinct from work you've already finished.

### Why this is useful

The biggest win is **resumability**. If you have 50 movies to process, run 20, and stop for the day, the next time you open the app you see only the 30 that haven't been done. No mental tracking required.

It also gives you a clear audit trail. The `Completed\` folder is a record of what's been processed against this input directory, in case you ever need to verify or re-do something.

### When the move happens

The move triggers when **all checked files in a folder process successfully**. So:

- Single movie folder, one file → move runs after that file completes
- Movie folder with extras (main + featurette + deleted scenes) → move runs after every selected extra completes
- TV season folder → move runs after every selected episode completes

If you've selected only some files in a folder and skipped others, the folder still moves once the selected ones complete. The unselected files come along for the ride.

### Auto-move runs in parallel with processing

The move is asynchronous. The app starts processing the next folder immediately after dispatching the move task — it doesn't wait. On typical disks this means moves complete during the next file's processing, with no perceptible time cost.

You can see this in the Run window: a folder that's just finished processing flashes green, then a moment later disappears from the file list as the move completes. The app refreshes the MainWindow folder tree when the Run window closes.

## 9.2 Color Flashes During a Run

While files process in the Run window, folder and file labels flash colors to indicate status:

- **Amber** — currently in progress
- **Green** — completed successfully
- **Red** — failed

For TV shows, colors apply at multiple levels of the hierarchy. A show row colors itself based on the overall status of its seasons and episodes — green if everything succeeded, red if anything failed, amber while still in progress.

The colors are momentary visual cues during the run itself. They don't persist after the Run window closes; that's what the [output verification](#94-output-verification-scan) checkmarks are for.

## 9.3 Auto-Move Edge Cases

The common case (run completes successfully, folders move to `Completed\`) is what most users will see. A few edge cases worth knowing about:

### Partial failures within a folder

If a folder has multiple files and some succeed while others fail, **the folder is not moved**. Auto-move requires every selected file in the folder to succeed. The folder stays in place, with the failed file(s) ready for re-processing.

This is deliberate — moving a folder with partial failures would hide unfinished work and make resumability harder.

### Cancelling mid-run

Clicking **Cancel** in the Run window stops *new* files from starting but lets the current file finish. What happens to auto-move depends on timing:

- **Folders that completed before Cancel was clicked** — their moves are already in flight or finished. They go to `Completed\` normally.
- **The folder that was in progress when Cancel was clicked** — depends on whether all its selected files completed before cancel. If they did (you cancelled right at the boundary), the move proceeds. If they didn't, the folder stays in place.
- **Folders not yet started** — never moved.

If auto-move is enabled, you'll see the message "Job cancelled. Waiting for folder moves to complete…" with the Close button disabled until any in-flight moves finish. This prevents the app from being closed while moves are mid-write.

### Multi-season TV shows

For TV shows, each **season folder** is treated as a unit. A successful season completion moves the season folder to `Completed\`. The show-level folder itself doesn't move until all selected seasons have completed.

So if you process Seasons 1-3 of a show and Season 2 has a failure:

```
D:\MyRips\
  Breaking Bad\
    Season 02\                    ← stays here (had a failure)
      Breaking Bad - S02E04.mkv   ← the failed episode
    Completed\
      Season 01\                  ← moved successfully
      Season 03\                  ← moved successfully
```

Season 2's folder stays in place. Seasons 1 and 3 land in a `Completed\` subfolder *inside the show folder*, not at the top level — preserving the hierarchy.

### File locks

Occasionally a folder can't be moved because something has it open — Windows Explorer browsing it, an antivirus scanning it, a media player playing it. The app retries briefly, then logs an error if the move can't complete. The source files are unaffected (they were never deleted, just attempted to move), so the failure is recoverable: close the locking process and retry, or move the folder manually.

## 9.4 Output Verification Scan

The output verification scan is a quieter feature than auto-move, but it serves the same general purpose: helping you see at a glance what's already been processed.

### What you see

A small **amber checkmark** ✓ next to a folder or file label means the corresponding output already exists in your output directory.

[Image: output-verification-checkmark.png]

This is independent of auto-move. The checkmark just indicates "an output file exists in the destination" — it doesn't matter when it was created or by what tool.

### When the scan runs

The scan runs **asynchronously in the background** at two times:

- **When the Run window opens** — initial scan against the current input/output directories
- **When you toggle Show Files mode** — re-scan to apply the appropriate granularity (folder-level vs. file-level)

The scan doesn't block the UI. You may see checkmarks appear progressively as the scan walks through the file list.

### What it actually checks

For each file in the input list, the scan looks for a corresponding file in the output directory at the expected output path. If the path exists, a checkmark is shown.

The scan doesn't compare file contents, sizes, or timestamps — it's a pure existence check. So a partial output (e.g., a transcode that failed halfway through and left an incomplete file) will still show a checkmark. If you suspect a corrupted or incomplete output, verify the output file itself rather than relying on the checkmark.

### Practical use

The checkmarks are most useful when you've worked with the same input directory multiple times. A typical pattern:

1. You process 30 movies, but you don't auto-move (preference disabled, or you ran it some time ago)
2. You come back to the same input folder later
3. The Run window opens, scan runs, checkmarks appear next to the 30 you finished
4. You select only the unchecked ones to process

It also helps when you've been combining manual and app-based work — files you remuxed by hand also get checkmarks if their outputs are in the destination directory.

## 9.5 Disabling Auto-Move

If you'd rather sources stay in place after processing, there's an opt-out checkbox in [User Preferences → Remux](06b-Preferences-Remux.md) labeled **Disable automatic move of completed folders**. Default is unchecked (auto-move enabled).

Common reasons to disable:

- You want to manually verify each output before considering the source "done"
- Your input is on read-only or slow storage where moves are expensive
- You keep originals in their input location for re-ripping or comparison
- You have a separate cleanup workflow that doesn't fit the `Completed\` model

When auto-move is disabled, the [output verification scan](#94-output-verification-scan) becomes the primary signal for "what's already been done." The amber checkmarks tell you which inputs have outputs without anything moving on disk.

## 9.6 The Hidden Folders the App Maintains

Both auto-move and the broader workflow create or use a few subfolders inside your input directory. These are filtered out of the file tree so they don't clutter your view, but you'll see them on disk:

| Folder | Purpose |
|---|---|
| `Remux\` | Saved Remux settings files (`.txt`) |
| `Transcode\` | Saved Transcode settings files (`.txt`) |
| `Completed\` | Source folders moved here after successful processing |
| `Logs\` | Per-run log files (only created in the **output** directory, not input) |

If you delete the `Remux\` or `Transcode\` folders manually, you lose your saved settings — they're regenerated on demand if you re-save from the UI, but the contents won't come back on their own.

The `Completed\` folder is safe to clean out periodically once you're confident the outputs are good. Nothing references it after the move; it's just a record.

## What's Next

- **[Reference Tables](10-Reference-Tables.md)** — Quick-reference tables for keyboard shortcuts, NVENC/QSV flags, audio bitrate options, and file suffixes.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting.md)** — Including the "Run window won't close" troubleshooting entry that ties into auto-move's cancel behavior.
- **[Remux Preferences](06b-Preferences-Remux.md)** — Where the auto-move toggle lives.
