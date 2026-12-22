# AI-319 Race seat colours and occlusion silhouettes

## Checkpoint 2026-12-22 (Game Coder)
- Status: done, committed on `c/ai-319-colours-occlusion`, not pushed. Presentation only: no simulation change, pins identical.
- Root cause of blue Orcs: every seat colour was picked by the team index (`mats[team & 3]`, the minimap race test, `owner == 0 ? BlueLinen`), so team 0 (the player) was always Cobalt, also when playing Orc. `?oshow` only made it visible, it put Orc units on team 0.
- Rule: `FirstMatchSeatColour` (Runtime). Palette 0 Cobalt, 1 Vermilion, 2 Violet, 3 Marigold, 4 Emerald, 5 Teal. Defaults Human Cobalt, Orc Vermilion, Dwarf Marigold, Elf Emerald, Undead Violet. Seat 1 that repeats seat 0 takes the next palette colour (Human mirror Cobalt/Vermilion, Orc mirror Vermilion/Violet). Used by atlas materials, portraits, death ghosts, default-art ramps and cloth, corpse bars and minimap dots.
- Occlusion: stencil. Buildings (atlas mats `_StencilRef 1`, default-art structures and props via `OccluderSprite`) write 1; atlas units write 0 over their body; one `OcclusionSilhouette` child per atlas unit (order 30, flat seat colour at 55 percent) draws only where 1 is left. Both seats, all visible atlas units. Default-art units get none. `?occl=0` (dev builds) switches it off.
- Dev switches (dev builds only): `?seat=orc,human` (also lifts the mirror lock), `?cshow=1` (units behind the Hall and tree, two seat-1 units).
- Checks: bootstrap codegen (needed after merging main), merged tree compiled, one `RunOpeningEconomy` run exit 0 with `seat_colours=1`, all 574 pins equal to `.tmp/pins-current.txt` (only the 13 AI308 table rows are extra in the raw log).
- Captures: `unity/Logs/ai319-shots/`. Frame cost under software GL on the 40-unit d20 scene: 38.9 ms off, 39.8 ms on (about 2 percent).
