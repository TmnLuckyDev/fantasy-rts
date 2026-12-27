# AI-462: minimap and explored land on a phone

Branch `c/ai-462-map` from 24c95640, worktree `.tmp/ai-400f`. Not pushed, not released. Presentation only: no rules, save or checksum change.

## Changed

- **Small minimap** shows only the explored part, in the same box and with the map's shape. Steps .3 .35 .4 .5 .6 .7 .8 .9 1 of the map, at least 20 cells each way, one cell of margin. It never gets smaller during a match, holds still while the explored part fits, and holds still under a finger.
- **What the crop is made of:** the seat's explored cells, plus its own start mine and quarry and the enemy headquarters once found. Never anything unexplored, so it says nothing the large MAP view does not already say.
- **Move or Attack Move armed:** the widened minimap shows the whole map, so a unit can still be sent far into unexplored land.
- **Large MAP view:** unchanged, whole map.
- Attack mark and order ping outside the shown part are held just inside the edge.
- One mapping for drawing, camera taps, order taps and the view rectangle (`FirstMatchMiniMap.ToMap` / `ToWorld`). This also removes an old half-cell offset between dots, terrain and taps.
- **Camera:** the land between the bars always holds an explored cell, 4 cells inside it (`FirstMatchRuntime.KeepExplored`).
- **Explored land out of sight:** fog over the ground 128 to 88 of 255 (classic art 136 to 96), remembered props .48 to .65, minimap dimming .62 to .74.

Start window (seat 0): First Land 29x21 of 36x26, Ashford 44x20 of 88x40 (twice as large), Ashford Expanded 53x24, Pinewatch 39x22, Ironbreak 43x22, Twinmere 48x26 of 160x88.

## Results (tree 9b7a3558)

- One `RunOpeningEconomy` run: marker present, `minimap_fog=1 minimap_window=1 camera_limit=1`, asserts throw. Pins 864 of 864, none changed.
- Updated old assertions: minimap dimming range (.65 to .8 of visible), tap position (cell centre), pan into the black (now also ends on explored land).
- Web build 22519924 bytes (before 22514687).
- Browser pictures at 360x640 and 412x915 on local ports 4291 and 4292, no page errors: `.tmp-lab/ai462/sheet.png` (before on top of after for each size), `.tmp-lab/ai462/shots/`. In the 412 picture a tap at x 330, y 88 centres the view rectangle there.

## Not verified

No physical phone (browser touch emulation only). No online match; seat 1 only in the fixture (window, camera limit). No attack outside the shown part in a browser (all of the seat's own things lie inside it). The "explored" pictures use fog written into the saved match, not scouting.

## Weak

- On wide maps the box is low, so the explored part fills its height and much of the width stays empty; only a taller box would change that.
- A step or a recentre moves the minimap picture at once, with no animation.
- At the camera limit the screen can still be mostly black, with a strip of explored land in one corner.
- Explored land is lighter but the change is moderate.

## Exact next action

The coordinator merges `c/ai-462-map`, then the user judges the minimap and the explored-land shade on a phone.
