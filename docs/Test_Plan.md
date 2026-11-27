# TranscodeTools Test Plan

The one record of what has been tested, how, what came of it, and what was done when a test
failed. Every test gets an ID, its setup, the steps, the expected result, the actual result with
its date, and remediation. A test is only marked PASSED when Andy has run it on Reliant; built but
unrun behaviour is PENDING. A fix to code that failed a test gets a new run of the test (and of
the whole chain it belongs to), recorded under the same ID.

Test data: `F:\rips` (Backup folder: ISO\, Rip\, Logs\, Completed\) and `F:\remux_test` (Output).
Discs: THE_CENTENNIAL, SB30NNW1 (DVD); BLUES_BROTHERS_DOM, LEGEND OF DRUNKEN MASTER,
LOGICAL_VOLUME_ID, SPYxFAMILY_P1_D1, STAR TREK PICARD S1 D1, 1776,
1SCORPION_KING_2KULL_CONQUEROR (Blu-ray). Test files Claude makes are named `*.before-<group>`
(backups) and removed when the group passes.

## Summary

| ID | Test | Area | Result | Date |
|----|------|------|--------|------|
| A-T1 | Settings: one bad value | Settings recovery | PASSED | 2026-11-27 |
| A-T2 | Settings: file cut off part way | Settings recovery | PASSED | 2026-11-27 |
| A-T3 | Apply that can't save | Rip naming | PASSED | 2026-11-27 |
| A-T4 | Complete that can't save | Rip Complete | PASSED (after a rerun) | 2026-11-27 |
| A-T5 | player.log can't be written | Rip player | PASSED | 2026-11-27 |
| A-T6 | Remux / Transcode as before | Regression | PASSED | 2026-11-27 |
| B-T1 | Complete off until names are saved | Rip Complete | PENDING | |
| B-T2 | Unmatched warning; rip through its own folder | Rip Complete | PENDING | |
| B-T3 | Two discs ripping at once | Rip Complete | PENDING | |
| B-T4 | Two titles of one disc at once | Rip Complete | PENDING | |
| B-T5 | Cancel mid-rip | Rip Complete | PENDING | |
| B-T6 | Remux skips Ripping\ | Remux | PENDING | |

## Group A — Error handling (code review items 3, 6, 11, 12, 13)

Built 2026-11-27. What it covers: the app-wide handler for unexpected errors (recoverable types
keep running, bug types close, both logged to `%LocalAppData%\TranscodeTools\crash.log`); Apply
saving disc.json first; Complete moving the ISO back when its save fails; player.log failures
reported, not fatal; settings.json recovered setting by setting; bd_debug.log moved out of the exe
folder. See the reference doc, "Errors and Settings Recovery".

### A-T1 — Settings: one bad value
- **Setup:** real settings.json backed up as `settings.json.before-groupA`; `RecentFolderHistorySize`
  set to `"six"`.
- **Steps:** start the app.
- **Expected:** a "Settings Recovered" box listing only RecentFolderHistorySize and naming the kept
  file `settings.json.bad-<date>`; Preferences opens with every tool path and the TMDB token intact.
- **Result:** PASSED 2026-11-27. Box listed only RecentFolderHistorySize; file kept as
  `settings.json.bad-20261127_132143`.
- **Remediation:** none.

### A-T2 — Settings: file cut off part way
- **Setup:** settings.json cut off inside the TitleCaseAcronyms list.
- **Steps:** start the app; Cancel Preferences.
- **Expected:** the box lists TitleCaseAcronyms and every later setting, none of the tool paths.
- **Result:** PASSED 2026-11-27. Listed TitleCaseAcronyms through TmdbReadAccessToken; tool paths
  recovered. Real settings.json restored byte for byte afterwards.
- **Remediation:** none.

