# Part 5: File Name Corrections

This page covers the three file-name cleanup features in Transcode Tools: **Title Case Correction**, **Auto-Append Resolution**, and **Missing Year Detection**, plus the related **Extras Auto-Rename**. Their settings are in [Preferences → File Management](06d-Preferences-File-Management).

The point of all of this is to keep your library names consistent so media servers like Plex can scrape metadata cleanly. The features are cumulative — each one fixes a specific category of common rip-naming sin.

## 5.1 Why These Features Exist

Files named in [Rip](02b-Rip-Find-Name-and-Rip) already have proper names. Files from anywhere else often need cleanup. They can be:

- All lowercase (`the lord of the rings (2001)`)
- Inconsistent case (`Star Wars episode iv`)
- Missing year tags (`Inception` instead of `Inception (2010)`)
- Missing resolution suffixes (`Inception (2010).mkv` instead of `Inception (2010)-1080p.mkv`)
- Just messy from the original disc labeling

Plex (and Jellyfin, Emby, etc.) match files to their metadata databases based on naming conventions. Files that don't match can scrape wrong, fail to scrape at all, or worst of all, scrape *almost* right and end up with the wrong movie. The corrections in this app exist to head that off.

You can turn off title case correction and resolution labels in [Preferences → File Management](06d-Preferences-File-Management) if you'd rather handle naming yourself.

## 5.2 Title Case Correction

Forces consistent title-case capitalization on folder names and matching settings files. "the lord of the rings" becomes "The Lord of the Rings."

### When it runs

On folder load — every time, not just the first. The app inspects the movie folder names in your input directory and identifies any that don't match its title-case rules. (TV show names aren't checked.)

The rules:

