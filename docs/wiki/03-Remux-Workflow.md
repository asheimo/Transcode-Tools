# Part 3: Remux Workflow

This is the full walkthrough of the Remux side of the app. The [Quick Start](01-Quick-Start) gave you the abbreviated version; this is the same workflow with all the options explained. If you haven't read [Concepts](02-Concepts) yet, do that first — it covers the folder model and what settings files actually are.

## 3.1 Selecting Input and Output Folders

The two dropdowns at the top of the main window — **Input Directory** and **Output Directory** — drive everything else.

Click a button to choose a folder. Both have dropdowns with **history**: once you've used a folder, it stays in the list for next time. The size of the history is set in [Preferences → Logging](06e-Preferences-Logging). If you have a small handful of folders you cycle between, this saves a lot of clicking.

### What Input Directory expects

The input directory is the folder *containing* your movie/show folders, not a movie folder itself. Worth repeating because it's the most common stumbling point:

```
D:\MyRips\                          ← input directory
  Beetlejuice (1988)\               ← these are what populate the folder list
    Beetlejuice (1988).mkv
    Theatrical Trailer-trailer.mkv
    Deleted Scenes-deleted.mkv
    The Making Of-featurette.mkv
  The Lord of the Rings (2001)\
    The Lord of the Rings (2001).mkv
```

The filename suffixes (`-trailer`, `-deleted`, `-featurette`, `-behindthescenes`, etc.) are how the app categorizes extras in the file tree. Plex and other media servers use the same convention. The main title file gets no suffix.

When you set the input, the **left pane** fills with the folder names found inside. If the left pane is empty, your input directory is probably pointed one level too deep.

### What Output Directory does

The output directory is just where finished remuxes go. The app creates a mirror folder structure inside it as files are processed. An empty folder is the cleanest starting point, but pointing at an existing library works too.

