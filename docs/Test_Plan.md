# TranscodeTools Test Plan

The one record of what has been tested, how, and what came of it. Every decision in
`Player_Integration_Plan.md` made from 2026-11-27 on carries the ID of the test that covers it, so a
decision with no test is visible.

Each test reads:
1. **Name**
2. **Description** — what it checks, and the decision it covers
3. **Steps** — setup first, ending with what to expect
4. **Result** — PASSED or FAILED with the date. A pass is one line, nothing more
5. **Remediation** — only if it failed
6. **Changed steps** — only if the rerun differed
7. **Rerun result** — only if there was a rerun

A test is PASSED only once Andy has run it on Reliant; built but unrun is PENDING.

Test data: `F:\rips` (Backup folder: ISO\, Rip\, Logs\, Completed\) and `F:\remux_test` (Output).
Discs: THE_CENTENNIAL, SB30NNW1 (DVD); BLUES_BROTHERS_DOM, LEGEND OF DRUNKEN MASTER,
LOGICAL_VOLUME_ID, SPYxFAMILY_P1_D1, STAR TREK PICARD S1 D1, 1776,
1SCORPION_KING_2KULL_CONQUEROR (Blu-ray). Backups Claude makes for a test are named
`*.before-<group>` and removed when the group passes.

## Summary

| ID | Name | Result | Date |
|----|------|--------|------|
| A-T1 | Settings: one bad value | PASSED | 2026-11-27 |
| A-T2 | Settings: file cut off part way | PASSED | 2026-11-27 |
| A-T3 | Apply that can't save | PASSED | 2026-11-27 |
| A-T4 | Complete that can't save | PASSED on rerun | 2026-11-27 |
| A-T5 | player.log can't be written | PASSED | 2026-11-27 |
| A-T6 | Remux / Transcode as before | PASSED | 2026-11-27 |
| B-T1 | Complete off until names are saved | PASSED | 2026-11-27 |
| B-T2 | Unmatched warning; rip through its own folder | PASSED | 2026-11-27 |
| B-T3 | Two discs ripping at once | PASSED | 2026-11-27 |
| B-T4 | Two titles of one disc at once | PASSED | 2026-11-27 |
| B-T5 | Cancel mid-rip | PASSED on rerun | 2026-11-27 |
| B-T6 | Remux skips Ripping\ | PASSED | 2026-11-27 |
| C-T1 | Backup refused while the disc is in the player | PASSED | 2026-11-27 |
| C-T2 | "Processed before" from the logs | PASSED | 2026-11-27 |
| C-T3 | Older backup already in Completed | PASSED | 2026-11-27 |
| D-T1 | Remux Cancel leaves other programs alone | PASSED | 2026-11-27 |
| D-T2 | Title case skips 3-digit and multi-episode files | PASSED | 2026-11-27 |
| E-T1 | Title contents recorded | PASSED | 2026-11-27 |
| E-T2 | Cleanup changed nothing visible | PASSED | 2026-11-27 |
| F-T1 | Naming locked until Find | PASSED | 2026-11-27 |
| F-T2 | Find a movie | PASSED | 2026-11-27 |
| F-T3 | No match line | PASSED | 2026-11-27 |
| F-T4 | A TV pick is recorded as TV | PASSED | 2026-11-27 |

## Group A — Error handling (code review 2026-11-27: items 3, 6, 11, 12, 13)

Not tested: the app-wide unexpected-error handler itself; it needs a deliberately planted fault.

### A-T1 — Settings: one bad value
- **Description:** a settings.json with one unreadable value keeps every other setting (item 11).
- **Steps:** real settings.json backed up as `settings.json.before-groupA`; `RecentFolderHistorySize`
  set to `"six"`. Start the app. Expect: a "Settings Recovered" box listing only
  RecentFolderHistorySize and naming the kept `settings.json.bad-<date>`; Preferences opens with
  every tool path and the TMDB token intact.
- **Result:** PASSED 2026-11-27

### A-T2 — Settings: file cut off part way
- **Description:** a settings.json cut off mid-write keeps every setting before the cut (item 11).
- **Steps:** settings.json cut off inside the TitleCaseAcronyms list. Start the app; Cancel
  Preferences. Expect: the box lists TitleCaseAcronyms and every later setting, none of the tool
  paths. Real settings.json restored afterwards.
- **Result:** PASSED 2026-11-27

### A-T3 — Apply that can't save (THE_CENTENNIAL)
- **Description:** Apply writes disc.json first; a failed save keeps every change showing and
  writes no naming.log line (item 3).
