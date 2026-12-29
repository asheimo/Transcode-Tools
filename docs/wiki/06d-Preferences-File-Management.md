# Preferences: File Management

How the app tidies file names, and what it does with finished files. The name corrections themselves are explained in [Part 5](05-File-Name-Corrections).

## Auto Title Case on Folder Load

Default **on**. When you choose an input folder in Remux, the app lists the movie folders whose names need title case, and you choose which to rename. The movie file and any extras are renamed too, without asking, when you click their folder.

When to turn it off: if you'd rather name everything yourself.

## Write these exactly as shown

Words the app writes exactly as they are in this list, such as `HDR` and `WarGames`. One box, with commas between the entries:

```
HDR, UHD, DTS, IMAX, WarGames, McDonald
```

- Upper and lower case don't matter when the app looks for a word, only in what it writes. `WarGames` in the list turns "wargames" and "WARGAMES" into `WarGames`.
- Entries match exact words only. For example, `St` changes "St" but not "Street".
- `#` stands for any number: `#th` writes `50th`, and `pt#` writes `pt2`.
- Small words ("of", "the") and Roman numerals are handled already, so they don't need to be here.

## Auto-Append Resolution to Movie Filenames

Default **on**. Adds `-1080p`, `-2160p` and so on to a movie's main file when it has no resolution label. TV shows are skipped.

### Always verify resolution via ffprobe (slower)

Default **off**. Checks files that already have a label too. A wrong label gets an orange ⚠; right-click the file and choose **Fix Resolution Label**.

When to turn it on: if you don't trust the labels in a library you got from somewhere else.

### Auto-correct resolution label on mismatch

Default **off**. Fixes wrong labels by itself instead of marking them. Only works with the setting above on.

## Disable automatic move of completed folders

Default **off**, which means finished files are moved:

- In **Remux** and **Transcode**, the files that ran move to a `Completed\` folder inside the input directory. See [Part 9](09-Auto-Move).
- In **Rip**, a finished disc's backup moves to `Completed\` inside the Backup Directory.

When to turn it on: if you want your source files to stay where they are.

### Disable automatic move of completed files when another in the folder fails

Default **off**, which means that when a file fails in Remux or Transcode, the good files in its folder still move and only the failed one stays.

When to turn it on: if you want a season or a movie's extras to stay together until every file has succeeded. The setting above turns off every move, so it also clears this one and greys it out.

## What's Next

- **[Logging Preferences](06e-Preferences-Logging)**
- **[File Name Corrections](05-File-Name-Corrections)** — Full reference for what these features do.
