# AI-400c: painted Orc Scout, siege, Dwarf units, harbours and ships

Branch `c/ai-400c-ships-units`, worktree `.tmp/ai-400c`, base AI-400a (`6fff8ef9`). Blender and Python only; no Unity code or asset was changed, nothing was imported.

## Delivered

1. Orc Scout: war boar with rider and back banner (replaces the tiny, thin Human-style scout on the Orc seat).
2. Orc Siege Engine: log bone-thrower (Orc no longer needs the Human art).
3. Dwarf Siege Cannon (bronze-hooped cannon) and Dwarf Tunnel Pathfinder (badger rider with lantern).
4. Harbours for five races, states idle, c1, c2, c3, d1, d2, rubble. Damage is shape only (holes, snapped crane, broken timber); no flame or smoke.
5. Transport Ship for five races and the five warships.
6. Build-menu icons: none made, they are not needed (see below).

## Import list

Units (all four facings by the existing rule: S, E, N baked, W mirrors E; clips idle 4, walk 5, attack 5, death 5). Sources are `art/out/ai400c/units/<u>/<u>_atlas.png`, `<u>_atlas_mask.png`, `<u>_atlas.json`. Use `_atlas_mask.png`, not `_p8`. `scale` is the `draw_scale` in the JSON (runtime unit scale stays 1.1 x draw_scale). Pivot is in cell pixels from the top left.

| file `<u>` | kind id | race | cell | scale | pivot |
| --- | --- | --- | --- | --- | --- |
| orc_scout | Scout | orc | 170 | 0.76 | 85,130 |
| orc_siege | Siege Engine | orc | 150 | 0.74 | 75,120 |
| dw_cannon | Siege Cannon | dwarf | 170 | 0.76 | 85,130 |
| dw_pathfinder | Tunnel Pathfinder | dwarf | 170 | 0.78 | 85,130 |
| hu_transport | Transport Ship | human | 170 | 0.86 | 85,122 |
| orc_transport | Transport Ship | orc | 170 | 0.86 | 85,122 |
| dw_transport | Transport Ship | dwarf | 170 | 0.86 | 85,122 |
| el_transport | Transport Ship | elf | 170 | 0.86 | 85,122 |
| un_transport | Transport Ship | undead | 170 | 0.86 | 85,122 |
| hu_warship | Warship | human | 170 | 0.90 | 85,122 |
| orc_warship | Warship | orc | 170 | 0.90 | 85,122 |
| dw_warship | Iron Warship | dwarf | 170 | 0.90 | 85,122 |
| el_warship | Grove Warship | elf | 170 | 0.90 | 85,122 |
| un_warship | Dread Warship | undead | 170 | 0.90 | 85,122 |

Buildings (cell 256, one S frame per state, `draw_scale` 0.943, pivot 128,250, shadow png included). Sources are `art/out/ai400c/<race>/harbor/harbor_atlas*` and `harbor_shadow.png`. Use `BuildingScale` 0.71.

| source race folder | runtime prefix | kind id |
| --- | --- | --- |
| human | harbor | Harbor |
| orc | orc_harbor | War Port |
| dwarf | dwarf_harbor | Iron Dock |
| elf | elf_harbor | Willow Harbor |
| undead | undead_harbor | Drowned Pier |

The JSON file names inside the building atlases are `harbor_*` in every folder; renaming to the runtime prefix must also rename the file names inside the JSON, as for AI-400a.

## Notes for the Unity card

- `FirstMatchAtlasArt.Atlases` is keyed by kind only. `Scout`, `Siege Engine`, `Warship` and `Transport Ship` are shared between races, so units need a (kind, race) table like the building `ByRace` table. `Has` currently refuses a non-human `Scout`; that rule has to go for Orc.
- Unit prefixes `hu_`, `orc_`, `dw_`, `el_`, `un_` work with `RaceOfPrefix` (`hu_` falls through to human).
- Build-menu icons: `FirstMatchAtlasArt.BuildingPortrait(kind, race, team)` already renders an icon from a building atlas. The build list and `DrawKindIcon` in `FirstMatchRuntime.cs` still draw the classic `FirstMatchKindArt.Build`; switching them is a code change and needs no new art.
- Ship shadow png holds the hull shade and a broken ripple ring. The runtime draws one shared ellipse under units, so the ripple appears only if the import uses the png.

## Contact sheets

- `art/out/ai400c/sheets/units.png` (Orc and Dwarf units beside existing units, real size on grass)
- `art/out/ai400c/sheets/ships.png` (ships on water)
- `art/out/ai400c/sheets/harbors.png` (all states, five races, sample blue seat)

## Reproduce

- Units: `sh art/run400c.sh <unit>...` (needs the Human reference atlas JSON in `art/out/scout` and `art/out/siege`).
- Harbours: `sh art/run400c_harbor.sh <race>`.
- Checks: `python art/pipeline/check400c.py` (team share, frames touching the cell edge); building gates print from `checks_building.py`.

## Check results (2026-12-23)

- `check400c.py`, all 14 units: clips idle 4, walk 5, attack 5, death 5; mean seat-colour share 20 to 38 percent (lowest single frame 11.5, dw_pathfinder).
- Frames that touch the cell edge: orc_scout 3, dw_cannon 3, hu_transport 2, orc_transport 2, el_transport 1, un_transport 1, el_warship 1 (all death frames), dw_warship 1 (attack E frame 3, the bolt tip). The rest have none.
- `checks_building.py`: all gates pass for all five harbours (mask share floor 20).

## Checkpoint 2026-12-23

Status: art finished and committed on the branch; not imported. Exact next action: the Unity card imports the list above and judges it in a normal match.

## Weak points and not verified

- Nothing was seen in the game; all judgements are from composited sheets.
- The harbour art has its water strip on the camera side. The simulation lets a port stand with water on any side (`TouchesWater`), so the strip can face away from the real water.
- Harbour mask share is 23 to 39 percent; the gate floor used is 20, lower than the 30 used for style metrics, because deck and water fill much of the cell.
- The Dwarf harbour vault is close in shape to the Dwarf settlement dome. The Dwarf cannon reads mostly bronze.
- The Scout attack clip is never played (damage 0).
- Provenance rows A2-0410 to A2-0412 are drafts without Art Director approval.
