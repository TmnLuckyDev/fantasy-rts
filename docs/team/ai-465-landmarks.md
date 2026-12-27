# AI-465: one landmark on each map

Branch `c/ai-465-landmarks` (worktree `.tmp/ai-424`, from d961e8fa). Painted art only; `?art=classic` is unchanged. Presentation only: no rule, passability, map data, save or checksum file changed. No marker on the minimap or the big map, and no colliders, so taps act as before.

## What and where

| Map | Landmark | Cells | Why there |
|---|---|---|---|
| Ashford Classic | Half-sunk mill wheel with the mill's old piles | water 43..44 x 19..20 | The exact middle of the map, between the two bridges |
| Ashford Expanded | Seven standing stones: one upright in the river, six fallen flat on the banks | upright on water 87..88 x 43..44; ring centre 87.5,39.5, radius about 4.3 | The middle of the map is the river through the middle meadow and no cell there is impassable land, so only the stone in the water may stand; the six on grass are flat and lie under the units |
| Pinewatch Vale | Giant dead white pine | forest 50..52 x 36..37 | Deep in the wood that is as far from one hall as from the other. The trees on its own six cells are not drawn |
| Ironbreak Pass | Two chain piers and a broken colossal chain | rock 64..65 and 70..71 x 50; one torn link flat in the gap | Side passage north-west of the middle, on the halfway line. It is the clearest place where two rock masses face each other left to right; the middle pass faces up and down, where a chain cannot be seen as a chain |
| Twinmere Basin | Drowned bell tower | water 72..74 x 56..57 | North-west mere near its east shore, on the halfway line |
| First Land | A ruined gate: broken arch seen from the front, a low broken pier across the pass, keystones flat on the track | arch wholly on rock 17..18 x 15 (north of the pass); pier on rock 17..18 x 9 | The middle pass. An arch spanning the track north to south did not read and covered units. The outer ridges do not work: the camera stops at the map edge, so an arch there would be cut off by the top bar, or cover walkable ground from the bottom |

Each piece is shown with its own cell's fog, like a tree: hidden unexplored, dimmed explored, full in sight. Standing pieces sort by their foot and hide units with the same outline as trees and rocks. Ridge stones are not drawn on the chain piers' and south arch foot's cells.

## How it is made

`Runtime/FirstMatchLandmarks.cs` (the table), `FirstMatchEnvArt.AddLandmark`, `Art/Wave2/Env/Resources/landmarks_*` (13 pictures, one atlas 1024x528). The pictures are baked with Blender 4.5 by `art/landmarks/run.sh` in the AI-312 painted environment pipeline. `art/` is not committed: the sources are in `.tmp/ai-424/art/landmarks` and `.tmp/ai-424/art/human`. Keep them if the worktree is removed.

Sizes on the map in cells (width x height, about 60 picture pixels to a cell): pine 3.3 x 6.1, tower 2.7 x 5.4, wheel 2.8 x 2.6, chain pier with its half 2.6 x 2.9 (6.3 across both), gate arch 2.0 x 2.9, broken pier 1.9 x 1.5, standing stone 1.5 x 2.8, fallen stone about 2.2 x 1.7.

## Results

2026-12-27, final code 6f885c26.

- One full fixture run (`RunOpeningEconomy`): exit 0, marker present with `ground_detail=1` and `landmarks=1`. Pins compared with `.tmp/pins-current.txt`: 1034 and 1034, none added or removed. World parity not run (no rule change).
- Web build 19,177,165 bytes, 79,531 (0.08 MB) more than the AI-456 build (19,097,634). Three builds used.
- Pictures (Human, device scale 2) in `.tmp/ai-424/.tmp-lab/ai465`: `f-{412|360}-{map}-{near|near-far|dim|hidden}.png`, sheets `s-f{412|360}-{kind}.png`. Hidden: no landmark and no minimap marker on any map. At 360x640 the explored pictures show only part of most landmarks because of where the camera stood; use the 412 sheet for dimming.

## Arch redo, 2026-12-27 (code 046228ba, with ai-004 87f5249d merged)

- Full fixture run: exit 0, `landmarks=1`. Pins: 1034 and 1034, only the load times in four lines differ. The fixture now measures which walkable cells the opaque pixels of each standing picture lie over on screen: arch, pier, stone, pine and tower 0; wheel 7 (paddle tips, old piles); chain 6 west and 3 east (the hanging chain reaches into the side passage). Only the wheel and chain are listed as exceptions. Three unused exception entries were removed after the run; the run's log shows 0 for them, and the Web build compiled the file.
- Web build 19,199,272 bytes (includes the AI-463 icons).
- Pictures: `.tmp/ai-424/.tmp-lab/ai465/g-{412|360}-firstland-*.png`, sheets `s-g{412|360}-firstland.png`.

## Weak points

- The broken pier south of the pass is low and reads as a stump of wall; the gate stands just north of the pass, not over it.
- The seven stones ring is cut by the river. Only one stands; the six flat ones read partly as boulders.
- The chain is at a side passage (x 67, y 50), not the middle pass, and covers 9 walkable cells there.
- The wheel is small and its paddle tips overhang the banks. Ships can overlap the wheel, tower and river stone.
- Flat pieces have small grass tufts that are drawn under units.

## Not verified

Real phone, Android, an online match with two clients, frame time, other races in pictures, a live tap on a landmark (only that there are no colliders), and the big MAP view (by code it draws terrain only).

## Exact next action

The user looks at `s-g412-firstland.png` in `.tmp/ai-424/.tmp-lab/ai465`; the coordinator then merges `c/ai-465-landmarks`.
