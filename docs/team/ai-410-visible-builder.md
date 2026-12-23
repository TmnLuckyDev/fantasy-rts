# AI-410 The builder is visible in the painted art

Status: Done (2026-12-23), ready to merge.

## Cause

The painted art puts units, buildings and props in one sorting order and sorts them by the foot pivot (the lower on screen, the nearer). A painted
building's pivot is the centre of its ground contact, on its centre cell, and it is about 3.4 cells wide (Barracks). The worker builds from a cell at
distance 1 (repairs from 1.4, the Hall from 2). North of the site it sorts behind the building; east and west it is a tie on the same row. Only the
south side showed. Classic art draws buildings at sorting order 6 under units at 10, so it never had the problem.
A second fault: the construction bar over the middle of the building was the runtime's GUI bar, placed from the world bounds of a tilted sprite.

## Fix (presentation only)

- `Runtime/FirstMatchBuilderView.cs`: a building or repairing worker that stands at its own atlas-drawn site gets a sort depth just in front of it,
  by moving its drawing along the view direction of the orthographic camera. The pixel position, the simulation cell and the rules do not change.
  A building nearer the camera still covers it. Ring, boot cue and contact shadow move with it. Tap tie-break reads the same depth.
- Construction bar in painted art: one world bar above the finished building's height, about 5 CSS px thick; the GUI bar is not drawn. Classic unchanged.
- Merged AI-400b (painted walls, settlements, Stables). Painted construction and damage bars are no wider than the footprint (walls about .82 of a
  cell); a queued wall segment with no work yet shows no bar.
- A lifted builder is tapped by its whole drawing.

## Checks (code commit 826e80b4, origin/main ff407c8c included)

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with 660 keys including `builder_visible=1`, `art_by_race=1`, `army_cap=1`.
- `builder_visible`: for all five races, at a Farm and a Barracks (building N, S, E, W; repairing the four corners), at the Hall (repairing, eight spots)
  and at a wall segment inside its line, the uncovered share of the worker's opaque pixels is 1.00; without the move the worst side is 0.00.
- Pins: 689 lines, equal to `.tmp/pins-current.txt` (ms masked; `AI137_NAV_BUDGET` timing line left out, as in the baseline).
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED bytes=19075873`; `Web.wasm.unityweb` SHA-256 ca50aa5c1c37ca9491454411b967097822573cd718912d2b0e63b4a9def58d18.
- Unity Web emulated phone (Windows 10, Chromium, 412x915, DPR 2, touch), port 4265: Human, Orc, Undead, Barracks built from the west and from the north.
  Worker and hammer visible in all six; one thin bar. Screenshots in `.tmp/ai-410/shots/` (`grid.png`), not committed.

## Open

- A bar of a site placed just south of another building lies across that building's lower edge (it is drawn over everything).
- A builder drawn in front of its site can look as if it stands on the lower floor or scaffold.
- Walls were not placed in the browser (the script's taps do not draw a wall line); covered by the fixture only. No physical phone, no online match run.
- Found, not changed: `BodyAt` and `BuildingBodyAt` take their screen rect from `Renderer.bounds`, which on the tilted camera is about a third of the drawn
  height. Only lifted builders use the full rect.
- Process: one quick fixture run started while two other Unity main processes were up (the count was printed, not gated). Later runs waited.

## Next action

Coordinator: merge `c/ai-410-visible-builder`; then a playtester builds a wall and a second building by touch on the live build.
