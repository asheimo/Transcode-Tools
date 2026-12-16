# Preferences: Logging

The Logging tab controls whether and how the app writes log files for runs. Logging is essential for troubleshooting, useful for audit trails, and configurable enough that you can dial in exactly the verbosity you want.

The tab is structured around a master **Write Log Files** toggle with a verbose option for each of Remux, Transcode and Rip. Each verbose toggle is gated by the master switch, so disabling logging globally also disables verbose modes regardless of their individual states.

## Write Log Files (Master Toggle)

A checkbox that controls whether *any* logs are written. Default is **off**.

When enabled, every Remux or Transcode run writes log files to a timestamped session folder under your output directory:

```
<OutputDirectory>\Logs\yyyyMMdd_HHmmss\<FolderName>\<FileName>.log
```

Rip writes one folder per disc instead, `<BackupDirectory>\Logs\<disc>\`, with a file each for the backup, reading the titles, naming, the player and ripping.

Each log starts with a timestamped header, includes the full command that was run, and contains the program's output. Progress lines (the constantly-updating `frame=... time=... fps=...` ffmpeg output) are stripped to keep logs readable.

When disabled, no log files are written. The Run window has no **View Log** then.

When to enable: if something isn't working, or if you want a record of each run. Ordinary logs are small.

## Remux: mkvmerge Verbose Logging

A checkbox under the Remux sub-section that adds `-v` to mkvmerge invocations. Default is **off**.

With `-v`, mkvmerge raises its verbosity to level 2 and adds Matroska element detail to the log file. The output includes information about every track read, every track written, container manipulations, and additional progress detail.

This setting is **gated by Write Log Files** — disabling the master switch makes this checkbox have no effect.

When to enable: you're investigating a specific remux failure, you want to verify exactly what tracks mkvmerge sees in a problem source, or you're debugging metadata issues (subtitle titles not preserving, default flags not landing where you expect).

When to leave off: most operations. Standard mkvmerge logs already capture everything you need for typical work, and verbose roughly triples log file size.

## Transcode: ffmpeg Verbose Logging

A checkbox under the Transcode sub-section. Default is **off**.

When enabled, ffmpeg runs without `-stats` (the constantly-updating progress line in the terminal) and writes much more detail to the log file. The Run window shows an animated text ticker while encoding so you have visual feedback that something's happening:

> Processing… [---- ] Details in log file

The ticker clears on completion.

This is the verbose mode you'll reach for when investigating encode quality issues, looking for warning messages from filters, or trying to understand why an encode is failing at a specific frame.

This setting is **gated by Write Log Files** — same as the mkvmerge verbose option.

### ffmpeg Log Level Dropdown

A sub-option that controls the verbosity of ffmpeg's own logging when verbose is enabled. Defaults to **verbose**.

Options, from least to most verbose:

- **warning** — only warnings and errors
- **info** — adds informational messages (filter init, codec init, etc.)
- **verbose** — the default; adds frame-level decisions
- **debug** — full debug output including internal state

Each step up roughly doubles log size. Most troubleshooting can be done at `verbose`. Drop to `info` if logs are too noisy, jump to `debug` if you're chasing a specific bug and need every detail.

The dropdown only matters when verbose logging is on.

## Rip Verbose Logging

A checkbox under the Rip sub-section. Default is **off**. Adds everything MakeMKV reports, the player's steps, and the logs of the Blu-ray library (`bd_debug.log`) and the player (`vlc.log`).

When to enable: a disc won't read, or its menus don't play properly.

## Folder History Size

How many folders the dropdowns in the main window remember. Default **6**. When the list is full, the oldest drops off.

To empty a list, use **File → History**.

## Verbose Mode UI Behavior

A subtle but useful detail: when ffmpeg verbose logging is enabled, the Run Transcode window's output behavior changes.

**Without verbose:**

- ffmpeg's `-stats` line streams into the Run window in real time
- You see frame counts, fps, time elapsed, bitrate updating live
- The window output is busy but informative at a glance

**With verbose:**

- All ffmpeg output goes to the log file instead
- The Run window shows the animated ticker (`Processing… [---- ]`)
- Less visual noise; you have to open the log to see encode progress in detail

This is intentional. Verbose ffmpeg output can produce hundreds of lines per second, which would overwhelm the Run window's text display and slow down the UI. The ticker is a compromise: you know it's working, but the firehose of data goes to disk where it's actually useful.

## Reading Log Files

Remux and Transcode logs live at `<OutputDirectory>\Logs\<timestamp>\<FolderName>\<FileName>.log`. Open them in any text editor — they're plain text. Notepad works in a pinch; Notepad++, VS Code, or any modern editor handles them better, especially for verbose logs that can be many megabytes.

To get there from the app, right-click in the Run window's **OUTPUT** pane after a run and choose **View Log**. For a disc, right-click it in Rip's disc list and choose **View Log**.

For full troubleshooting workflows including reading ffmpeg's specific error patterns, see [Part 8](08-Logging-and-Troubleshooting).

## How Settings Combine

For Remux and Transcode:

| Write Log Files | Remux Verbose | Transcode Verbose | Result |
|---|---|---|---|
| ❌ | (any) | (any) | No logs written. Verbose toggles have no effect. |
| ✅ | ❌ | ❌ | Standard logs. |
| ✅ | ✅ | ❌ | Standard transcode logs; verbose remux logs (mkvmerge `-v`). |
| ✅ | ❌ | ✅ | Standard remux logs; verbose transcode logs (ffmpeg verbose + ticker UI). |
| ✅ | ✅ | ✅ | Verbose for both. Maximum detail. |

The verbose toggles are independent — turning on one doesn't affect the others.

## What's Next

- **[Tool Paths](06a-Preferences-Tool-Paths)** — Where the tools live.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting)** — The companion page on actually using logs to diagnose problems.
- **[Auto-Move](09-Auto-Move)** — How auto-move interacts with logs (the Logs folder is excluded from the file tree).
