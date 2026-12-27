# AI-468: a match starts faster, and the terrain keeps unexplored land hidden

Branch `c/ai-468-fast-start` (worktree `.tmp/ai-400f`), from main 2d401306. Presentation only: no rule, map, save, checksum or online start file changed. `?art=classic` is drawn as before.

## Commits

- 1763ca4e: the ground painter is faster, byte for byte the same picture.
- 2e90b778: the menu's map is painted while the menu is up; ridge props no longer make and destroy a shadow.
- 18d49519: the terrain no longer tells about unexplored land (must-fix added from the review of AI-456 and AI-465). It sits on top of the two speed commits; the branch merges as a whole.

## Where the time went (Web, before)

PLAY NOW to the first playable frame, main 2d401306, desktop GPU, CPU not slowed, per stage in ms:

| Stage | Ashford Classic | Ashford Expanded | Twinmere | Whose |
|---|---|---|---|---|
| Ground paint | 335 | 615 | 878 | this card |
| Ridge stones | 59 | 134 | 0 | this card |
| Forest and site props | 36 | 118 | 134 | this card |
| Ground detail (scatter, meshes) | 15 | 57 | 51 | this card |
| Fog start | 21 | 67 | 58 | this card |
| Unit and building atlases (`FirstMatchAtlasArt.Preload`) | 193 | 161 | 179 | AI-467's file, not touched |
| Unit views | 34 | 27 | 49 | unchanged |
| Match setup and save | 27 | 68 | 34 | unchanged |
| First simulation tick after the world is up | about 40 | about 350 | about 270 | Simulation, not touched (editor timing) |

## What changed for speed

- The painter mixes three floats instead of `Color` and `Color32` structs, skips every mix whose weight is zero, and looks up once per cell whether an edge or another cell type can reach it. Compared byte for byte with the old painter on all six maps: identical (hashes and 0 differing pixels). In the editor it is 3 to 4 times faster.
- While the menu is up, the chosen map's ground and fog grain are made at most 10 ms a frame, after the menu has held that map for 15 frames. PLAY NOW takes what is ready and finishes the rest at once. Nothing unfinished is ever shown, and the match, the computer and the online start are not moved. No memory is kept for another map once a match runs.
- A ridge filler or flat landmark piece is made without a shadow instead of making one and destroying it.

## Times

Final code (18d49519) against main 2d401306, both with the CPU as it is and slowed 4 times through the developer protocol (a rough stand-in for a phone). Headless Chromium with the GPU, 412x915 at scale 2, Human against Orc, Normal. "Waited" = the menu held the map for a few seconds before PLAY NOW; "at once" = PLAY NOW within 0.1 s of choosing the map, so nothing was prepared. Milliseconds from the click to the end of the last long frame, median of three runs, base and final taken in turns in one sitting. Other agents' Unity builds ran at the same time.

| Map | Before | After, waited | After, at once | Ground paint before / waited / at once |
|---|---|---|---|---|
| First Land | 740 | 810 | 665 | painted behind the menu at page load |
| Ashford Classic | 1619 | 960 | 1338 | 409 / 4 / 264 |
| Ashford Expanded | 2858 | 1932 | 2695 | 731 / 11 / 548 |
| Pinewatch Vale | 2201 | 1277 | 1998 | 798 / 15 / 431 |
| Ironbreak Pass | 2655 | 1659 | 1986 | 711 / 13 / 453 |
| Twinmere Basin | 2636 | 1777 | 2153 | 1021 / 16 / 534 |

CPU slowed 4 times, one run per map, very noisy (frames of 50 to 900 ms after the start), so only the direction can be trusted. Time spent in long frames, in seconds, and the ground paint in ms:

| Map | Before | After, waited | After, at once | Ground paint before / waited / at once |
|---|---|---|---|---|
| First Land | 1.7 | 1.5 | 1.4 | - |
| Ashford Classic | 7.7 | 2.8 | 3.3 | 2135 / 4 / 459 |
| Ashford Expanded | 13.0 | 6.8 | 7.7 | 3223 / 32 / 1189 |
| Pinewatch Vale | 9.3 | 3.6 | 5.2 | 3093 / 39 / 1109 |
| Ironbreak Pass | 7.5 | 5.1 | 7.2 | 1775 / 43 / 1167 |
| Twinmere Basin | 7.7 | 5.1 | 6.7 | 2441 / 41 / 1489 |