### A-T3 — Apply that can't save (THE_CENTENNIAL)
- **Setup:** a folder named `disc.json.tmp` in `Rip\THE_CENTENNIAL\` blocks the save.
- **Steps:** Load Disc; title 1 Featurette "Test Apply"; Apply, Yes. Then the block is removed and
  Apply is clicked again.
- **Expected:** "Apply Failed — Nothing was saved"; Apply stays enabled, the row keeps "Test Apply",
  naming.log gets nothing. Second Apply: "Saved 1 name.", one naming.log line.
- **Result:** PASSED 2026-11-27. naming.log held only `title 1 named "Test Apply-featurette"`,
  matching disc.json. Record restored from backup afterwards.
- **Remediation:** none.

### A-T4 — Complete that can't save (Scorpion King)
- **Setup:** Load Disc, Edit; then `disc.json.tmp` blocks the save. The move to Completed must be on.
- **Steps:** Complete, Confirm. Then the block is removed; Complete, Confirm.
- **Expected:** "was not marked complete: its record could not be saved"; ISO moved out and back,
  record not complete. Second run: completes, ISO moves to Completed, disc leaves the list.
- **Result:** PASSED 2026-11-27, on the second run.
- **Remediation:** the first run had the move off (`DisableMoveCompleted` true, left from the
  2026-11-26 move-off test), so the ISO move-back was not exercised. Andy turned the move on and
  the test was rerun; the move stays on. ISO moved back to ISO\ afterwards.

### A-T5 — player.log can't be written (Blues Brothers)
- **Setup:** `player.log` in the disc's log folder replaced by a folder; old log kept aside.
- **Steps:** Load Disc; pick a title with Enter; Stop.
- **Expected:** status line "player.log could not be written, so player logging stopped for this
  disc"; the disc plays; the Played box appears (the Blu-ray log reader works from
  `%LocalAppData%\TranscodeTools\bd_debug.log`).
- **Result:** PASSED 2026-11-27. Played box showed the ambiguous start 00800 / 00804. Old
  player.log restored.
- **Remediation:** none.

### A-T6 — Remux / Transcode as before
- **Steps:** Remux, Input H:\Video, select a movie; switch to Transcode and back to Rip.
- **Expected:** folders and tracks load as before.
- **Result:** PASSED 2026-11-27.
- **Remediation:** none.

**Not tested:** the app-wide handler itself; it needs a deliberately planted fault.

## Group B — Complete (code review items 1, 2 and the nothing-named rule)

Built 2026-11-27. Complete is off until names are saved by Apply and refuses a disc with none;
its confirm lists what has no TMDB match; every title rips through its own folder
`<Output>\Ripping\<DISC>\t<N>\`; discs rip independently; Preferences → Rip → Titles ripped at
once (default 1). See the reference doc, "Rip Mode — Complete". Records backed up as
`disc.json.before-groupB` (THE_CENTENNIAL, SPYxFAMILY_P1_D1).

### B-T1 — Complete off until names are saved (THE_CENTENNIAL)
- **Steps:** Rip mode, Backup F:\rips, Output F:\remux_test, Load Disc. Type "Centennial Test" as the
  disc name; title 5 (0:00:24) Featurette "Test Rip"; Apply, Yes.
- **Expected:** Complete greyed with no names, still greyed with unsaved changes, on after Apply.
- **Result:** PENDING.

### B-T2 — Unmatched warning; rip through its own folder
- **Steps:** carry on from B-T1: Complete, Confirm.
- **Expected:** confirm lists F:\remux_test\Centennial Test, the ISO move, and "Not matched on TMDB,
  so named from the typed name with no year or id: Centennial Test". Result:
  `F:\remux_test\Centennial Test\Test Rip-featurette.mkv`; no Ripping folder left; the disc
  completes and leaves the list.
- **Result:** PENDING.

### B-T3 — Two discs ripping at once
- **Steps:** SPYxFAMILY: disc name "Spy Test", title 9 (0:00:20) Featurette "Spy Clip", Apply.
  THE_CENTENNIAL: disc name "Centennial Test", title 2 (1:33:43) Featurette "Second Rip", Apply,
  Complete, Confirm; while it rips, SPYxFAMILY Complete, Confirm.
- **Expected:** both rows show their own progress at once; both finish; files land in their own
  movie folders; no Ripping folder left.
- **Result:** PENDING.

### B-T4 — Two titles of one disc at once
- **Steps:** Preferences → Rip: Titles ripped at once = 2. SPYxFAMILY titles 2 and 3 Featurette
  "Ep A", "Ep B"; Apply, Complete, Confirm.
- **Expected:** the row reads (2/2) ripping at once; both files land in F:\remux_test\Spy Test;
  rip.log holds each title as one unbroken block.
- **Result:** PENDING.

### B-T5 — Cancel mid-rip
- **Steps:** Titles ripped at once still 2. SPYxFAMILY titles 4 and 5 Featurette "Ep C", "Ep D";
  Apply, Complete, Confirm; Cancel on the row once ripping. Then set Titles ripped at once back to 1.
- **Expected:** "cancelled" message; no Ep C / Ep D files; no Ripping folder left; earlier files
  untouched.
- **Result:** PENDING.

### B-T6 — Remux skips Ripping\
- **Setup:** an empty `F:\remux_test\Ripping\X` folder.
- **Steps:** Remux, Input F:\remux_test.
- **Expected:** movie folders listed, no Ripping entry.
- **Result:** PENDING.

## Before this document

Earlier rounds were recorded only in the session handoffs (`vlc_menu_probe\docs\handoffs`):
2b-A tests (passed 2026-11-21, handoff 2026-11-21), 2b-B 14 tests (handoff 2026-11-23) and the
2b-B/2b-C full re-test R1–R19 (all passed 2026-11-26, handoff 2026-11-26; the per-test steps of
R1–R19 lived only in the task panel and were not written down). From 2026-11-27 every test is
recorded here.
