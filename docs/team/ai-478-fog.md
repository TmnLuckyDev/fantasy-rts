# AI-478: the fog gives away nothing, and less black at the start

Branch `c/ai-478-fog` (worktree `.tmp/ai-424`), from d45d3201. No simulation, rule, map or save change.

## Part 1: the five findings of `codex-review-20261227d.md` (64c25c94)

All five were confirmed in the code.

1. and 2. The ground is painted with every unexplored cell as grass, painted and classic alike, rock, water, road, bridge, mine, quarry and forest under one rule. When cells are explored, the 32 x 32 blocks round them are repainted and copied into the ground texture. With everything explored the ground is byte for byte the old one. Decor is drawn once all cells its spot was chosen from (two round) are explored.
3. A room records its creator (`by`). A guest in a first round whose creator is not seated fails at once with "The host left. Cancel and ask for a new code." and can edit the code.
4. The tap ranks a painted body by the depth it is drawn at.
5. The fog grid is passed down to the stone reshaping; no delegate per refresh.

`fog_leak` now swaps unexplored cells for grass on all six maps, painted and classic, through the same hide and repaint calls as the match. New keys `tap_drawn`, `host_gone`.

## Part 2: the start

- Camera: a new match (under 100 ticks) is placed within 10 cells of the Hall where it shows the Hall, the own units, the start mine and quarry above the panel and the most explored land. The zoom stays the nearest one (zooming out only adds black). BASE and a resumed match are unchanged. Key `start_view`.
- Fog: painted mist in soft curled banks, lighter than before, with a darker rim against explored land, from the position alone. `?fog=vellum` (development builds) shows the other look tried. `?art=classic` unchanged.

## Results

2026-12-27, code 52637588 plus the fixture line of the next commit.

- Full run (`RunOpeningEconomy`): exit 0; pins 1046 against `.tmp/pins-current.txt` 1046, no differences. New keys `start_view`, `tap_drawn`, `host_gone`. `hud_polish` changed on purpose: a new match opens by the Hall, a played one on it.
- Release Web build: 19,214,613 bytes (AI-468 reported 19,218,113). Development build for the final pictures: `Web.wasm` SHA-256 04fd23210e02d3670e04c6c5546311e8d5f99a23b332b4fa86bcf39137da2c17.
- Explored cells in the start view (editor, Human, `start_view`): First Land 181 to 181, Ashford 191 to 207, the other three 172 to 184. The gain in area is small: the zoom was already the nearest and most explored land already fitted. The mist and the removal of the flat strip past the map edge are what show.
- Ground paint in the editor (ms): the ground with everything hidden is cheaper than the old full one (Ashford 158 against 238, Twinmere 476 against 483), and the first reveal costs 0 to 15 (Ashford Classic 15, Expanded 13, First Land 4). Where the menu had painted the ground ahead, that reveal is new time at the start. Ground and fog cost lines in the browser stayed at 2 to 12 ms (ground, painted ahead) and 2 to 43 ms (fog start), in the range AI-468 reported; no build of the parent commit was timed.
- Pictures (`.tmp-lab/ai478/`): `after/` (final code, six maps at 360 and 412), `before/` (an older Web build of this worktree, from before AI-468: same camera and fog code, not the parent commit), `s-before-*.png`, `s-after-*.png`, `looks.png` and `looks-game.png` (mist beside parchment brown). Mist was chosen: the brown reads as bare earth or dimmed road, the blue-grey cannot be taken for explored land.

## Weak points

- A resumed match with a large map mostly explored paints the hidden ground and then repaints most of it: up to about 40 percent more ground time than before (Twinmere, editor: 476 plus 203 ms against 483).
- A resumed match and BASE still centre the Hall, so on maps with the base near an edge a flat strip past the map can show above the command area.
- First Land is too small to fill a 412x915 view; a thin flat strip remains.
- Decor appears two cells later than before at the edge of the explored land.
- The mist is a still picture sampled four times a cell; close up it is soft rather than brushed.

## Not verified

A real phone, Android, a real online room (the host-gone path is checked by its rule and the driver's failure step, not by three clients), frame time and the cost of repainting while scouting on a phone, `?art=classic` in the browser, a tap on a raised hero in a real fight, allocation profiling.

## Exact next action

The coordinator merges `c/ai-478-fog` after the AI-475 and AI-476 changes and has a playtester start a match on each map and then scout on a phone, watching the ground as rock, water and roads come into sight.
