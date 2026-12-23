# AI-397 melee pile-up

## Measure

`FirstMatchFixtureVerifier.MeleePileup.cs`: 15 fighters a side (8 blade, 3 polearm, 4 ranged) fight in the open, at the player's Hall and at a player's Barracks, Human vs Orc and Elf vs Undead, drawn with the painted art. Frames every 20 ticks while both sides have 6 fighters. Each unit's opaque sprite pixels are sampled and charged to what is drawn over them (other units, buildings). "Half uncovered" is the share of living unit samples with at least half their drawn body free. The shares do not depend on zoom: the camera is orthographic, so normal and zoomed-out views scale every sprite alike.

## Cause, before the fix

| | Human vs Orc | Elf vs Undead |
| --- | --- | --- |
| Half uncovered | 56.2 % | 46.3 % |
| Units sharing a simulation cell with another | 58.1 % | 64.3 % |
| Body covered by units (of which same cell) | 37.6 % (16.6) | 43.6 % (20.8) |
| Body covered by buildings | 16.4 % | 14.2 % |
| Half uncovered if buildings did not exist | 61.8 % | 53.3 % |
| Half uncovered if other units did not exist | 83.1 % | 85.0 % |

Units on units is the dominant cause, and shared cells are its core: attackers that reach a target from the same cell stop there. Sprites are also taller than a cell (about 1.4 cells against a 0.93 cell row step), so neighbours overlap too. Roofs come second and only at buildings (19 to 31 % of the body there).

## Fix (presentation only, no rules change)

The brief allows a rules change because cells are shared, but presentation reached the target, so none was made. Quantum, parity, goldens and saves are untouched.

- **Fan-out** (`FirstMatchMotion.Crowd`): a standing combat unit with a hostile about 5 to 10 cells away takes a free drawn spot around its cell (spots at least 1.0 cell apart across or 1.35 up, at most 1.5 cells from the cell). A held spot is kept while it stays free, a newcomer moves nobody, the order is deterministic, and at most 48 new spots are picked per frame. The whole view moves (sprite, ring, bar, sort depth), and taps and combat effects already follow the drawn spot. Walking units and units with no foe near behave as before.
- **Roof fade** (`FirstMatchRoofFade`): a building whose drawing covers a fighting unit is drawn at 40 % opacity, held 0.6 s after the last one leaves.
- **Tap cover** (`Covered`, AI-392): a faded roof no longer hides a unit from the tap.

## Result

Share of living unit samples with at least half the drawn body uncovered (target 80 %). "Strict" counts the 40 % roof as cover.

| Fight | Before | After | After, strict |
| --- | --- | --- | --- |
| Human vs Orc, open | 68.7 | 96.3 | 96.3 |
| Human vs Orc, Hall | 49.2 | 80.8 | 62.3 |
| Human vs Orc, Barracks | 49.1 | 71.3 | 59.3 |
| Human vs Orc, all | 56.2 | 83.6 | 73.7 |
| Elf vs Undead, open | 53.4 | 89.0 | 89.0 |
| Elf vs Undead, Hall | 45.0 | 88.0 | 67.0 |
| Elf vs Undead, Barracks | 38.9 | 81.5 | 68.5 |
| Elf vs Undead, all | 46.3 | 86.8 | 74.4 |

The target is met for both pairs as a whole with a faded roof counted as see-through. It is not met at the Human Barracks (71.3), and not at any building if the faded roof counts as cover. Units drawn under half a cell apart fall from 45-48 % to 14-17 %. The mean drawn offset of a standing fighter is 0.54 to 0.64 cells, at most 1.49.

Cost at 1,000 fighting units (editor, Mono): the crowd pass takes 2.39 ms against 1.17 ms without the fan-out, and the first frame 1.0 ms.

## Open

- A drawn unit can stand up to 1.5 cells from its simulation cell. Range is unchanged, so a fanned melee unit can look farther from its target than it is.
- Behind a faded roof the units look washed out: the AI-319 silhouette is still drawn on top of the see-through roof.
- Fighters that are walking are not fanned, so a moving crowd still overlaps. A unit that starts walking glides back to its cell while it moves.
- Stability is checked for a still group (a held spot does not move when a newcomer arrives). Flicker during a long live fight was not watched frame by frame.
- AI-411 tap areas follow the drawn sprite, so no tap rect needs the offset added.
- `QuantumSim/Tools/bootstrap.ps1` ends with `PARITY_FAILED compare` (slice parity) in this worktree, before any change of this card. No rules changed, so world parity and goldens were not run.

## Checkpoint 2026-12-23

**Status:** done, not playtested by a person.

**Commits** (`c/ai-397-melee-pileup`): `f94b718a` measure (its numbers are wrong: the enemy was hidden by fog), `5ae65e42` merge of `origin/main` (d5179faf), `e9089dbb` fix and corrected measure, then this report.

**Run:** `RunOpeningEconomy` on the code of `e9089dbb` (plus a temporary state dump, removed before the commit): `AI004_OPENING_FIXTURES_SUCCEEDED` with `melee_pileup=1`, `tap_area=1`, `touch_flow=1`, `builder_visible=1`; 689 pins, 0 changes against `.tmp/pins-current.txt`. Web build `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18793508`, `Web.wasm.unityweb` SHA-256 `609a400693bdcc8216f19eab45ec358b8ee99133d2445b87210c99a31c7ea90a`, `Web.data.unityweb` `5931a641d0f71fa8829826d99e6bf28503f9d7bf62855ebfb32b159313e5c95f`.

**Screenshots** (412x915, DPR 2, headless Chromium with SwiftShader, same injected fight in both builds): `.tmp/ai-397/unity/Logs/shots/{human-hall,human-open,elf-hall,elf-barracks}-{before,after}-{normal,far}.png`. The `far` shots of the open and Barracks fights may not show the fight centred.

**Next:** the game-playtester replays one fight at a Barracks and one at a Hall on a phone and says whether the drawn offset and the see-through roof read well while units walk.
