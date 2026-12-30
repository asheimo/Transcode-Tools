# Splitting Files

Some discs put several videos in one title: a collection of music videos, or a few cartoons that play one after another. Split makes each one its own file. Nothing is encoded again, so the picture and sound don't change.

Split is in Remux only, and your original file isn't changed.

## Split the file

1. Click the folder, then right-click the file and choose **Split**.
2. If the file has chapters, a list of them opens. Check each chapter that starts a new file, or click **Tick All** if every chapter is its own video. An unchecked chapter stays with the one above it.
3. Click **Split**.

The new files are listed as rows under the original, each with the times it covers. A file with no chapters starts as one row, and you split it by eye.

## Split by eye

1. Click a row and click **Play**. It opens where that file starts.
2. Find the first picture of the next video, then use **◀ Cut point** and **Cut point ▶** to get it exact. **Ctrl+Left** and **Ctrl+Right** do the same.
3. Click one of these:

| Button | What it does |
|---|---|
| **Split here** | Starts a new file at this picture |
| **Start this file here** | Moves the start of the row you're playing to this picture. The file above it then ends here. |

The player's bar covers the whole original file, not just the row you're playing. **Split here** tells you which file it split, and the new row is selected for you.

A split can't fall on just any picture. On most discs the places it can are about half a second apart, and the **Cut point** buttons step through them. If you click somewhere else, the split goes to the next one.

## Name the files

Type each name in its row. **Enter** saves it and goes to the next one, and **Esc** puts the old name back. Until you name them, the files have the original's name and a number.

The new files start with the original's type, such as `-featurette`, shown after the name. To change it, right-click and choose **Change Type**:

| Choose it on | What changes |
|---|---|
| **A row** | That file only |
| **The original file** | The original and every row. The app asks first. |

## Leave out or combine

Right-click a row for these:

| Choose | What it does |
|---|---|
| **Leave Out** | Doesn't make this file. Use it for a scrap at the end. **Keep** brings it back. |
| **Combine with Above** | Joins the row back onto the one above it |

## Run it

Choose the tracks and save the settings on the original file, as you would for any file. The choices apply to every new file. If you don't save any, every track is kept.

Then go to **File → Run Remux**. The split is one row in the list, however many files it makes. If any of the new files already exist, the app lists them and asks first.

When it's done, the new files are in your output folder and the original moves to `Completed\`, like any other file.

## Undo it

Right-click the original file and choose **Undo Split**. The rows are removed, along with their names and times. The file and its track settings stay as they are.

Undo Split doesn't touch files you've already made.

## What's next

- **[Joining Files](03a-Joining-Files)**: make one file from a title that comes in parts.
- **[Remux Workflow](03-Remux-Workflow)**: choose tracks, save settings and run.
- **[Transcode Workflow](04-Transcode-Workflow)**: make the new files smaller.
