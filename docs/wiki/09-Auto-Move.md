# Part 9: Auto-Move and Output Verification

This page covers two related conveniences in Transcode Tools: the **auto-move feature**, which moves finished source files to a `Completed\` subfolder after successful processing, and the **output verification scan**, which marks folders and files that already have outputs in your destination directory.

Both features exist for the same reason — to give you at-a-glance visibility into what's been processed without having to compare folder contents manually. Auto-move is the more visible of the two; verification scans run quietly in the background.

## 9.1 Auto-Move: The Basic Idea

When auto-move is enabled (the default), every successful run **moves the files it ran** into a `Completed\` subfolder of your input directory, in a folder of the same name. The move happens by itself while the next folder is being processed.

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

Your input directory is now empty (except for the `Completed\` and `Remux\` subfolders the app keeps). Anything you add to it later — newly-ripped content, for example — appears at the top level, visually distinct from work you've already finished.

### Why this is useful

The biggest win is **resumability**. If you have 50 movies to process, run 20, and stop for the day, the next time you open the app you see only the 30 that haven't been done. No mental tracking required.

It also gives you a clear audit trail. The `Completed\` folder is a record of what's been processed against this input directory, in case you ever need to verify or re-do something.

### When the move happens

A folder's files move when **all of its checked files have run**. So:

- Single movie folder, one file → move runs after that file completes
- Movie folder with extras (main + featurette + deleted scenes) → move runs after every selected extra completes
- TV season folder → move runs after every selected episode completes

If you've selected only some files in a folder, only those move. The rest stay where they are. A folder left empty is removed.

### Auto-move runs in parallel with processing

The move is asynchronous. The app starts processing the next folder immediately after dispatching the move task — it doesn't wait. On typical disks this means moves complete during the next file's processing, with no perceptible time cost.

### Files already in Completed

If `Completed\` already has a file of the same name, the app asks before the run starts. **Yes** replaces the old files as the new ones move. **No** still runs everything, but leaves those folders in the input directory.

## 9.2 Folder Colors During a Run

In the Run window, each file gets a color by how it ended, under the folder it is in:

- **Green** — done
- **Purple** — done, but the source file wasn't moved because you answered **No** to replacing files in `Completed\`
- **Yellow** — check that it plays: you kept a [short file](04-Transcode-Workflow#short-files), so part of the picture is missing (Transcode), or a [joined title](03a-Joining-Files#run-it) finished with a warning (Remux)
- **Red** — something went wrong: the file failed, its move failed, or you deleted a short file

The folder takes the color of its most serious file: red, then yellow, then purple, then green. It is **amber** for a moment while its files move. A folder with a red or yellow file opens by itself.

- **Hover over a file** for the details.
- **Right-click a file** and choose **View Log** to open its log, if [log files](06e-Preferences-Logging) are on.
- **Hover over LEGEND**, at the top right of the window, for the list of colors.

A cancelled file isn't colored. The colors replace the [checkmarks](#94-output-verification-scan) of the files that ran: a checkmark says an output file exists, maybe from an earlier run, and a color says how this run went.

After a run, **Start** becomes **Refresh**. Click it to list the folders again. What moved is gone from the list, the checkmarks are back, and the button is **Start** again.

## 9.3 Auto-Move Edge Cases

The common case (run completes successfully, folders move to `Completed\`) is what most users will see. A few edge cases worth knowing about:

### Partial failures within a folder

If a folder has several files and some fail, the good ones move and the failed ones stay. What is left in the input directory is what still needs work. When you run those again, they join the rest in `Completed\`. A short file counts as failed, even if you keep it.

To keep a folder together until every file in it succeeds, check **Disable automatic move of completed files when another in the folder fails** in [Preferences → File Management](06d-Preferences-File-Management).

### Cancelling mid-run

Clicking **Cancel** in the Run window stops the current file straight away and starts no more:

- **Folders that completed before Cancel was clicked** — their moves are already in flight or finished. They go to `Completed\` normally.
- **The folder that was in progress** — stays in place. The unfinished output file is deleted; files already finished are kept.
- **Folders not yet started** — never moved.

If a folder is still being moved, you'll see "Job cancelled. Waiting for folder moves to complete…", and the button can't be clicked until the move finishes. With no move under way it just says "Job cancelled."

### Multi-season TV shows

For TV shows, each **season** is treated as a unit. When a season's selected episodes have all run, the good ones move. If you process Seasons 1-3 of a show and episode 4 of Season 2 fails:

```
D:\MyRips\
  Breaking Bad\
    Season 02\                    ← only episode 4 is still here
  Completed\
    Breaking Bad\
      Season 01\                  ← moved
      Season 02\                  ← the other episodes
      Season 03\                  ← moved
