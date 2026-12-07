# Part 5: File Name Corrections

This page covers the three file-name cleanup features in Transcode Tools: **Title Case Correction**, **Auto-Append Resolution**, and **Missing Year Detection**, plus the related **Extras Auto-Rename**. They live together under **File Name Corrections** in [User Preferences](06-User-Preferences.md) and run automatically when you load a folder.

The point of all of this is to keep your library names consistent so media servers like Plex can scrape metadata cleanly. The features are cumulative — each one fixes a specific category of common rip-naming sin.

## 5.1 Why These Features Exist

When you rip a Blu-ray or DVD with MakeMKV, the resulting filenames usually need cleanup. They can be:

- All lowercase (`the lord of the rings (2001)`)
- Inconsistent case (`Star Wars episode iv`)
- Missing year tags (`Inception` instead of `Inception (2010)`)
- Missing resolution suffixes (`Inception (2010).mkv` instead of `Inception (2010)-1080p.mkv`)
- Just messy from the original disc labeling

Plex (and Jellyfin, Emby, etc.) match files to their metadata databases based on naming conventions. Files that don't match can scrape wrong, fail to scrape at all, or worst of all, scrape *almost* right and end up with the wrong movie. The corrections in this app exist to head that off.

You can disable any or all of these features in [User Preferences → File Names](06-User-Preferences.md) if you'd rather handle naming yourself.

## 5.2 Title Case Correction

Forces consistent title-case capitalization on folder names and matching settings files. "the lord of the rings" becomes "The Lord of the Rings."

### When it runs

On folder load — every time, not just the first. The app inspects all the folder names in your input directory and identifies any that don't match its title-case rules.

### The review dialog

When candidate renames are found, a dialog opens listing the proposed renames with a checkbox next to each one.

[Image: title-case-review-dialog.png]

This dialog is **permanent**, not first-run-only. Every time you load a folder with names that don't match title-case, you get the dialog. That's deliberate — you stay in control. You can:

- **Check individual items** to apply specific renames
- **Uncheck individual items** to skip specific renames
- **Apply** to commit the checked renames
- **Cancel** to skip everything

### What gets renamed

When you apply a rename, two things change:

