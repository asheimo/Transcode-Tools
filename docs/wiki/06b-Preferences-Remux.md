# Preferences: Remux

Two boxes of extra command-line options. The defaults are right for nearly everyone.

## MKVMerge Options

Added to every mkvmerge command. Default:

```
--no-buttons --no-attachments
```

- **--no-buttons** — leaves out DVD menu button tracks.
- **--no-attachments** — leaves out attached files, such as cover pictures and fonts.

When to change this: some subtitles, mostly in anime (ASS/SSA), need the fonts attached to the file. Remove `--no-attachments` to keep them.

The [mkvmerge documentation](https://mkvtoolnix.download/doc/mkvmerge.html) lists every option.

## RoboCopy Defaults

Files without saved settings are copied with Windows' `robocopy`, using these options. Default:

```
/is /njs /ndl /nc /ns
```

- **/is** — copies a file even if the same one is already there.
- **/njs /ndl /nc /ns** — keep the output short.

## Remux settings on other tabs

- **mkvmerge Verbose Logging** is on the [Logging](06e-Preferences-Logging) tab.
- **Folder History Size**, how many folders the dropdowns remember, is on the [Logging](06e-Preferences-Logging) tab too.
- **Disable automatic move of completed folders** is on the [File Management](06d-Preferences-File-Management) tab.

## What's Next

- **[Encode Preferences](06c-Preferences-Encode)** — GPU vendor and quality flags.
- **[Remux Workflow](03-Remux-Workflow)**