Against the goal "no more than before AI-456" (then 60 to 220 ms for the ground): met with a large margin when the menu has been up for a moment. At once, the ground alone is still 260 to 550 ms in this sitting and 175 to 325 ms in a quieter one before the fog fix, so on the large maps it is above that range. No build from before AI-456 was timed.

Still in the way, largest first, none of them in this card: the first simulation tick on a large map (editor: 150 ms Pinewatch, 190 Ironbreak, 270 Twinmere, 350 Expanded, against about 40 on Classic), the atlas preload (about 180 ms on a desktop, AI-467's file), then the forest and stone objects (90 to 250 ms, this card's kind of work: they could be made during the menu too).

## Unexplored land

- The painted ground is one still picture under the fog, so it no longer reads mine, quarry or forest cells at all. Each gets a soft piece of floor or trodden earth that is drawn only when its own cell is explored.
- Every flat piece is drawn only when its own cell, and the neighbour it depends on (fern at a wood, reeds and pebbles at water, grass at a road, surf), is explored. The meshes hold explored pieces only and are remade for a 16 x 16 chunk when one of its cells is first seen.
- A ridge joint needs both cells. A ridge stone beside open land is drawn as if that land were rock until it has been seen, then takes its rim shape.
- Grass dressing and scattered decor no longer change beside a hidden mine or wood.
- A landmark piece is drawn only when every cell its picture frame lies over is explored (all six maps). Tall pieces such as the white pine and the bell tower therefore appear later than before.
- Fixture `VerifyFogLeak` (key `fog_leak=1`).

The picture differs from before around deposits and fog borders: a wood's floor is now soft round blobs without the dark hem, mines and quarries have their earth only once seen, and grass stands up to mines and quarries.

Not covered: `?art=classic` still paints mines and forest into its ground, as it did before. In the painted ground, rock, water, road and bridge still blend up to about half a cell into the neighbouring cell, as before AI-456.

## Results

2026-12-27, final code 18d49519.

- One full fixture run (`RunOpeningEconomy`): exit 0, marker present with `ground_detail=1 ground_ahead=1 landmarks=1 fog_leak=1`. Pins against `.tmp/pins-current.txt`: 1046 and 1046 lines, no differences.
- Web build 19,218,113 bytes. `Web.wasm.unityweb` SHA-256 71b1a0f90921cc4612e1406bbd6fff5b81c0e32efe94a2b46cad10b3a944dc5f; kept in `.tmp-lab/ai468/web-4`.
- Painter identity (1763ca4e, before the fog fix): old and new painter give the same bytes on all six maps, painted and classic art.
- Start views of Ashford Classic, Pinewatch Vale and First Land side by side (`.tmp-lab/ai468/sheet-*.png`): practically the same to the eye.
- Memory: at the start of a match the detail meshes hold explored pieces only (less than before); the piece list is kept in managed memory (worked out: under 1 MB on the largest map). With the whole map explored the meshes are as before plus one quad per forest, mine and quarry cell. Not measured.

## Not verified

A real phone, Android, an online match, the big MAP view, a match played on until large woods are explored (look of the new forest floor on a large scale, the pop when a stone takes its rim shape, the cost of remaking a chunk, fill rate of the floor pieces), frame time in the match, memory, the Elf, Orc, Dwarf and Undead starts, Play Again and a resumed save in the browser, landmarks in pictures after the new fog rule.

## Weak points

- Without a wait at the menu the large maps are only a little faster; most of what is left is outside this card.
- The wood floor has lost its dark hem.
- Landmarks are drawn when their whole frame is explored; the frame is a box, so a corner that only holds sky keeps it back.
- `?art=classic` still shows deposits in its ground.

## Exact next action

The coordinator merges `c/ai-468-fast-start` and has a playtester scout a large map (Ashford Expanded or Pinewatch) on a phone, looking at the woods, the ridge rims and how soon the landmark appears, and timing PLAY NOW.