- **Steps:** a folder named `disc.json.tmp` in `Rip\THE_CENTENNIAL\` blocks the save. Load Disc;
  title 1 Featurette "Test Apply"; Apply, Yes. Expect: "Apply Failed — Nothing was saved"; Apply
  stays enabled; the row keeps "Test Apply"; no naming.log line. Remove the block; Apply again.
  Expect: "Saved 1 name." and one naming.log line.
- **Result:** PASSED 2026-11-27

### A-T4 — Complete that can't save (Scorpion King)
- **Description:** when Complete's save fails after the ISO has moved, the ISO is moved back and the
  disc stays not complete (item 13).
- **Steps:** Load Disc, Edit; `disc.json.tmp` blocks the save. Complete, Confirm. Expect: "was not
  marked complete: its record could not be saved"; the ISO ends in ISO\; record not complete.
  Remove the block; Complete, Confirm. Expect: completes, ISO to Completed\, disc leaves the list.
- **Result:** FAILED as a test 2026-11-27 — the move to Completed was off, so the ISO move-back
  never ran.
- **Remediation:** `DisableMoveCompleted` was still true from the 2026-11-26 move-off test. Andy
  turned the move on (it stays on).
- **Changed steps:** the move to Completed turned on in Preferences first; steps otherwise the same.
- **Rerun result:** PASSED 2026-11-27

### A-T5 — player.log can't be written (Blues Brothers)
- **Description:** a player.log that can't be written is reported and the disc still plays; the
  Blu-ray log reader works from `%LocalAppData%\TranscodeTools` (items 6, 12).
- **Steps:** player.log in the disc's log folder replaced by a folder. Load Disc; pick a title with
  Enter; Stop. Expect: status line "player.log could not be written, so player logging stopped for
  this disc"; the disc plays; the Played box appears.
- **Result:** PASSED 2026-11-27

### A-T6 — Remux / Transcode as before
- **Description:** group A changes nothing in Remux or Transcode.
- **Steps:** Remux, Input H:\Video, select a movie; switch to Transcode and back to Rip. Expect:
  folders and tracks load as before.
- **Result:** PASSED 2026-11-27

## Group B — Complete (code review 2026-11-27: items 1, 2 and the nothing-named rule)

Records backed up as `disc.json.before-groupB` (THE_CENTENNIAL, SPYxFAMILY_P1_D1).

### B-T1 — Complete off until names are saved (THE_CENTENNIAL)
- **Description:** Complete stays disabled until the disc has names saved by Apply.
- **Steps:** Rip mode, Backup F:\rips, Output F:\remux_test, Load Disc. Expect: Complete greyed.
  Type "Centennial Test" as the disc name; title 5 (0:00:24) Featurette "Test Rip". Expect: still
  greyed. Apply, Yes. Expect: Complete on.
- **Result:** PASSED 2026-11-27

### B-T2 — Unmatched warning; rip through its own folder
- **Description:** Complete's confirm lists what has no TMDB match (item 1); the title rips through
  `<Output>\Ripping\<DISC>\t<N>\` (item 2).
- **Steps:** carry on from B-T1: Complete. Expect the confirm to list F:\remux_test\Centennial Test,
  the ISO move, and "Not matched on TMDB, so named from the typed name with no year or id:
  Centennial Test". Confirm. Expect: `F:\remux_test\Centennial Test\Test Rip-featurette.mkv`; no
  Ripping folder left; the disc completes and leaves the list.
- **Result:** PASSED 2026-11-27

### B-T3 — Two discs ripping at once
- **Description:** each disc's rip runs on its own and the two never see each other's files
  (item 2).
- **Steps:** SPYxFAMILY: disc name "Spy Test", title 9 (0:00:20) Featurette "Spy Clip", Apply.
  THE_CENTENNIAL: disc name "Centennial Test", title 2 (1:33:43) Featurette "Second Rip", Apply,
  Complete, Confirm; while it rips, SPYxFAMILY Complete, Confirm. Expect: both rows show their own
  progress at once; both finish; files in their own movie folders; no Ripping folder left.
- **Result:** PASSED 2026-11-27 (rips overlapped by about 2 s: Centennial title 2 ripped 3 GB in 7 s)

### B-T4 — Two titles of one disc at once
- **Description:** Titles ripped at once = 2 runs two of a disc's titles side by side; rip.log keeps
  each title as one block (item 2).
- **Steps:** Preferences → Rip: Titles ripped at once = 2. SPYxFAMILY titles 2 and 3 Featurette
  "Ep A", "Ep B"; Apply, Complete, Confirm. Expect: the row reads (2/2) ripping at once; both files
  in F:\remux_test\Spy Test; rip.log holds each title as one unbroken block.
- **Result:** PASSED 2026-11-27 (run on titles 3 and 4; ~300 MB/s each side by side; one unbroken rip.log block per title)

### B-T5 — Cancel mid-rip
- **Description:** Cancel deletes every running title's folder and leaves finished files alone
  (item 2).
- **Steps:** Titles ripped at once still 2. SPYxFAMILY titles 4 and 5 Featurette "Ep C", "Ep D";
  Apply, Complete, Confirm; Cancel on the row once ripping. Expect: "cancelled" message; no Ep C /
  Ep D files; no Ripping folder left; earlier files untouched. Then set Titles ripped at once back
  to 1.
- **Result:** NOT EXERCISED 2026-11-27 — Cancel landed before either MakeMKV began saving, so the
  title folders were empty; a half-written file's cleanup was not tested.
- **Remediation:** none to the code; the test was run with too short a wait.
- **Changed steps:** titles 1 (2:49:33) and 2 as "Ep C", "Ep D"; Cancel only once the row shows a
  percentage (MakeMKV writing).
- **Rerun result:** PASSED 2026-11-27 — both titles were saving ("Saving to MKV file") when
  cancelled; both folders and Ripping\ removed, no Ep C / Ep D files.

### B-T6 — Remux skips Ripping\
- **Description:** Ripping\ is in the global exclusion list (item 2).
- **Steps:** an empty `F:\remux_test\Ripping\X` folder. Remux, Input F:\remux_test. Expect: movie
  folders listed, no Ripping entry.
- **Result:** PASSED 2026-11-27

## Group C — Backup safety (code review 2026-11-27: item 7)

Records backed up as `disc.json.before-groupC` (THE_CENTENNIAL, 1776).

### C-T1 — Backup refused while the disc is in the player
- **Description:** Backup won't overwrite a backup the player has open (item 7).
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER (its disc in D:); Backup on the D: row. Expect:
  "Stop LEGEND OF DRUNKEN MASTER in the player first." Stop; Backup on D:. Expect: "already exists.
  Overwrite?" — No, nothing backed up.
- **Result:** PASSED 2026-11-27

### C-T2 — "Processed before" from the logs
- **Description:** Backup asks "processed before" from the disc's backup logs, so a disc whose ISO
  is in Completed\ is asked about, and one whose logs are purged is not (item 7).
- **Steps:** 1776 in E: (ISO in Completed\, backup.log present). Backup on E:. Expect: "1776 has
  been processed before. Back it up again?" — No. Move 1776's backup logs aside; Backup on E:.
  Expect: no question, the backup starts; Cancel it (partial backup deleted). Logs and record put
  back.
- **Result:** PASSED 2026-11-27

### C-T3 — Older backup already in Completed
- **Description:** a disc backed up again after it was completed is listed, and Complete asks
  before replacing the older backup in Completed\ (item 7).
- **Steps:** a dummy `Completed\THE_CENTENNIAL.iso`; reload the Backup folder. Expect:
  THE_CENTENNIAL listed. Disc name "Replace Test", title 6 (0:00:14) Featurette "Replace Clip",
  Apply, Complete. Expect: "An older backup of THE_CENTENNIAL is already in Completed. Replace it?"
  — No: "was not completed." Complete — Yes, Confirm. Expect: rips, completes, leaves the list;
  Completed\ holds the real ISO.
- **Result:** PASSED 2026-11-27

## Group D — Remux (code review 2026-11-27: items 8, 9 episode pattern)

### D-T1 — Remux Cancel leaves other programs alone
- **Description:** Remux's Cancel kills only its own process tree, not every mkvmerge, ffmpeg or
  robocopy on the PC (item 8).
- **Steps:** run `F:\rips\D_T1_outside_ffmpeg.bat` (an outside ffmpeg counting frames). Remux,
  Input F:\remux_test, Output F:\rips\remux_out_test; Run Remux on 1776 (1972) {tmdb-14902};
  Cancel once mkvmerge runs. Expect: the run stops; the outside ffmpeg keeps counting.
- **Result:** PASSED 2026-11-27 (the run wrote to F:\Remux - the output path saved in 1776's settings file, not the
  Run window's Output - and overwrote last night's finished Director's Cut remux with a 3.4 GB
  partial; see the queue)

### D-T2 — Title case skips 3-digit and multi-episode files
- **Description:** the episode pattern recognises S01E100 and S01E01E02, so title case leaves those
  files alone (item 9).
- **Steps:** `F:\remux_test\Pattern Test (2020)\Season 01\` with empty files
  "Pattern Test (2020) - s01e100 - an episode name.mkv", "... - s01e01e02 - two episodes.mkv" and
  "behind the scenes-featurette.mkv". Remux, Input F:\remux_test, select Season 01. Expect: both
  episode files keep their lower-case names; the extra becomes "Behind The Scenes-featurette".
- **Result:** PASSED 2026-11-27

## Group E — Cleanup (code review 2026-11-27: items 5, 10)

Records moved aside as `disc.json.before-groupE` (SPYxFAMILY_P1_D1, STAR TREK PICARD S1 D1) so
their info runs again.

### E-T1 — Title contents recorded
- **Description:** the info run records, per Blu-ray title, the other titles its playlist plays in
  full, shown in the tooltip; the runtime play-all guess is gone (item 5).
- **Steps:** reload the Backup folder; both info jobs run. SPYxFAMILY: expect title 1 "Contains
  titles 2+3+4+5+6+7+8+16+17", title 9 "Contains titles 10+39", no "play-all" text. Picard: expect
  title 3 "Contains titles 4+5+6".
- **Result:** PASSED 2026-11-27

### E-T2 — Cleanup changed nothing visible
- **Description:** removing PictureFit/RipPictureFit, the duplicated extras list and dead code
  changes nothing a user sees (item 10).
- **Steps:** start the app (settings.json still holds RipPictureFit). Expect: no "Settings
  Recovered" box. Remux, Input F:\remux_test, select The Blues Brothers (1980) {tmdb-525}. Expect:
  main title plus Deleted, Featurette, Scene, Trailer groups as before.
- **Result:** PASSED 2026-11-27

## Group F — Find first (code review 2026-11-27: item 4)

Records copied aside as `disc.json.before-groupF` (LEGEND OF DRUNKEN MASTER, LOGICAL_VOLUME_ID,
SPYxFAMILY_P1_D1) and put back when the group passes.

### F-T1 — Naming locked until Find
- **Description:** naming waits for Find; names given before Find-first don't count as found; a
  match saved before Find-first reads as a movie; Complete refuses while naming waits.
- **Steps:** Load Disc on LEGEND OF DRUNKEN MASTER. Expect: the line "Find the disc first..." under
  the disc name; clicking a Name cell does nothing; Type dropdowns greyed; Apply off; "Not matched".
  Load Disc on STAR TREK PICARD S1 D1 (7 names, no match). Expect: the same line and lock, and
  Complete off. Load Disc on BLUES_BROTHERS_DOM. Expect: "Matched: The Blues Brothers (1980)
  (movie)" and no line (it is complete, so it stays locked and the button reads Edit, as before).
- **Result:** PASSED 2026-11-27

### F-T2 — Find a movie
- **Description:** Find lists movies and TV together, marked; picking a movie unlocks naming and
  saves Kind Movie; typing in the name locks it again.
- **Steps:** LEGEND OF DRUNKEN MASTER: type "Legend of Drunken Master" in the name box, Find.
  Expect: results marked Movie or TV on the right, the last line "No match: name it as a Movie / TV
  show". Pick the 1994 movie. Expect: "Matched: ... (movie)", the line gone, Name and Type usable.
  Set the longest title to Main title, Apply, Confirm. Expect: saved; disc.json has
  `"Kind": "Movie"`. Type one more letter in the name box. Expect: "Not matched", the line back,
  the list locked, Apply off. Delete the letter, Find, pick the movie again: unlocked.
- **Result:** PASSED 2026-11-27

### F-T3 — No match line
- **Description:** the No match line asks Movie or TV show, unlocks naming, and saves Kind with no
  match; Cancel on the question changes nothing.
- **Steps:** LOGICAL_VOLUME_ID: type "Zzq Test Movie", Find. Expect: the list opens with only (or
  ending in) the No match line. Pick it, then Cancel on the question. Expect: still "Not matched",
  still locked. Find again, pick No match, click Movie. Expect: "No match, named as a movie", the
  list unlocked. Set one title to Main title. Expect: its name shows "Zzq Test Movie". Apply,
  Confirm. Expect: disc.json has `"Kind": "Movie"` and `"Tmdb": null`.
- **Result:** PASSED 2026-11-27

### F-T4 — A TV pick is recorded as TV
- **Description:** picking a TV show records the disc as TV; naming stays locked until the TV build;
  Apply saves the match only; Complete stays off.
- **Steps:** SPYxFAMILY_P1_D1: type "Spy x Family", Find, pick the TV result. Expect: "Matched:
  SPY x FAMILY (2022) (TV show)", the line "This disc is a TV show. Naming episodes is not built
  yet.", the list still locked, Apply on. Apply, Confirm. Expect: "Saved the disc's name.";
  disc.json has `"Kind": "Tv"` and the show's TMDB id; Complete off.
- **Result:** PASSED 2026-11-27

## Before this document

Earlier rounds were recorded only in the session handoffs (`vlc_menu_probe\docs\handoffs`):
2b-A (passed 2026-11-21), 2b-B's 14 tests (handoff 2026-11-23) and the 2b-B/2b-C re-test R1–R19
(all passed 2026-11-26; their steps lived only in the task panel and were not written down). Not
backfilled (Andy, 2026-11-27).
