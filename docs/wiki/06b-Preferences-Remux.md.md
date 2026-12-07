# Preferences: Remux

The Remux tab covers defaults and behavior options for the Remux side of the app — things that affect how mkvmerge runs, how the folder list behaves, and how the app handles existing settings files.

[Image: prefs-remux-tab.png]

## Recently Loaded Folders

The Input Directory and Output Directory dropdowns at the top of the main window keep a history of folders you've used before. This option controls **how many entries** the history holds.

A typical workflow uses two or three input/output pairs — one for new rips, one for an active library, maybe one for archive work. So a small history (5 to 10 entries) is enough for most people. If you cycle through many folders, bump it up.

When the history fills up, the oldest entries fall off as you add new ones. There's no UI for editing the history directly — pick from the dropdown to use an entry, or just type a new path to start adding fresh.

When to change this: if you're constantly typing the same paths because they keep falling off the history, increase the size. If the dropdown feels cluttered with old paths you don't use, decrease it.

## Auto-Move Toggle

This checkbox is labeled **Disable automatic move of completed folders** and defaults to **off** (meaning auto-move is on by default).

When auto-move is enabled (the default), every successful remux moves the source folder to a `Completed\` subfolder of your input directory. This happens in parallel with processing — folder N+1 starts while folder N is being moved.

When auto-move is disabled, source folders stay where they are after a successful remux.

The full details of auto-move (cancel behavior, partial-failure handling, multi-season TV) are in [Part 9](09-Auto-Move.md).

When to disable: if you want to manually verify each output before considering the source "done," or if your input folder is on read-only or slow storage where moves are expensive. If you regularly rip to one drive and want to keep the originals there for re-ripping or comparison, you'll want this off.

When to leave enabled: any workflow where "I'm done with this one, move on" is the natural progression. The Completed folder gives you a clear record of what's been processed.

## Settings File Folder Path

This shows the path where the app reads and writes the Remux `.txt` settings files (`<InputDirectory>\Remux\` by default). It's mostly informational — the path is derived from your current input directory and not user-editable in the typical sense. The real value here is the buttons next to it.

[Image: prefs-settings-folder-buttons.png]

### Browse / Open in Explorer

Opens the current Remux settings folder in Windows Explorer. Useful when you want to:

- Manually inspect the saved `.txt` files
- Back up your settings folder before a major workflow change
- Diff two different `.txt` files to see what changed
- Delete settings files in bulk (faster than right-clicking each one in the app)

### Delete Settings (with Confirmation)

A button that deletes the saved `.txt` for the currently selected file (after a confirmation prompt). The same action is available from the right-click menu on a file in the right pane — this is just a button-version of that for users who prefer mouse-driven workflows.

The confirmation prompt protects against accidental deletes. Once confirmed, the `.txt` is gone permanently — it's not moved to a recycle bin. If you delete by accident, you'll need to re-create the settings by clicking through the file again and saving.

## mkvmerge Verbose Logging

This is a checkbox that, when enabled, adds the `-v` flag to mkvmerge invocations. With `-v`, mkvmerge writes more detailed information to its output — Matroska element details, container manipulations, and additional progress information.

This setting is **gated by the master Write Log Files toggle** in the Logging tab. If logging is off, mkvmerge verbose has no effect because no logs are being written.

When to enable: when you're troubleshooting a specific remux failure or want to understand exactly what mkvmerge is doing under the hood. Verbose output makes log files larger but is invaluable when something is misbehaving.

When to leave off: most of the time. Standard logging captures everything you need for normal operation, and verbose can make log files three or four times larger.

## What's Next

- **[Encode Preferences](06c-Preferences-Encode.md)** — GPU vendor and quality flags.
- **[Logging Preferences](06e-Preferences-Logging.md)** — The master logging toggle and ffmpeg verbose options.
- **[Auto-Move](09-Auto-Move.md)** — Full details of the auto-move feature.
