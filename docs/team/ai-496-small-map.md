# AI-496: the small map always shows where you are

Branch `c/ai-496-small-map` (from int/batch4 53ad4210). Drawing and input only: no rule, state hash or save change.

## Cause (F1)

Not the zoom steps. A Move or Attack Move tap on a map could leave `mapMousePress` true for good: the mouse copy of the tap started a press, the touch gave the order, and the release was swallowed by the quiet time. Both maps hold still under a press, so the small map froze on the old window. Reproduced on the frozen 9a93c1b1 build: Army, Attack Move, MAP, tap far east, HIDE MAP; the window stayed at the western half.

## Changed

- A map press is forgotten as soon as no finger and no mouse button is down (`ForgetReleasedPresses`), and a swallowed release ends the press.
- The small window also holds the screen's view and the seat's own units and buildings. A window that must move moves only as far as needed.
- The window changes only on a repaint, so a press is read against the picture on the screen.
- Explored land never exceeds the box (the box has the map's shape; the largest window is the whole map), so "follow the view when the land is too wide" never arises.

## Cost, for the user to judge

On low maps the phone's view is taller than the old start window, so the small map starts less zoomed. Start window at 412x915, old to new: Ashford 44x20 to 62x28, Ashford Expanded 53x24 to 62x28, Pinewatch 39x22 to 45x26, Ironbreak 43x22 to 50x25, First Land 29x21 to 36x26 (the whole map), Twinmere unchanged. To get the old start zoom back, require only the middle of the view (not its top and bottom edge) to lie inside the window.

## Checks

- `quick.sh`: `small_map=1 minimap_fog=1 minimap_window=1 camera_limit=1 map_messages=1 wall_release=1 map_orders=1 hold_box=1 top_minimap=1 army_tiles=1 empty_groups=1 blocked_spot=1 hud_defects=1`. `small_map` was rerun alone after its joiner setup was corrected: green. Full fixture and pins not run (coordinator runs them on the joined version).
- Web build of 1b1baa81 (`bytes=19388990`), headless Chromium, 412x915 touch, Easy, Ashford Classic: the F1 steps now give the whole map with the army and the view frame; a press on the small map then moves the camera there.
- Pictures (not in git): `.tmp/ai-496-shots/`; before: `.tmp/review-20261229/pics/84-enemy.png`.

## Not verified

A real phone; an online match (seat 1 only as a fixture); 320x568, 360x640 and 740x360 in a browser (fixture only); a real mouse.

Next: the playtester repeats the F1 steps on the joined version and judges the start zoom.
