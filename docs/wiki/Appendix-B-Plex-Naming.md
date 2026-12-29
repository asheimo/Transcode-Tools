# Appendix B: Plex Naming Cheat Sheet

A quick reference for naming files and folders the way Transcode Tools (and Plex, Jellyfin, Emby, and similar media servers) expect. Most of this mirrors Plex's official naming conventions; the app builds on those.

For the authoritative reference, see Plex's docs:
- [Plex: Movie naming](https://support.plex.tv/articles/naming-and-organizing-your-movie-media-files/)
- [Plex: TV show naming](https://support.plex.tv/articles/naming-and-organizing-your-tv-show-files/)

This appendix is the condensed, practical version.

## Movies

### Basic structure

One folder per movie, with the main title file inside, both named identically:

```
Beetlejuice (1988)\
  Beetlejuice (1988).mkv
```

The folder name and the file name should match exactly (apart from the extension). The year in parentheses is required — it disambiguates remakes and helps the metadata scraper find the right entry.

### With resolution suffix

When you have multiple versions of the same movie (different rips, different qualities), append a resolution suffix:

```
Beetlejuice (1988)\
  Beetlejuice (1988)-1080p.mkv
  Beetlejuice (1988)-2160p.mkv
```

Common resolution suffixes:

- `-720p` — 720 lines (HD)
- `-1080p` — 1080 lines (Full HD)
- `-2160p` — 2160 lines (4K UHD)

Transcode Tools' [Auto-Append Resolution](05-File-Name-Corrections) feature adds these automatically when missing.

### With editions

When you have a specific edition of a film (Director's Cut, Extended Edition, Theatrical, etc.), use Plex's `{edition-...}` syntax:

```
The Abyss (1989)\
  The Abyss (1989) {edition-Director's Cut}.mkv
  The Abyss (1989) {edition-Theatrical}.mkv
```

Edition tags come **before** the resolution suffix:

```
The Abyss (1989) {edition-Director's Cut}-1080p.mkv
```

### With a TMDB or TheTVDB ID

An ID in braces tells Plex exactly which movie or show it is. [Rip](02b-Rip-Find-Name-and-Rip) adds it for you:

```
The Abyss (1989) {tmdb-2756}\
  The Abyss (1989) {tmdb-2756} {edition-Director's Cut}-1080p.mkv
```

For a TV show, it goes on the show's folder only.

### Common movie examples

```
The Lord of the Rings (2001)\
  The Lord of the Rings (2001)-1080p.mkv

Inception (2010)\
  Inception (2010)-2160p.mkv

Dune (2021)\
  Dune (2021)-2160p.mkv
  Theatrical Trailer-trailer.mkv
  Deleted Scenes-deleted.mkv

The Abyss (1989)\
  The Abyss (1989) {edition-Director's Cut}-1080p.mkv
```

## TV Shows

### Basic structure

TV shows have an extra layer compared to movies — a Season subfolder between the show folder and the episode files:

```
Breaking Bad\
  Season 01\
    Breaking Bad - S01E01.mkv
    Breaking Bad - S01E02.mkv
    Breaking Bad - S01E03.mkv
  Season 02\
    Breaking Bad - S02E01.mkv
    Breaking Bad - S02E02.mkv
```

### Show folder

Just the show name. No year tag needed (TV shows don't get the same year-tag warning as movies in Transcode Tools).

If two shows share a name (rare but possible — e.g., the original *Battlestar Galactica* (1978) vs. the remake (2003)), include a year:

```
Battlestar Galactica (1978)\
Battlestar Galactica (2003)\
```

### Season folder

`Season XX` with leading zeros for single digits:

- `Season 01`
- `Season 02`
- `Season 10`
- `Season 23`

`Season 1` (without leading zero) also works.

For specials, use `Season 00`:

```
Breaking Bad\
  Season 00\           ← specials
  Season 01\           ← season 1
```

### Episode files

Use the format `Show Name - SXXEYY` where `XX` is the season number and `YY` is the episode number, both two digits. Lowercase works too, and you can add the episode's title after it, as Rip does (`s01e01 - Pilot`):

```
Breaking Bad - S01E01.mkv
Breaking Bad - S01E02.mkv
The Office (US) - S03E14.mkv
Game of Thrones - S08E06.mkv
```

For multi-episode files (a single video that contains two consecutive episodes back-to-back), use the range syntax:

```
Friends - S05E23-E24.mkv
```

### Common TV examples

```
Breaking Bad\
  Season 01\
    Breaking Bad - S01E01.mkv
    Breaking Bad - S01E07.mkv

Game of Thrones\
  Season 08\
    Game of Thrones - S08E01.mkv
    Game of Thrones - S08E03.mkv

Star Trek - The Next Generation (1987)\
  Season 03\
    Star Trek - The Next Generation - S03E26.mkv
```

## Extras (Movies and TV)

Extra content (featurettes, deleted scenes, behind-the-scenes, trailers) goes in the same folder as the main title with a category suffix appended to the filename.

### Recognized suffixes

Transcode Tools recognizes (and Plex matches):

| Suffix | Use for |
|---|---|
| `-trailer` | Trailers, promos, teasers |
| `-featurette` | Making-of pieces, EPK content, "the score of..." |
| `-deleted` | Deleted scenes |
| `-behindthescenes` | On-set footage, behind-the-scenes documentaries |
| `-interview` | Cast/crew interviews |
| `-scene` | Scenes from the movie or show |
| `-short` | Short films included on the disc |
| `-other` | Anything that doesn't fit the above |

### Extras filename structure

The descriptive part of the filename is up to you — give it a meaningful name. The suffix is what tells the app (and Plex) what category the extra belongs to:

```
Dune (2021)\
  Dune (2021).mkv                                ← main title (no suffix)
  Theatrical Trailer-trailer.mkv                 ← trailer
  Deleted Scenes-deleted.mkv                     ← deleted scenes
  The Making Of-featurette.mkv                   ← featurette
  Behind the Scenes-behindthescenes.mkv          ← BTS
  Director Interview-interview.mkv               ← interview
```

### Extras for TV shows

For TV shows, extras can live at either the show level or the season level:

```
Breaking Bad\
  Inside Breaking Bad-featurette.mkv             ← show-level extra
  Season 01\
    Breaking Bad - S01E01.mkv
    Pilot Commentary-other.mkv                   ← season-level extra
```

## Year Tags

The app uses a `(YYYY)` parenthesized year tag in folder and filename for movies. This is a Plex convention with two specific reasons:

1. **Disambiguation.** Multiple movies share names — *Dune (1984)* and *Dune (2021)* are distinct films. The year is what tells the metadata scraper which one you have.
2. **Reliability.** Year-tagged matches are far less likely to scrape to the wrong movie.

Transcode Tools' [Missing Year Detection](05-File-Name-Corrections) flags folders and main title files missing year tags with an amber ⚠ icon.

### What format the app accepts

Only the parenthesized form `(YYYY)`:

| Format | Recognized? |
|---|---|
| `Inception (2010)` | ✅ Yes |
| `Inception [2010]` | ❌ No (square brackets) |
| `Inception 2010` | ❌ No (no parentheses) |
| `Inception.2010` | ❌ No (period separator) |
| `2010 - Inception` | ❌ No (year first, no parentheses) |

Rename to the parenthesized form to clear the warning.

## Title Case

Folder and main-title file names should be in title case — "The Lord of the Rings" not "the lord of the rings."

[Title Case Correction](05-File-Name-Corrections) handles this automatically with a review dialog. Names you don't want title-cased (acronyms, stylized titles like WarGames or eXistenZ) go in the [Write these exactly as shown](06d-Preferences-File-Management) list.

## Quick Cheat Sheet

| Item | Format |
|---|---|
| Movie folder | `Title (YYYY)\` |
| Movie main file | `Title (YYYY)-RESOLUTION.mkv` |
| Movie with edition | `Title (YYYY) {edition-Name}-RESOLUTION.mkv` |
| TV show folder | `Show Name\` |
| TV season folder | `Season XX\` |
| TV episode | `Show Name - SXXEYY.mkv` |
| Multi-episode file | `Show Name - SXXEYY-EZZ.mkv` |
| Extras filename | `Description-suffix.mkv` |

## What's Next

- **[Appendix A: Glossary](Appendix-A-Glossary)**
- **[Appendix C: Recommended Source Quality](Appendix-C-Source-Quality)**
- **[File Name Corrections](05-File-Name-Corrections)** — How the app helps enforce these conventions.
