# Joining Files

Some titles come in parts: a documentary with its first half on one disc and its second half on the next, or a special split in two. Join makes them one file. Nothing is encoded again, so the picture and sound don't change.

Join is in Remux only, and your original files aren't changed.

## Join the parts

1. Put the parts in the same folder and click that folder.
2. Pick the parts: hold **Ctrl** and click each one, or click the first and **Shift**-click the last.
3. Right-click one of them and choose **Join**.

They become one title, with the parts listed under it. Choose its tracks and save its settings as you would for one file. The choices apply to every part. If you don't save any, every track is kept.

- **The order** goes by the part numbers in the names, such as `pt1` and `pt2`. Without part numbers it goes by name.
- **The name** is the first part's name without its part number: `Chuck Jones - pt1` becomes `Chuck Jones`. Without a part number, the app asks you for a name. To change it later, right-click the title and choose **Rename**.
- **Play** plays the part you've selected. The joined file doesn't exist until you run it.

## If the parts don't match

The app compares the parts first. If something is different, it shows them side by side in a table.

| Color | What it means | What causes it |
|---|---|---|
| **Red**, "Can't join" | The parts can't be joined. | A different video format or picture size, or audio or subtitle tracks that don't match |
| **Amber**, "Different, check it plays" | **Join Anyway** joins them. Check the result. | A different frame rate, video setup or track language, or one part interlaced and the other not |

With different frame rates, each part keeps its own, and Transcode keeps them too. Some players may stutter where the rate changes.

## Cut out credits

The first part often ends with credits, and the second often starts with a title card. You can leave them out:

1. Click the part and click **Play**.
2. Find the spot, then use **◀ Cut point** and **Cut point ▶** to get it exact. **Ctrl+Left** and **Ctrl+Right** do the same.
3. Click **Cut everything before** or **Cut everything after**.

The part's line then shows the times that are kept.

A cut can't fall on just any picture. On most discs the places it can are about half a second apart, and the **Cut point** buttons step through them. If you click a cut button somewhere else, the cut goes to the nearest place that leaves out everything you wanted gone.

Cut during a fade or on a black screen when you can. The first picture or two after a cut can be damaged, and black hides it.

### Check it before you run

Right-click the title and choose **Preview Join**. It plays about ten seconds from each side of the join, with your cuts.

## Run it

Go to **File → Run Remux**. The joined title is one row in the list. When it's done, the parts move to `Completed\` like any other file.

If the row is **yellow**, mkvmerge gave a warning while joining. The joined file is in your output folder, and the parts stay where they are. Play the file, mostly around the join. If it's fine, you can move or delete the parts yourself.

## Undo it

Right-click for these:

| Choose | On | What it does |
|---|---|---|
| **Clear Cuts** | A part | Takes off that part's cuts |
| **Delete Settings File** | The title | Clears the track choices. The parts stay joined and keep their cuts. |
| **Separate** | The title | Makes the parts ordinary files again. The cuts and the title's track choices are deleted. |

## What's next

- **[Splitting Files](03b-Splitting-Files)**: make several files from one.
- **[Remux Workflow](03-Remux-Workflow)**: choose tracks, save settings and run.
- **[Transcode Workflow](04-Transcode-Workflow)**: make the joined file smaller.
