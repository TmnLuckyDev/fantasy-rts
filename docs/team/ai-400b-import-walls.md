# AI-400b import painted settlements, walls and Human Stables

## Checkpoint 2026-12-23 (Game Coder)

- Status: ready for merge. Branch `c/ai-400b-import-walls`, origin/main dc9ee026 merged in (7c06724a). Not pushed.
- The painted art now draws the Settlement and wall of all five races and the Human Stables. Ghost, wall line preview, construction, damage, rubble/death ghost, HUD portrait and Preload use the race of the owning seat. `?art=classic` is unchanged.
- Presentation only. No rule, simulation or balance change.

## Changes

- 11 atlases in `Art/Wave2/<Race>/Buildings/Resources` (settlements and Stables from fb3df0d7, walls from 6fff8ef9), `_atlas_mask.png`, metas cloned from the Human farm set.
- `FirstMatchAtlasArt`: table keyed by (kind, race). Unit lookups unchanged.
- `ApplyBuilding`: walls sit 0.02 units further from the camera, so a unit in the same row wins the sort tie.
- `FirstMatchRuntime.BuildingBodyAt`: walls keep sort order 6 in the tap pick, as classic walls have, so a painted wall's footprint does not take taps from the building beside it.
- HUD portrait: every painted building now shows its painted piece (before, buildings showed the classic sprite).
- Fixtures: new `art_by_race=1`; `art_default` classic-kind list and atlas count updated; `start_layout` passes the race.

## Sorting and taps

- A unit in front of a wall draws over it. Walls now y-sort like other painted buildings.
- A unit one cell behind is covered at most at the very bottom by the post (about 2 CSS px at normal zoom, with the seat-colour silhouette through it). Classic walls are drawn under units, so this is slightly more than before.
- Taps still use the simulation footprint joined with the sprite bounds. A tap on an opaque wall pixel now goes to the wall, as with other painted buildings.

## Cost (against the release of 72bc89ba, same Unity tree as e9387d16)

- Release `Build/`: 18,809,056 to 19,073,327 bytes (+264,271; data +259,450, wasm +4,821).
- Texture memory (RGBA32, per race in the match; a match loads two): Human +5.26 MiB (settlement 2.09, wall 0.42, Stables 2.76), Orc +2.76, Dwarf +2.45, Elf +2.52, Undead +2.60.

## Screenshots

`unity/Logs/ai400b/` in this worktree (not committed), 412x915 at DPR 2, Web build of 38804dc3, port 4262, no art parameter.

- `<race>-built.png`, `<race>-states.png` (all five races), sheets `sheet-built.png`, `sheet-states.png`.
- `<race>-hover.png`, `sheet-ghost.png`: Settlement ghost (mouse; on touch a single building places on tap with no ghost first).
- `human-drag.png`: wall line preview by touch drag. `human-built-classic.png`: `?art=classic`.

The race was picked in the real lobby and ghost and wall line were made with real taps. The buildings in `built` and `states` were written into the browser save and resumed through the menu, not built by play. Rubble was not captured; the fixture checks it.

## What reads badly

- A north-south wall run is a column of separate posts, not a curtain; ends are flat stubs.
- Wall damage (d1, d2) is hard to see at phone size; the HP bar carries it.
- The construction bar is wider than a wall cell, so bars of neighbouring walls under construction merge into a dark block.
- The Elf briar wall is thin and busy; its thorns barely read.
- The build menu icons are still classic art (not in this card).

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy` on 7c06724a (main dc9ee026 merged): exit 0, marker `AI004_OPENING_FIXTURES_SUCCEEDED` with `art_by_race=1`.
- Pins: 689 lines against `pins-current.txt` (689), with `AI302B_ATLAS_LOADED ms=*` masked and both sorted: no differences.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19079048`, from 38804dc3, before the merge of AI-404 (Easy computer only) and before the fixture-only commit; not rebuilt. `Web.wasm.unityweb` SHA-256 fcb78baf426750eb6b5c4ed42ec2c581616683bc9f50ad43aa83d938fb50423e, `Web.data.unityweb` d718fb9fcf4046bfe15fe0813b77cb74c92f1911cd335dcd39e0e86d67b313e0.

## Next action

Coordinator merges `c/ai-400b-import-walls` and refreshes `pins-current.txt` (no pin changes).