- The folder on disk gets renamed
- Any matching `.txt` settings files (in the `Remux\` and `Transcode\` subfolders) get renamed to match

The settings file rename is important — without it, the app would lose track of which settings file corresponds to which folder.

### Disabling

There's a checkbox in [User Preferences → File Names](06-User-Preferences.md) to disable title case correction entirely. Default is **on**.

## 5.3 The Acronym List

Title case correction is mostly mechanical (capitalize the first letter of each word, lowercase the small connector words like "of" and "the" unless they're first), but English title casing has a long tail of exceptions. The app handles these via a **user-editable acronym list**.

### What's in it by default

The acronym list ships with common audio/video terms that should always be all-uppercase:

- **HDR** (High Dynamic Range)
- **UHD** (Ultra High Definition)
- **DTS** (Digital Theater Systems)
- **AAC**, **AC3**, **EAC3** (audio codecs)
- **MA**, **HD** (audio/video qualifiers)
- **IMAX**

…and similar. Any time the app sees one of these words during title-casing, it forces uppercase instead of "Hdr" or "Dts."

### Special-case capitalization

There are also titles that don't follow normal capitalization rules — proper nouns with internal capitals, or stylized titles that would look wrong title-cased. Examples:

- **WarGames** (1983) — internal capital, not "Wargames"
- **iPhone** content — lowercase first letter
- **eXistenZ** (1999) — David Cronenberg loved this look
- **xXx** (2002) — yes, the Vin Diesel one

The acronym list handles these too. Any entry in the list is treated as a literal exact match — whatever capitalization you put in the list is what shows up in the rename. So adding `WarGames` to the list means the app sees "wargames" or "WARGAMES" in a folder name and renames it to `WarGames`.

### Editing the list

The list lives in [User Preferences → File Names](06-User-Preferences.md). It's a simple editable list — add, remove, modify entries as needed.

[Image: acronym-list-preferences.png]

A few practical tips for managing the list:

- **Add as you go.** When you see the title case dialog about to mangle a title, cancel it, add the title to the acronym list, then re-load the folder.
- **One entry per term.** Don't add `WarGames` and `Wargames` — the first one is the only one that'll match (the app does case-insensitive matching against the list).
- **Don't add common words.** Adding `the` or `a` won't do what you want; the title case algorithm has its own logic for connector words.
- **Whole-word matching only.** The acronym list matches whole words, not substrings. Adding `HD` won't accidentally affect words like "shed" or "behind."

### When the list grows

If you process a lot of indie/foreign/cult films, your acronym list will probably grow over time. That's fine — there's no practical upper limit. Take a minute every few months to scan it for duplicates or things you no longer need.

## 5.4 Auto-Append Resolution

Adds a resolution suffix (like `-1080p` or `-2160p`) to filenames that don't already have one. This is the suffix Plex uses when you have multiple versions of the same title and need to disambiguate.

### When it runs

On folder load, **movies only** (TV shows are skipped — Plex doesn't expect resolution suffixes on episode files).

The app uses ffprobe to read the actual video resolution from the main title file, then appends the appropriate label:

- 720 lines of vertical resolution → `-720p`
- 1080 lines → `-1080p`
- 2160 lines → `-2160p`
- and so on

### What it skips

By default, the app skips files that already have a resolution suffix. So if your file is named `Inception (2010)-1080p.mkv`, it won't probe — it trusts the existing suffix.

There's a preference checkbox: **Always verify via ffprobe** (default off). Turning it on makes the app probe every file regardless of existing suffix, which is useful if you don't trust the original namer's accuracy. Costs a little time on folder load.

### Edition tags

Per Plex documentation, the resolution label comes **after** edition tags. So a director's cut at 1080p is named:

```
The Abyss (1989) {edition-Director's Cut}-1080p.mkv
```

The app understands this and places the suffix in the correct spot.

### Settings file renames

Just like with title case correction, when a video file gets a resolution suffix appended, any matching `.txt` settings files are renamed to match.

### Disabling

There's a checkbox in [User Preferences → File Names](06-User-Preferences.md) to disable auto-append resolution.

## 5.5 Missing Year Detection

Flags folders and files that are missing a `(YYYY)` year tag in their name.

This one is **visual flag only** — there's no auto-correction. The app can't reliably guess the right year for an arbitrary movie title without external lookup, and getting it wrong causes more problems than it solves. So you get a warning and decide what to do yourself.

### What you'll see

- **FolderNode** (left panel) — amber ⚠ icon next to any folder whose name is missing `(YYYY)`. Tooltip on hover: "Missing Year Label."
- **FileLeafNode** (right panel) — same amber ⚠ icon on **main title files** that are missing the year tag. Extras files (featurettes, deleted scenes, etc.) are exempt because they don't need year tags themselves.
- **TV episode files under a SeasonNode** — exempt. Episode files use `Show - SXXEYY` naming, not year tags.

[Image: missing-year-warning.png]

### What to do about it

Once flagged, just rename the folder (and main title file) yourself — right-click → Rename. The app will pick up the corrected name on next load.

If the flag is wrong (e.g., the folder *does* have a year, but in a non-standard format like `[2010]` instead of `(2010)`), rename it to the standard format. The app only recognizes the parenthesized form.

## 5.6 Extras Auto-Rename

Extras files in a movie or season folder — featurettes, deleted scenes, behind-the-scenes content — get a different treatment. They're auto-renamed silently on folder load (no review dialog).

### What gets renamed

The app finds files in your folders that match a known extras-category suffix:

- `-featurette`
- `-deleted`
- `-behindthescenes`
- `-trailer`
- `-interview`
- `-short`
- `-other`

…and applies title-case to those filenames. For example:

```
the making of-featurette.mkv      →    The Making Of-featurette.mkv
deleted scenes-deleted.mkv        →    Deleted Scenes-deleted.mkv
```

Note the suffix itself is not changed — `-featurette` stays lowercase because that's the standard Plex form.

### What it skips

- **Main title files** — handled by other features (resolution append, missing year detection)
- **TV episode files** with `S##E##` patterns — those have their own naming rules
- **Files without recognized extras suffixes** — left alone

### No review dialog

Unlike title case correction on folder names, extras auto-rename happens silently. The thinking: extras filenames are usually generated by the ripping tool and are mechanical, so applying title case is safe and unsurprising. If you'd rather have control, the broader Title Case Correction feature includes folder names; extras are the only category that runs without a dialog.

### Settings file renames

Matching `.txt` settings files for the extra are renamed too, same as the other features.

## 5.7 Case-Only Renames and the Two-Step Workaround

This is a Windows-specific gotcha worth understanding because it explains some non-obvious behavior.

### The problem

Windows filesystems (NTFS) are **case-insensitive but case-preserving**. Two files named `wargames.mkv` and `WarGames.mkv` are *the same file* as far as Windows is concerned — you can have one or the other but not both. The system preserves whatever case you wrote, but doesn't distinguish between them.

This breaks the obvious approach to a case-only rename. If you have a folder called `wargames` and try to rename it to `WarGames`, the OS sees that as renaming a file to itself. Some tools silently no-op. Others throw a confusing error.

### How the app handles it

When the app detects that a rename is **case-only** (the new name differs from the old name only in capitalization), it does a **two-step temp rename**:

1. Rename `wargames` to a temporary unique name (e.g., `wargames_tmp_<guid>`)
2. Rename the temp name to `WarGames`

Each step changes the actual filename text, not just the case, so Windows treats them as real renames. The result is the correct cased name on disk.

### Why this matters

You don't normally have to think about it — the app just does the right thing. But you might notice it in two situations:

- **Brief flicker** in Explorer if you have the folder open during a case-only rename, since the folder briefly has a temp name.
- **Settings file renames** also do the two-step when the rename is case-only. If you watch the `Remux\` or `Transcode\` subfolders, you'll see the same flicker for `.txt` files.

If a rename fails partway through (rare — usually means another process has the folder locked), you might end up with a folder named `wargames_tmp_<guid>` on disk. If you ever see one of those, just rename it manually to whatever it should be.

### Cross-platform note

This workaround is only needed on Windows. On Linux and macOS with case-sensitive filesystems, `wargames` → `WarGames` is a normal rename and works in one step. The app is Windows-only so this isn't an issue in practice, but worth knowing if you ever poke at the source.

## 5.8 Mode Interactions: What Runs When

The corrections behave differently depending on whether you're in **Remux** or **Transcode** mode. Here's the full breakdown.

### In Remux mode

All four features run on folder load:

| Feature | Runs in Remux mode? |
|---|---|
| Title Case Correction (folder review dialog) | ✅ Yes |
| Auto-Append Resolution | ✅ Yes |
| Missing Year Detection (visual flag) | ✅ Yes |
| Extras Auto-Rename (silent) | ✅ Yes |

The thinking: Remux is typically the **first stage** of your workflow. Files come in raw from the ripping tool, names are messy, and this is the right time to clean them up. By the time the file is ready to transcode, names should already be correct.

### In Transcode mode

Two of the four features are **suppressed**:

| Feature | Runs in Transcode mode? |
|---|---|
| Title Case Correction (folder review dialog) | ❌ Suppressed |
| Auto-Append Resolution | ❌ Suppressed |
| Missing Year Detection (visual flag) | ✅ Yes |
| Extras Auto-Rename (silent) | ✅ Yes |

The thinking: in Transcode mode, you're typically working with the **output of a previous Remux stage**, which means folder names should already be correct. Re-running the title case dialog would just nag you about names you already approved.

Missing year detection still runs because it's a visual flag, not an action — no harm in showing the warning. Extras auto-rename still runs because it's silent and idempotent (running it on already-correct names does nothing).

### Load-time order

When multiple features run on the same folder load, the order matters. The app runs them in this sequence:

1. **Title Case Correction** first (folder names, .txt files)
2. **Auto-Append Resolution** second (main title files, .txt files)
3. **Extras Auto-Rename** anytime (no conflicts with the above)
4. **Missing Year Detection** last (visual flag based on final names)

This ordering matters because title case might change a folder name from `the lord of the rings (2001)` to `The Lord of the Rings (2001)`, and resolution append needs the corrected name to find the right `.txt` settings file.

### Disabling all corrections at once

There's no master "disable all" toggle, but the individual checkboxes in [User Preferences → File Names](06-User-Preferences.md) let you disable any combination. The most common configuration for users who want to manage names themselves is:

- ❌ Title Case Correction (off)
- ❌ Auto-Append Resolution (off)
- ✅ Missing Year Detection (on — visual flag only, no harm)
- ✅ Extras Auto-Rename (on — silent and safe)

## 5.9 What's Next

You've now got the full picture of the file name corrections. From here:

- **[User Preferences](06-User-Preferences.md)** — Where all the toggles for these features live, plus the acronym list editor.
- **[Concepts](02-Concepts.md)** — Section 2.1 covers the folder model and Plex naming conventions in more depth.
- **[Logging & Troubleshooting](08-Logging-and-Troubleshooting.md)** — If a rename fails or the title case dialog acts unexpectedly, the logs will tell you why.
