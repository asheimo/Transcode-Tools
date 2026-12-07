# Part 3: Remux Workflow

This is the full walkthrough of the Remux side of the app. The [Quick Start](01-Quick-Start.md) gave you the abbreviated version; this is the same workflow with all the options explained. If you haven't read [Concepts](02-Concepts.md) yet, do that first — it covers the folder model and what settings files actually are.

## 3.1 Selecting Input and Output Folders

The two dropdowns at the top of the main window — **Input Directory** and **Output Directory** — drive everything else.

[Image: input-output-fields.png]

Both are dropdowns with **history**: once you've used a folder, it stays in the list for next time. The size of the history is configurable in [User Preferences → Remux](06-User-Preferences.md). If you have a small handful of folders you cycle between, this saves a lot of clicking.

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

A few subfolders the app creates automatically inside the input directory and ignores in the file tree: `Remux\` (settings files), `Transcode\` (settings files), `Completed\` (auto-moved sources), and `Logs\` (per-run logs). You'll see these on disk but the app's folder list won't show them.

## 3.2 The Folder List and File Tree

Once both directories are set, the **left pane** shows your folders and the **right pane** shows the contents of whichever folder you click.

[Image: folder-list-and-tree.png]

### The folder list (left pane)

This is just the list of folders in your input directory. Click one to load its contents into the right pane.

A few visual cues you'll see in this list:

- **Amber ⚠ icon** next to a folder name — the folder is missing a `(YYYY)` year label in its name. The app flags it visually but doesn't auto-correct. Hover for the tooltip "Missing Year Label."
- **Color flashes during runs** — when you run a remux, folders flash amber while in progress, then green on success or red on failure. (Covered in 3.9 below.)

You can resize the left pane with the **three-dot grip handle** between it and the right pane. The split saves with your preferences.

You can also right-click a folder for additional options — folder rename being the most useful (covered in 3.10).

### The file tree (right pane)

The right pane shows the contents of whichever folder you've selected, organized by type:

- **Main title** at the top — the actual movie or episode file
- **Featurettes**, **Deleted scenes**, **Behind-the-scenes**, **Interviews**, etc. — extras grouped by their filename suffix
- **Other** — anything that doesn't match a known category

For TV shows, this hierarchy gets one extra level: **Show** → **Season** → **Episodes**.

[Image: tv-show-tree.png]

Click any individual file to load its tracks into the bottom panels.

### Show Files mode

There's a toggle (somewhere in the toolbar — confirm and adjust this line if needed) that switches between showing folders or showing individual files in the file tree. Folder mode is faster for batch operations; file mode lets you inspect or set settings on individual extras.

## 3.3 The Video, Audio, and Subtitle Panels

When you click a file in the right pane, the bottom of the window populates with three tables, one for each track type. ffprobe analyzes the file in the background and pulls in everything it finds.

[Image: track-panels-populated.png]

### Video panel

In Remux mode, the video panel is **read-only and informational**. There's nothing to configure here — remux always copies the video stream through unchanged. You're just seeing what's in the source: codec, resolution, frame rate, color space, and any flags ffprobe found.

A few things you might see highlighted in the **Track Info** column:

- **Purple** background — interlaced source. Won't matter for remux (the field order is preserved as-is), but flagged in case you want to deinterlace on the transcode side.
- **Amber** background — Dolby Vision detected. Important to know about because DoVi has special handling on the transcode side (it can only be copied, not re-encoded).
- **Blue** background — HDR10+ dynamic metadata detected. Currently flagged for identification only (passthrough is a known limitation).

These visual indicators carry through to the transcode side. They're informational here.

### Audio panel

The audio panel is where most of the per-file work happens. Each row is one audio track from the source.

By default in Remux mode, **audio tracks start unchecked** — the opposite of subtitles (more on that below). This is deliberate: Blu-rays often ship with eight or more audio tracks, and you almost never want all of them.

Per-track controls:

- **IsSelected** checkbox — include this track in the output
- **Default** checkbox — this track plays automatically when the file opens (only one default per type)
- **Order** — drag rows up or down to control the order they appear in the output. The default flag and the order together determine which track plays first in most players. (Drag is disabled when fewer than 2 tracks are selected — it'd be a no-op.)

The Format and Bit Rate columns are display-only in Remux mode. You can't change track formats with a remux — that's transcode's job.

### Subtitle panel

The subtitle panel works similarly to audio, with two important differences:

- **Subtitles default to ALL checked.** Subtitle data is small and you usually do want them all. Uncheck the ones you don't want.
- **Forced** checkbox — marks a track as containing only forced narrative captions (alien dialogue, on-screen text, etc.). This is in addition to the Default checkbox.

There's also a **Title** column for subtitles. This is the human-readable name the player shows in its track menu, like "English [SDH]" or "Director's Commentary." More on this in 3.6.

## 3.4 Reordering Tracks

Both the Audio and Subtitle panels let you reorder tracks by dragging rows. The order in the panel is the order they'll appear in the output file.

This matters because most players use **track order plus the Default flag** to pick which track plays first. If you want your English Atmos track to be the default, the cleanest result is usually:

1. Move it to the top of the audio list
2. Tick its Default checkbox

Drag-to-reorder is disabled when fewer than 2 tracks are selected — there's nothing meaningful to reorder. The cursor won't change when you hover, which is your visual hint that drag is currently inactive.

## 3.5 Default and Forced Flags

The **Default** flag tells the player "play this one automatically." Both audio and subtitle tracks have one. There can only be one default per track type per file.

The **Forced** flag (subtitles only) tells the player "this track is just forced narrative captions, not a full subtitle track." Used in combination with the Default flag, this is how players know to show alien dialogue subtitles automatically without showing the full English subtitles all the time.

The flags in the panels start out reflecting whatever was set in the source file. Change them however you want; they get baked into the new file's mkvmerge command.

A couple of common patterns:

- **English audio default, no subtitle default, English forced subtitle marked Default + Forced** — for content where subtitles are only needed for foreign-language passages
- **English audio default, English SDH subtitle default** — for accessibility-first setups
- **No defaults at all** — let the player pick based on user preferences

## 3.6 Subtitle Track Titles

Each subtitle track has a **Title** column showing its human-readable name (e.g., "English [SDH]", "Director's Commentary").

[Image: subtitle-title-column.png]

The title is what your media player displays in its track-selection menu. ffprobe pulls it from the `tags.title` field on load, so well-tagged source files come in with sensible names already. For files that don't have titles set, you can add or edit them yourself.

To edit a subtitle title, **right-click the row** and choose **Edit Title** (confirm and adjust this line if needed). A modal dialog opens; type the new title and click OK.

[Image: edit-subtitle-title-dialog.png]

Audio track titles are display-only for now — editing isn't yet supported on the audio side. (It's on the backlog.)

A note on persistence: subtitle titles you set during remux carry through to the transcode side automatically because `-c:s copy` preserves the Matroska Name element that mkvmerge writes. Set the title once at remux and it stays correct through your whole pipeline.

## 3.7 Previewing Tracks

Sometimes it's hard to tell from track metadata alone whether a track is what you think it is. The right-click menu on a track row gives you preview options (confirm and adjust this line if needed):

- **Open in mpv** — launches mpv pre-loaded to the file with the selected track active. Good for quickly auditioning audio dubs or checking subtitle content.
- **Open in Subtitle Edit** — launches Subtitle Edit on the file, where you can browse subtitle content and look for full vs. forced tracks.
- **Open folder in Explorer** — opens the source folder in Windows Explorer if you need to fix a file at the OS level.

These options require the corresponding tools to be installed and configured in [User Preferences → Tool Paths](06-User-Preferences.md). If a tool isn't configured, the menu item is disabled.

## 3.8 Saving Settings

Once you've got the file the way you want it, click **Save Remux Settings**. Three things happen:

1. A `Remux\` folder is created in your input directory (if it doesn't already exist), with a subfolder for the movie and a `.txt` file inside it containing the mkvmerge command.
2. The file's title in the right pane turns **green**, signaling that this file has saved settings.
3. The file is now eligible to be processed when you click Run Remux.

You don't have to save settings for every file. Files without saved settings will still be **copied through** to the output during a run — they just don't get any track changes. So the typical pattern is: save settings for the few files that need cleanup, leave the rest alone.

### Visual indicators worth knowing about

The app does a few things to help you spot when something doesn't match expectations:

- **Green file titles** — file has saved settings.
- **Amber warning** in the View Command output — your current UI selections differ from what's in the saved settings file. This shows up when you load a file that already has saved settings, then change something in the UI without re-saving. It's a "did you mean to do that?" reminder.
- **Settings mismatch column** in the video table — the saved file uses a preset or quality flag setting different from your current default in [User Preferences](06-User-Preferences.md). Useful for catching "I changed my defaults six months ago and forgot this old settings file uses the old values." DoVi files are exempt (they always copy, so quality flags don't apply).

These mostly come into play when you re-open old work, not when you're saving fresh. Don't worry about them on first pass.

### View Command

There's a **View Command** option (somewhere in the UI — confirm and adjust this line if needed) that shows you the actual mkvmerge invocation that will be run. Useful for double-checking your work before committing, or for debugging if a run produces unexpected output. It always shows the command built from your current UI state, even if you haven't saved yet.

## 3.9 Running the Remux

When you're ready to process files, go to **File → Run Remux**. A new window opens listing the files in your input directory, with checkboxes for selection.

[Image: run-remux-window.png]

### Selecting files to run

Right-click in the list and choose **Select All**, or check individual rows. Files with saved settings show a colored marker (green) so you can see at a glance which ones have customized settings vs. which will run with defaults. For TV shows, you can select at the show level, the season level, or per-episode.

A small **amber checkmark** ✓ next to a folder or file label means the corresponding output file already exists in the output directory. The app does an async background scan when the Run window opens (and when you toggle Show Files mode) to compare input against output. It's a "you already did this one" hint — useful for resumed work.

### Starting the run

Click **Start Remux**. The right side of the window streams the live output as each file processes. Each file's command is printed before processing starts, with a blank line separator, so you can see exactly what's about to run.

When everything finishes, the window logs **Job Completed**. (Note: this isn't always the very last line in the window — that's a known minor display quirk.)

### Live status during the run

A few things happen visually as files process:

- **Folder/file labels flash amber** while a folder is in progress
- **Green** when the folder finishes successfully
- **Red** if a folder fails
- For TV shows, the colors apply at the show level too — multi-season runs color the show row based on overall status

[Image: run-window-color-flashes.png]

### Auto-move on success

By default, when a folder's files all process successfully, the source folder is moved into a `Completed\` subfolder of your input directory. This happens **in parallel with processing** — folder N+1 starts while folder N is being moved.

This is so you can see at a glance what's been processed and what's left. If you'd rather the source files stay where they are, there's an opt-out checkbox in [User Preferences → Remux](06-User-Preferences.md) (**Disable automatic move of completed folders**) — defaults off.

The full details of auto-move (cancel behavior, partial-failure handling, the interaction with the `Logs\` folder) are covered in [Part 9](09-Auto-Move.md).

### Logs

Every run writes log files to `<OutputDirectory>\Logs\yyyyMMdd_HHmmss\<FolderName>\<n>.log`. Each log starts with a timestamped header, includes the full command that was run, and contains the program's output. Progress lines are stripped from the saved log so it's not full of noise.

When logging is enabled, the right-click menu on a folder includes **View Log**, which opens that folder's session log directory in Explorer. (The option is hidden when logging is disabled.)

For verbose logging options (mkvmerge `-v` and ffmpeg log levels), see [Part 8](08-Logging-and-Troubleshooting.md).

### Cancelling a run

There's a **Cancel** button in the Run window. When clicked, it stops new files from starting but lets the current file finish.

The exact message you see depends on your auto-move setting:

- **Auto-move disabled** — "Job cancelled."
- **Auto-move enabled** — "Job cancelled. Waiting for folder moves to complete…" (the Close button is disabled until any in-flight folder moves finish)

The MainWindow folder tree refreshes when the Run window closes, so the auto-moved folders disappear from the list.

## 3.10 Right-Click Context Menus

A few useful actions live on right-click menus throughout the UI. Worth knowing about because they're not always obvious from the toolbar:

- **In the folder list (left pane)** — right-click a folder for a **Rename** option. Renames both the folder on disk and any matching `.txt` settings files. Case-only renames (e.g., `lord of the rings` → `Lord of the Rings`) are handled correctly via a two-step temp rename, since Windows is case-insensitive.
- **In the file tree (right pane)** — right-click a file for **Rename**, **Edit Subtitle Title** (subtitle rows in the lower panels), and the preview options listed in 3.7.
- **In the file tree, when a file has saved settings** — right-click adds an option to **delete the saved settings** (with a confirmation prompt before anything is removed).
- **In the Run window** — right-click in the file list for **Select All** and **Deselect All**.
- **In the Run window, after logging is enabled** — right-click a folder for **View Log**, which opens that session's log directory.

(The exact wording of menu items will vary slightly from what's written here — confirm and adjust as needed.)

## 3.11 What's Next

You've now got the full picture of remuxing. From here:

- **[Transcode Workflow](04-Transcode-Workflow.md)** — The same level of detail for the transcode side, where the file size savings happen.
- **[File Name Corrections](05-File-Name-Corrections.md)** — If your folder names need cleanup, this is where the title case, resolution append, and missing year features are explained.
- **[Auto-Move and Output Verification](09-Auto-Move.md)** — The full story on the `Completed\` folder, the color flashes, and the output checkmarks.