- Each word is capitalized, except small words such as "of", "the" and "and", unless they come first or last.
- Roman numerals are uppercase: `Rocky III`.
- Words on [your list](#53-words-written-exactly-as-shown) are written exactly as they are in the list.
- Anything after the last dash, and Plex tags such as `{tmdb-120}`, are left alone.

### The review dialog

When candidate renames are found, a dialog opens listing the proposed renames with a checkbox next to each one.

This dialog is **permanent**, not first-run-only. Every time you load a folder with names that don't match title-case, you get the dialog. That's deliberate — you stay in control. You can:

- **Check individual items** to apply specific renames
- **Uncheck individual items** to skip specific renames
- **Apply** to commit the checked renames
- **Cancel** to skip everything

### What gets renamed

- **The folder**, when you apply it in the box.
- **The movie file inside**, by itself when you click the folder. It takes the folder's spelling: `the abyss (1989)-1080p.mkv` in `The Abyss (1989)` becomes `The Abyss (1989)-1080p.mkv`. Its saved settings are renamed to match.

### Disabling

Uncheck **Auto Title Case on Folder Load** in [Preferences → File Management](06d-Preferences-File-Management). This also turns off the renaming of movie files and extras (5.6). Default is **on**.

## 5.3 Words Written Exactly as Shown

Title case correction is mostly mechanical, but English title casing has a long tail of exceptions. The app handles these with a list you can edit: **Write these exactly as shown**, in Preferences.

### What's in it by default

The list ships with common audio/video terms:

`HDR, HDR10, HDR10+, UHD, SDR, SDH, DTS, AC3, EAC3, AAC, FLAC, TrueHD, Atmos, HEVC, AVC, VC1, H264, H265, REMUX, IMAX, 3D, 4K`

Any time the app sees one of these words during title-casing, it writes it exactly like this instead of "Hdr" or "Dts."

It also ships with numbers that have letters on them:

`#th, #st, #nd, #rd, #s, pt#, pt #, pt. #`

### Numbers

`#` stands for any number. `#th` turns "50Th" into `50th`, `#s` keeps `1980s`, and `pt#` turns "Pt2" into `pt2`. A space counts, so "pt 2" and "pt. 2" have entries of their own.

There's no `# st` in the list, because "110 St" is a street.

### Special-case capitalization

There are also titles that don't follow normal capitalization rules — proper nouns with internal capitals, or stylized titles that would look wrong title-cased. Examples:

- **WarGames** (1983) — internal capital, not "Wargames"
- **McDonald**, **MacGyver** and other names with a capital inside
- **iPhone** content — lowercase first letter
- **eXistenZ** (1999) — David Cronenberg loved this look
- **xXx** (2002) — yes, the Vin Diesel one

The list handles these too. Whatever capitalization you put in the list is what shows up in the rename. So adding `WarGames` to the list means the app sees "wargames" or "WARGAMES" in a folder name and renames it to `WarGames`.

### Editing the list

The list lives in [Preferences → File Management](06d-Preferences-File-Management), in one box with commas between the entries. Add, remove, modify entries as needed.

A few practical tips for managing the list:

- **Add as you go.** When you see the title case dialog about to mangle a title, cancel it, add the word to the list, then re-load the folder.
- **One entry per term.** Don't add `WarGames` and `Wargames` — the first one is the only one that'll match (the app does case-insensitive matching against the list).
- **Don't add common words.** Adding `the` or `a` won't do what you want; the title case algorithm has its own logic for connector words.
- **Entries match exact words only.** For example, `St` changes "St" but not "Street". Capitalization is ignored when matching.

### When the list grows

If you process a lot of indie/foreign/cult films, your list will probably grow over time. That's fine — there's no practical upper limit. Take a minute every few months to scan it for duplicates or things you no longer need.

## 5.4 Auto-Append Resolution

Adds a resolution suffix (like `-1080p` or `-2160p`) to filenames that don't already have one. This is the suffix Plex uses when you have multiple versions of the same title and need to disambiguate.

### When it runs

When you click a movie folder. **Movies only** (TV shows are skipped — Plex doesn't expect resolution suffixes on episode files).

The app uses ffprobe to read the actual video resolution from the main title file, then appends the appropriate label:

| Picture size | Label |
|---|---|
| About 3840 wide, or 2160 lines | `-2160p` |
| About 1920 wide, or 1080 lines | `-1080p` |
| About 1280 wide, or 720 lines | `-720p` |
| 576 lines | `-576p` |
| 480 lines | `-480p` |

Width counts because a widescreen film stored without its black bars has fewer lines than its disc: 1920×800 is still `-1080p`.

### What it skips

By default, the app skips files that already have a resolution suffix. So if your file is named `Inception (2010)-1080p.mkv`, it won't probe — it trusts the existing suffix.

There's a preference checkbox: **Always verify resolution via ffprobe** (default off). Turning it on makes the app check every file, which takes a little longer. A file whose label is wrong gets an orange ⚠; right-click it and choose **Fix Resolution Label**. With **Auto-correct resolution label on mismatch** also on, the app fixes it for you.

### Edition tags

Per Plex documentation, the resolution label comes **after** edition tags. So a director's cut at 1080p is named:

```
The Abyss (1989) {edition-Director's Cut}-1080p.mkv
```

The app understands this and places the suffix in the correct spot.

### Settings file renames

Just like with title case correction, when a video file gets a resolution suffix appended, its settings files are renamed to match.

### Disabling

Uncheck **Auto-Append Resolution to Movie Filenames** in [Preferences → File Management](06d-Preferences-File-Management).

## 5.5 Missing Year Detection

Flags folders and files that are missing a `(YYYY)` year tag in their name.

This one is **visual flag only** — there's no auto-correction. The app can't reliably guess the right year for an arbitrary movie title without external lookup, and getting it wrong causes more problems than it solves. So you get a warning and decide what to do yourself.

### What you'll see

- **Left pane** — amber ⚠ icon next to any movie folder whose name is missing `(YYYY)`. Tooltip on hover: "Missing Year Label."
- **Right pane** — same amber ⚠ icon on **main title files** that are missing the year tag. Extras files (featurettes, deleted scenes, etc.) are exempt because they don't need year tags themselves.
- **TV shows and episodes** — exempt.

The warning can't be turned off.

### What to do about it

Once flagged, just rename the folder (and main title file) yourself — right-click → Rename. The app will pick up the corrected name on next load.

If the flag is wrong (e.g., the folder *does* have a year, but in a non-standard format like `[2010]` instead of `(2010)`), rename it to the standard format. The app only recognizes the parenthesized form.

## 5.6 Extras Auto-Rename

Extras files in a movie or season folder — featurettes, deleted scenes, behind-the-scenes content — get a different treatment. They're renamed silently when you click the folder (no review dialog). This is part of title case correction, and is turned off with it.

### What gets renamed

The app finds files in your folders that match a known extras-category suffix:

- `-featurette`
- `-deleted`
- `-behindthescenes`
- `-trailer`
- `-interview`
- `-scene`
- `-short`
- `-other`

…and applies title-case to those filenames. For example:

```
the making of-featurette.mkv      →    The Making Of-featurette.mkv
deleted scenes-deleted.mkv        →    Deleted Scenes-deleted.mkv
```

Note the suffix itself is not changed — `-featurette` stays lowercase because that's the standard Plex form.

### What it skips

- **Movie files** — they follow their folder's name instead (5.2)
- **TV episode files** with `S##E##` patterns — those have their own naming rules
- **Files without recognized extras suffixes** — left alone

### No review dialog

Unlike title case correction on folder names, extras auto-rename happens silently. The thinking: extras filenames are usually generated by the ripping tool and are mechanical, so applying title case is safe and unsurprising.

In a season folder, any file that isn't named as an episode is title-cased the same way. Subfolder names inside a show's folder are too.

### Settings file renames

Matching settings files for the extra are renamed too, same as the other features.

## 5.7 Case-Only Renames and the Two-Step Workaround

This is a Windows-specific gotcha worth understanding because it explains some non-obvious behavior.

### The problem

Windows filesystems (NTFS) are **case-insensitive but case-preserving**. Two files named `wargames.mkv` and `WarGames.mkv` are *the same file* as far as Windows is concerned — you can have one or the other but not both. The system preserves whatever case you wrote, but doesn't distinguish between them.

This breaks the obvious approach to a case-only rename. If you have a folder called `wargames` and try to rename it to `WarGames`, the OS sees that as renaming a file to itself. Some tools silently no-op. Others throw a confusing error.

### How the app handles it

When the app detects that a rename is **case-only** (the new name differs from the old name only in capitalization), it does a **two-step temp rename**:

1. Rename `wargames` to a temporary name (`WarGames_tmp_rename_`)
2. Rename the temp name to `WarGames`

Each step changes the actual filename text, not just the case, so Windows treats them as real renames. The result is the correct cased name on disk.

### Why this matters

You don't normally have to think about it — the app just does the right thing. But you might notice it in two situations:

- **Brief flicker** in Explorer if you have the folder open during a case-only rename, since the folder briefly has a temp name.
- **Settings file renames** also do the two-step when the rename is case-only. If you watch the `Remux\` or `Transcode\` subfolders, you'll see the same flicker there.

If a rename fails partway through (rare — usually means another process has the folder locked), you might end up with a folder named `WarGames_tmp_rename_` on disk. If you ever see one of those, just rename it manually to whatever it should be.

## 5.8 Mode Interactions: What Runs When

The corrections behave differently depending on whether you're in **Remux** or **Transcode** mode. Here's the full breakdown.

### In Remux mode

All four features run:

| Feature | Runs in Remux mode? |
|---|---|
| Title Case Correction (folder review dialog) | ✅ Yes |
| Auto-Append Resolution | ✅ Yes |
| Missing Year Detection (visual flag) | ✅ Yes |
| Extras Auto-Rename (silent) | ✅ Yes |

The thinking: Remux is typically the **first stage** of your workflow. Files come in raw from the ripping tool, names are messy, and this is the right time to clean them up. By the time the file is ready to transcode, names should already be correct.

### In Transcode mode

Three of the four features are **suppressed**:

| Feature | Runs in Transcode mode? |
|---|---|
| Title Case Correction (folder review dialog) | ❌ Suppressed |
| Auto-Append Resolution | ❌ Suppressed |
| Missing Year Detection (visual flag) | ✅ Yes |
| Extras Auto-Rename (silent) | ❌ Suppressed |

The thinking: in Transcode mode, you're typically working with the **output of a previous Remux stage**, which means folder names should already be correct. Re-running the title case dialog would just nag you about names you already approved.

Missing year detection still runs because it's a visual flag, not an action — no harm in showing the warning.

### Load-time order

**Title Case Correction** runs first, then **Auto-Append Resolution**, so the label is added to the corrected name.

### Disabling all corrections at once

In [Preferences → File Management](06d-Preferences-File-Management), uncheck both **Auto Title Case on Folder Load** and **Auto-Append Resolution to Movie Filenames**. The app then renames nothing by itself.

## 5.9 What's Next

You've now got the full picture of the file name corrections. From here:

- **[User Preferences](06-User-Preferences)** — Where all the toggles for these features live, plus the list of words written exactly as shown.
- **[Concepts](02-Concepts)** — Section 2.1 covers the folder model and Plex naming conventions in more depth.