The app keeps some folders of its own: `Remux\`, `Transcode\` (settings files) and `Completed\` (files already run) in the input directory, and `Logs\` and `Processing\` (the file being written right now) in the output directory. You'll see these on disk but the app's folder list won't show them.

## 3.2 The Folder List and File Tree

Once both directories are set, the **left pane** shows your folders and the **right pane** shows the contents of whichever folder you click.

### The folder list (left pane)

This is just the list of folders in your input directory. Click one to load its contents into the right pane.

A few visual cues you'll see in this list:

- **Amber ⚠ icon** next to a folder name — the folder is missing a `(YYYY)` year label in its name. The app flags it visually but doesn't auto-correct. Hover for the tooltip "Missing Year Label."

You can resize the left pane with the **three-dot grip handle** between it and the right pane.

Right-click a movie folder to **Rename** it (covered in 3.10).

### The file tree (right pane)

The right pane shows the contents of whichever folder you've selected, organized by type:

- **Main title** at the top — the actual movie or episode file
- **Featurettes**, **Deleted scenes**, **Behind-the-scenes**, **Interviews**, etc. — extras grouped by their filename suffix

A file whose ending the app doesn't know is listed at the top, like a main title.

For TV shows, click the season in the left pane; its episodes are listed on the right. Files that sit in the show's own folder, such as extras, are under **Not in a season**.

Click any individual file to load its tracks into the bottom panels.

If a title comes in parts, you can make them one file. See [Joining Files](03a-Joining-Files). If one file holds several videos, you can make each its own file. See [Splitting Files](03b-Splitting-Files).

## 3.3 The Video, Audio, and Subtitle Panels

When you click a file in the right pane, the bottom of the window populates with three tables, one for each track type. ffprobe analyzes the file in the background and pulls in everything it finds.

### Video panel

In Remux mode, the video panel is **read-only and informational**. There's nothing to configure here — remux always copies the video stream through unchanged. You're just seeing what's in the source: format, resolution and frame rate.

(Transcode mode marks interlaced, Dolby Vision and HDR10+ sources with colors. See [Part 7](07-HDR-and-Special-Cases).)

### Audio panel

The audio panel is where most of the per-file work happens. Each row is one audio track from the source.

In Remux mode, **audio tracks start unchecked** (a file's only audio track is checked for you). This is deliberate: Blu-rays often ship with eight or more audio tracks, and you almost never want all of them.

Per-track controls:

- **The checkbox** on the left — include this track in the output. At least one audio track must be checked.
- **Order** — drag rows up or down to set the order they appear in the output. (Drag is disabled when fewer than 2 tracks are checked.)

The **Default** column shows whether the source marks the track as the one to play first. It can't be changed.

The other columns are display-only too. You can't change track formats with a remux — that's transcode's job.

### Subtitle panel

The subtitle panel works the same way: tracks start unchecked, check the ones you want, drag to change the order. With nothing checked, the output has no subtitles.

**Default** and **Forced** show how the source marks each track. A forced track holds only the lines everyone needs, such as alien dialogue or on-screen text. They can't be changed.

There's also a **Title** column for subtitles. This is the human-readable name the player shows in its track menu, like "English [SDH]" or "Director's Commentary." More on this in 3.6.

## 3.4 Reordering Tracks

Both the Audio and Subtitle panels let you reorder tracks by dragging rows. The order in the panel is the order they'll appear in the output file.

This matters because most players use the **Default flag, then the track order,** to pick which track plays first.

## 3.5 Default and Forced Flags

The **Default** flag tells the player "play this one automatically." Both audio and subtitle tracks have one.

The **Forced** flag (subtitles only) tells the player "this track is just forced narrative captions, not a full subtitle track." This is how players know to show alien dialogue subtitles automatically without showing the full English subtitles all the time.

The app shows these flags but can't change them yet: each track you keep has the flags it had in the source. If the source's default audio track isn't one you keep, none of the kept tracks is marked as default, and most players play the first one. So put the one you want first.

## 3.6 Subtitle Track Titles

Each subtitle track has a **Title** column showing its human-readable name (e.g., "English [SDH]", "Director's Commentary").

The title is what your media player displays in its track-selection menu. ffprobe pulls it from the `tags.title` field on load, so well-tagged source files come in with sensible names already. For files that don't have titles set, you can add or edit them yourself.

To edit a subtitle title, **right-click the row** and choose **Edit Title…**. A small window opens; type the new title and click OK.

Audio track titles are display-only for now — editing isn't yet supported on the audio side. (It's on the backlog.)

A note on persistence: subtitle titles you set during remux carry through to the transcode side automatically because `-c:s copy` preserves the Matroska Name element that mkvmerge writes. Set the title once at remux and it stays correct through your whole pipeline.

## 3.7 Previewing Tracks

Sometimes it's hard to tell from the table alone whether a track is what you think it is. Three buttons at the bottom of the window help:

- **Play** — plays the selected file in the app. **Audio** and **Subtitles** lists switch between its tracks, and there is a seek bar and a volume control. Space pauses, Left and Right skip 10 seconds, Esc closes the window. It also closes by itself when the file ends. While a file is open there, Windows won't let you rename it.
- **Open in SubtitleEdit** — opens the file in Subtitle Edit, where you can read through a subtitle track. Greyed out until Subtitle Edit is set in [Preferences → Tool Paths](06a-Preferences-Tool-Paths).
- **Open Folder in Explorer** — opens the source folder.

## 3.8 Saving Settings

Once you've got the file the way you want it, click **Save Remux Settings**. Three things happen:

1. A `Remux\` folder is created in your input directory (if it doesn't already exist), with a subfolder for the movie and a settings file inside it holding your choices.
2. The file's title in the right pane gets a **green** background.
3. **View Command** becomes available for the file.

You don't have to save settings for every file. Files without saved settings will still be **copied through** to the output during a run — they just don't get any track changes. So the typical pattern is: save settings for the few files that need cleanup, leave the rest alone.

### Visual indicators worth knowing about

The app does a few things to help you spot when something doesn't match expectations:

- **Green file titles** — file has saved settings.
- **Red file titles** — the saved settings can't be used. Point at the file to see why, then save them again.
- **Amber warning** in the View Command window — your current UI selections differ from what's in the saved settings file. This shows up when you load a file that already has saved settings, then change something in the UI without re-saving. It's a "did you mean to do that?" reminder.

These mostly come into play when you re-open old work, not when you're saving fresh. Don't worry about them on first pass.

### View Command

The **View Command** button, next to Save, shows you the mkvmerge command for the file. It needs an Output Directory, and the file must have saved settings. Useful for double-checking your work before committing, or for debugging if a run produces unexpected output. It always shows the command for the choices on the screen, even if you've changed them since saving.

## 3.9 Running the Remux

When you're ready to process files, go to **File → Run Remux**. A new window opens listing the files in your input directory, with checkboxes for selection.

### Selecting files to run

Check the folders you want, or **Select All**. For TV shows, check the seasons, and **Not in a season** for files in the show's own folder.

Check **Show individual files** to see the files in each folder and choose between them. A file with saved settings has a green box, one without has a white box. A red box means its saved settings can't be used until you save them again; those files can't be checked.

A small **amber checkmark** ✓ next to a folder or file label means the output already exists in the output directory. A folder gets one when all of its files are there. It's a "you already did this one" hint — useful for resumed work.

### Starting the run

Click **Start**. If some of the output files already exist, the app lists them and asks first: **Continue** replaces them, **Cancel** runs nothing.

The right side of the window streams the live output as each file processes. Each file's command is printed before processing starts, with a blank line separator, so you can see exactly what's about to run.

Each file is written to a `Processing\` folder first, and moved into place only when it finishes cleanly. So a failed or cancelled file never leaves half a file behind. Windows can go to sleep during a long run. See [Before a long job](01-Quick-Start#before-a-long-job). If the app closes during a run, it [offers to continue](08-Logging-and-Troubleshooting#the-app-closed-before-a-job-finished) the next time you start it.

When everything finishes, the window says **--- Complete ---**.

### Live status during the run

Each file, and the folder it is in, gets a color by how it ended: **green** for done, **purple** if the source file wasn't moved by choice, **red** if something went wrong. Hover over a file for the details, or over **LEGEND** for the list of colors. After the run, **Start** becomes **Refresh**, which lists the folders again. [Part 9](09-Auto-Move#92-folder-colors-during-a-run) has the details.

### Auto-move on success

By default, when a folder's files have all run, the ones that succeeded are moved to a `Completed\` subfolder of your input directory, while the next folder is being processed.

This is so you can see at a glance what's been processed and what's left. If you'd rather the source files stay where they are, check **Disable automatic move of completed folders** in [Preferences → File Management](06d-Preferences-File-Management).

The full details of auto-move (cancel behavior, partial-failure handling, the interaction with the `Logs\` folder) are covered in [Part 9](09-Auto-Move).

### Logs

With **Write Log Files** turned on in [Preferences → Logging](06e-Preferences-Logging) (it starts off), every run writes a log per file to `<OutputDirectory>\Logs\yyyyMMdd_HHmmss\<FolderName>\<FileName>.log`. Each log starts with a timestamped header, includes the full command that was run, and contains the program's output. Progress lines are stripped from the saved log so it's not full of noise.

To open the logs, right-click in the Run window's **OUTPUT** pane after a run and choose **View Log**. It opens that run's log folder in Explorer.

For verbose logging options (mkvmerge `-v` and ffmpeg log levels), see [Part 8](08-Logging-and-Troubleshooting).

### Cancelling a run

During a run the **Close** button becomes **Cancel**. It stops the current file straight away and starts no more. The unfinished file is deleted; files already finished are kept.

The output says "Job cancelled." If a finished folder is still being moved to `Completed\`, it says "Job cancelled. Waiting for folder moves to complete…" instead, and the button is disabled until the move is done.

The main window's folder list refreshes when the Run window closes, so moved folders disappear from it.

## 3.10 Right-Click Context Menus

A few useful actions live on right-click menus:

- **A movie folder (left pane)** — **Rename**. Renames the folder on disk and its settings folders.
- **A file (right pane)** — **Rename** (renames the file and its settings file), **Delete Settings File** (asks first), **Open Settings Folder**, and **Fix Resolution Label** when the file's resolution label is wrong.
- **Several files (right pane)** — **Join** makes them one title. A joined title also has **Preview Join** and **Separate**, and its parts have **Clear Cuts**. See [Joining Files](03a-Joining-Files).
- **One file (right pane)** — **Split** makes several files from it. A split file also has **Change Type** and **Undo Split**, and its rows have **Leave Out**, **Combine with Above** and **Change Type**. See [Splitting Files](03b-Splitting-Files).
- **A subtitle row** — **Edit Title…**
- **The Run window's OUTPUT pane** — **View Log**, when logging is on.

## 3.11 What's Next

You've now got the full picture of remuxing. From here:

- **[Joining Files](03a-Joining-Files)** — Make one file from a title that comes in parts.
- **[Splitting Files](03b-Splitting-Files)** — Make several files from one that holds several videos.
- **[Transcode Workflow](04-Transcode-Workflow)** — The same level of detail for the transcode side, where the file size savings happen.
- **[File Name Corrections](05-File-Name-Corrections)** — If your folder names need cleanup, this is where the title case, resolution append, and missing year features are explained.
- **[Auto-Move and Output Verification](09-Auto-Move)** — The full story on the `Completed\` folder, the folder colors, and the output checkmarks.
