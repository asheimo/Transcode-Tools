# Preferences: File Names

The File Names tab gathers the toggles for the file-name correction features and the editable acronym list. The features themselves are explained in detail in [Part 5](05-File-Name-Corrections.md); this page covers the preference controls that turn them on or off and configure their behavior.

[Image: prefs-file-names-tab.png]

## Title Case Correction Toggle

A checkbox that controls whether the title case review dialog runs on folder load. Default is **on**.

When enabled, the app inspects every folder name in your input directory on load and shows a review dialog if any need title-case fixes. You uncheck individual items in the dialog to skip them, or uncheck everything to let nothing through.

When disabled, the app doesn't check folder names for case issues at all. Folder names are left exactly as they appear on disk.

When to disable: if you maintain naming conventions yourself (e.g., via a separate ripping tool that already produces title-cased names), the dialog is just an extra click. Disabling it skips the dialog entirely.

## Auto-Append Resolution Toggle

A checkbox that controls whether the app appends a resolution suffix (`-1080p`, `-2160p`, etc.) to filenames missing one. Default is **on**.

When enabled, the app probes main title files (movies only — TV shows are skipped) and appends a resolution label if none exists.

When disabled, the app doesn't probe or rename. Resolution suffixes are entirely your responsibility.

When to disable: same reasoning as title case — if you handle naming via your ripping pipeline already.

### Always Verify Via ffprobe

A sub-option below the main toggle. Default is **off**.

By default, the app skips files that already have a resolution suffix (it trusts the existing suffix). Enabling this makes the app **always** probe, regardless of existing suffix. If the actual resolution doesn't match the suffix, the app updates the suffix.

When to enable: if you've inherited a library where the resolution suffixes are unreliable (e.g., a legacy collection with `-720p` suffixes on what are actually 1080p files). The probe runs add a small amount of time on folder load.

When to leave off: if you trust the resolution suffixes that already exist, leaving this off saves load-time work.

## Missing Year Detection Toggle

A checkbox that controls whether the amber ⚠ warning appears on folders and files missing a `(YYYY)` year tag. Default is **on**.

When enabled, the app shows the warning icons in the folder list and file tree. Tooltip on hover: "Missing Year Label."

When disabled, no warnings are shown. Folders without year tags look just like folders with year tags.

This setting is purely cosmetic — it doesn't change any files on disk. The visual indicator is the entire feature.

When to disable: if your library has a lot of intentional unyear-tagged content (extras you want at the top level, conceptual collections, etc.) and the warning icons are visual noise.

## The Acronym List

A multi-line editable list of words and titles that should override normal title-case rules.

[Image: prefs-acronym-list.png]

The list controls how Title Case Correction handles specific terms. Two main use cases:

**1. All-uppercase acronyms.** Words like HDR, UHD, DTS, AAC, AC3, EAC3 — these should never be title-cased to "Hdr" or "Dts." Adding them to the list forces uppercase.

**2. Special-case capitalization.** Titles like WarGames (1983), eXistenZ (1999), iPhone-related content, xXx (2002) — these have stylized capitalization that doesn't follow normal rules. Adding the exact form to the list forces that exact form during renames.

### Editing the list

The list is a simple text area, one entry per line. Add new entries by typing. Remove by deleting the line. The order doesn't matter — entries are matched as a set.

Matching is case-insensitive against the list, but the **rename uses the exact case from the list entry**. So `WarGames` in the list will catch "wargames", "WARGAMES", "Wargames", etc. and rename them all to `WarGames`.

### Whole-word matching

The list matches **whole words only**, not substrings. Adding `HD` won't accidentally affect words like "shed" or "behind" — only standalone occurrences of `HD` (with word boundaries on both sides) will match.

### Common entries to add

If your library is heavy in any of these areas, you'll likely want to extend the list:

- **Music documentaries / concert films** — Band names with stylized caps: AC/DC, AC-DC variants, KISS (yes, that's stylized), MØTLEY CRÜE
- **Tech-themed films** — iPhone, iPad, eBay, ePCD, iRobot
- **Sci-fi / video game adaptations** — eXistenZ, Tron: Legacy, the various Marvel ALL-CAPS franchises
- **Foreign language films** — words that should remain lowercase or have specific casing in their native form
- **Indie / cult films** — directors who love stylized titles (David Cronenberg, Lars von Trier, etc.)

### What not to add

- **Common English words.** Adding `the`, `and`, `or`, `a` to the list will break the title case algorithm's connector-word logic.
- **Partial matches.** Don't try to match `iPh` hoping to fix iPhone content — the whole-word matcher won't catch it. Add `iPhone` directly.
- **Possessives or punctuation variants.** The list matches whole words; punctuation is a word boundary. Add the base word and let the algorithm handle the punctuation.

### When the list grows

Over time, your acronym list will grow — that's normal and expected. There's no practical upper limit. Periodically review it to remove entries you no longer need (films you've sold, projects you've abandoned), but don't worry about size.

## What's Next

- **[Logging Preferences](06e-Preferences-Logging.md)** — The last preferences tab.
- **[File Name Corrections](05-File-Name-Corrections.md)** — Full reference for what these features do.