```

Because only the files that ran are moved, you can rip a season disc by disc: each disc's episodes join the ones already in `Completed\`.

### File locks

Occasionally a file can't be moved because something has it open — Windows Explorer browsing it, an antivirus scanning it, a media player playing it. The row turns red, and the output says how many of the folder's files had moved. Nothing is lost: close the other program and move the rest yourself.

## 9.4 Output Verification Scan

The output verification scan is a quieter feature than auto-move, but it serves the same general purpose: helping you see at a glance what's already been processed.

### What you see

A small **amber checkmark** ✓ next to a folder or file label means the corresponding output already exists in your output directory.

This is independent of auto-move. The checkmark just indicates "an output file exists in the destination" — it doesn't matter when it was created or by what tool.

### When the scan runs

The scan runs in the background when the Run window opens, when you check or uncheck **Show individual files**, and when you click **Refresh** after a run. You may see checkmarks appear one after another as it goes through the list.

### What it actually checks

For each file in the input list, the scan looks for a corresponding file in the output directory at the expected output path. If it's there, the file gets a checkmark. A folder gets one when all of its files are there.

The scan doesn't compare file contents, sizes, or timestamps — it's a pure existence check. The app itself never leaves half-written files there unless you keep a short one, but a damaged file from somewhere else would still get a checkmark.

### Practical use

The checkmarks are most useful when you've worked with the same input directory multiple times. A typical pattern:

1. You process 30 movies, but you don't auto-move (preference disabled, or you ran it some time ago)
2. You come back to the same input folder later
3. The Run window opens, scan runs, checkmarks appear next to the 30 you finished
4. You select only the unchecked ones to process

It also helps when you've been combining manual and app-based work — files you remuxed by hand also get checkmarks if their outputs are in the destination directory.

## 9.5 Disabling Auto-Move

If you'd rather sources stay in place after processing, there's an opt-out checkbox in [Preferences → File Management](06d-Preferences-File-Management) labeled **Disable automatic move of completed folders**. Default is unchecked (auto-move enabled).

Common reasons to disable:

- You want to manually verify each output before considering the source "done"
- Your input is on read-only or slow storage where moves are expensive
- You keep originals in their input location for re-ripping or comparison
- You have a separate cleanup workflow that doesn't fit the `Completed\` model

When auto-move is disabled, the [output verification scan](#94-output-verification-scan) becomes the primary signal for "what's already been done." The amber checkmarks tell you which inputs have outputs without anything moving on disk.

## 9.6 The Hidden Folders the App Maintains

The app keeps a few folders of its own in your input and output directories. These are filtered out of the file tree so they don't clutter your view, but you'll see them on disk:

| Folder | Purpose |
|---|---|
| `Remux\` | Saved Remux settings files |
| `Transcode\` | Saved Transcode settings files |
| `Completed\` | Source files moved here after successful processing |
| `Logs\` | Log files for each run (in the **output** directory) |
| `Processing\` | The file being written right now, and any short files you haven't been asked about yet (in the **output** directory). Removed when the run ends |
| `Ripping\` | A disc's ripped titles, until the whole disc is done and they move into place together (in Rip's **output** directory). After a cancel they stay here for the next Rip Disc |
| `ISO\`, `Rip\` | Rip's backups and disc records (in the **Backup Directory**) |

If you delete the `Remux\` or `Transcode\` folders manually, you lose your saved settings — they're regenerated on demand if you re-save from the UI, but the contents won't come back on their own.

The `Completed\` folder is safe to clean out periodically once you're confident the outputs are good. The app only looks there to warn you before replacing a file.

## What's Next

- **[Reference Tables](10-Reference-Tables)** — Quick-reference tables for NVENC/QSV flags, audio bitrate options, and file suffixes.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting)** — Including the "Run window won't close" troubleshooting entry that ties into auto-move's cancel behavior.
- **[File Management Preferences](06d-Preferences-File-Management)** — Where the auto-move toggle lives.
