# Rip: Find, Name and Rip

The disc is backed up and its titles are listed ([Back Up and Play a Disc](02a-Rip-Backup-and-Play)). Now say what they are, and rip them.

## Find the movie or show

The title list is locked until you do this.

1. Check the name in the box above the list. It starts as the disc's own name, which is often something like `BLUES_BROTHERS_DOM`. Type the real name.
2. Click **Find**, or press **Alt+F**.
3. Select the right line in the list and click **Pick**. Each line is marked Movie or TV and shows its plot, which helps when several have the same name.

Find needs a key for TMDB or TheTVDB: see [Lookup Keys](02c-Lookup-Keys). With both set up, the list has a line to **search the other one**.

**Nothing fits?** Choose the last line, **No match: name it as a Movie / TV show**. The files are then named from what you typed, with no year or ID.

### TV shows

After you pick a TV show, the app asks **which season** is on the disc. For a disc of extras or specials, choose **Specials**.

- On TheTVDB, some shows are listed by their DVD seasons, such as "DVD Season 1 (aired seasons 1-2)". Episodes still get the season and number they aired with, which is what Plex wants.
- If the disc has episodes from **more than one season**, tick that box in Find's list before you click Pick. The app remembers the answer for that show.

## Name the titles

Each row in the list is one title on the disc. Choose a **Type** for every title you want to keep, and give it a name if it needs one. **A title you leave without a name is not ripped.**

### On a movie disc

| Type | Name |
|---|---|
| **Main title** | Nothing to type. It gets the movie's name. |
| **Edition** | The edition, such as `Extended` or `Director's Cut` |
| **Behind the Scenes, Deleted Scene, Featurette, Interview, Scene, Short, Trailer, Other** | What the extra is called, such as `The Making Of` |

#### A movie on two discs

Both discs give the movie the same file name, so the second rip would ask to replace the first. Name the main title as an **Edition** on both: `pt1` on the first disc and `pt2` on the second. Then [join them](03a-Joining-Files) in Remux, which takes the `pt1` off the name again.

### On a TV disc

| Type | Name |
|---|---|
| **Episode** | Choose it from the list of the season's episodes. Type part of the title to narrow the list. |
| **Special** | The same, from the show's specials |
| **The extras types** | What the extra is called |

If you type an episode instead of choosing it, write it as `s01e03 - Title`. If that looks like an episode in the list, the app offers the correct one when you click Apply.

### A disc with two movies

Tick **Multiple Titles**. Each main title then gets its own name and its own match: select the row, type the movie's name in it, and click **Find**. Extras can't be named on these discs.

### Without the mouse

After you play a title from the disc's menu, its row is selected in the list:

1. **Tab** goes from the player to the title's **Name**. Type it.
2. **Tab** goes to its **Type**. Use the arrow keys, or type the first letter, to choose.
3. **Tab** goes back to the player.

**Shift+Tab** goes the other way. That is quicker for a main title, which needs only a Type.

If the Played box couldn't tie what you played to one title, no row is selected and Tab stays on the player.

**Alt+F** is Find, **Alt+A** is Apply, **Alt+R** is Rip Disc and **Alt+D** goes to the disc list, where **Enter** loads or stops a disc. Hold **Alt** to see the letters where you can use them.

When a box asks you something, the **left and right arrows** move between its buttons and **Enter** presses the highlighted one.

### To undo a name

Choose the blank line at the top of the Type list.

## Apply

Click **Apply** to save the names. If something isn't right, such as two titles with the same name, the app tells you and saves nothing.

If you stop the disc, load another one or close the app before you click Apply, the app warns you that the changes will be lost.

Nothing is ripped yet. You can come back later: load the disc again and the names are there.

## Rip Disc

Click **Rip Disc**. If some of the files already exist, the app asks before replacing them. Then it shows you which folders the files will go into and asks you to confirm.

The disc's row shows how far it is, such as "(2/5) ripping 40%". When every title is done, the disc is marked **complete** and its backup moves to `Completed\`.

Finished titles wait in a `Ripping\` folder in the Output Directory until the app has been through the whole disc. Then they all move into place together, so Remux never shows you half a disc.

- The **number** of each ripped title turns green. A title that failed turns red, and pointing at it shows why. The other titles still rip.
- If a title fails, the others still move into place, but the disc isn't marked complete. Click Rip Disc again and only the titles that are left are ripped.
- If you cancel, the finished titles stay in `Ripping\` and the row says how many are waiting. Click Rip Disc again to rip the rest and move them all into place.
- If a title can't be moved into place, it turns red and its file stays in `Ripping\`. Fix what is in the way and click Rip Disc again. It is moved without being ripped again.
- If the app closes during a rip, it [offers to continue](08-Logging-and-Troubleshooting#the-app-closed-before-a-job-finished) the next time you start it.
- Each file is checked against the size of the title on the disc, so a rip that was cut short isn't kept.
- You can click Rip Disc on several discs. They wait in line as **Queued**. [Preferences → Rip](06f-Preferences-Rip) sets how many rip at once.

## Where the files go

```
Output Directory\
  The Blues Brothers (1980) {tmdb-525}\
    The Blues Brothers (1980) {tmdb-525}.mkv
    The Blues Brothers (1980) {tmdb-525} {edition-Extended}.mkv
    The Making Of-featurette.mkv
  Star Trek - Picard (2020) {tmdb-85949}\
    Season 01\
      Star Trek - Picard (2020) - s01e01 - Remembrance.mkv
```

The ID in the folder's name tells Plex exactly which movie or show it is.

Next, switch to [Remux](03-Remux-Workflow) and choose this folder as the Input Directory.

## Change a finished disc

A finished disc leaves the list when its backup moves to `Completed\`. To work on it again:

1. Move its `.iso` from `Completed\` back to `ISO\`, in Explorer.
2. Click **Backup Directory** and choose the same folder, so the app reads the list again.
3. Load the disc and click **Edit**.

If you rename or clear a title that was already ripped, the old file stays where it is. Delete it yourself if you don't want it.

## What's next

- **[Remux Workflow](03-Remux-Workflow)**: choose which audio and subtitle tracks to keep.
- **[Preferences: Rip](06f-Preferences-Rip)**
