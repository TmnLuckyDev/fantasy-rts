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

The first version of this report overstated some numbers: the measure counted two bodies drawn at exactly the same depth as both uncovered. That is fixed, and these figures replace the earlier ones. Share of living unit samples with at least half the drawn body uncovered (target 80 %).

**Live fight**, stepped at 60 fps through the runtime's own render path (what is on screen mid-fight, hops and settling included), Human vs Orc:

| | Open, without | Open, with | Hall, without | Hall, with |
| --- | --- | --- | --- | --- |
| Half uncovered | 64.2 | 88.8 | 46.2 | 83.1 |
| Same, faded roof counted as cover | 64.2 | 88.8 | 46.2 | 58.5 |
| Offset jump, largest per frame (cells, limit 0.15) | 0.042 | 0.042 | 0.042 | 0.042 |
| Offset direction reversals per unit per 10 s (limit 2) | 1.31 | 0.32 | 2.52 | 0.33 |
| Held spot swapped while standing, per unit per 10 s (limit 0.5) | - | 0.26 | - | 0.42 |
| Roof fade toggles in the whole fight | - | 0 | - | 1 |

**Settled frames** (fight frozen, fan-out run to rest), before and after: Human vs Orc 52.2 to 79.6 (strict 69.9), Elf vs Undead 43.2 to 84.1 (strict 71.8). Human vs Orc is 0.4 under the target on this measure. A spot radius of 1.8 cells instead of 1.5 reaches 81.2, at the price of units drawn farther from their cell; it was not taken.

"Drawn minus cell-interpolated" jumps up to 2.0 cells in a frame and the drawn position up to 0.93 cell, **with and without the fix alike**. That step comes from the existing walk interpolation, not from the fan-out, and is visible as a small pop in the current game. It needs its own card.

Cost at 1,000 fighting units (editor, Mono): the crowd pass takes 3.69 ms against 2.06 ms without the fan-out.

## Second round (coordinator review)

- **Silhouette behind a faded roof:** units now mark their pixels in the stencil, and a faded building uses a twin material that skips them and writes none. A unit behind a see-through roof keeps its normal colours and has no silhouette. Unfaded buildings work as before.
- **No twitch:** a fighter takes a spot after standing 0.25 s, keeps it through walks shorter than 0.6 s, stays a fighter 1 s after the last foe, and its offset moves at most 2.5 cells a second. A unit that changed cell never pushes one that did not. A faded roof stays faded 1.5 s after the last cover.
- **Browser:** ten frames about 200 ms apart (DevTools screencast) of the Human Hall, Elf Hall and open fight show gradual movement and no out-and-back: `.tmp/ai-397/unity/Logs/shots/burst-{human-hall,elf-hall,human-open}.png`. SwiftShader is slow, so this is not a smoothness test on a phone.

## Open

- A drawn unit can stand up to 1.5 cells from its simulation cell. Range is unchanged.
- At a building, much of the gain comes from seeing through the roof.
- The drawn position pops up to 0.93 cell in a frame, as before this card.
- A gliding unit does not play its walk animation.
- AI-411 tap areas follow the drawn sprite, so no tap rect needs the offset added.

## Checkpoint 2026-12-23, second round

**Status:** done, not playtested by a person.

**Commits** (`c/ai-397-melee-pileup`): `f94b718a` measure (numbers wrong, enemy hidden by fog), `5ae65e42` merge of `origin/main` (d5179faf), `e9089dbb` first fix, `beb3a164` second round, then this report.

**Web build** of `beb3a164`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18795019`.

**Run:** `RunOpeningEconomy` on `beb3a164`: `AI004_OPENING_FIXTURES_SUCCEEDED` with `melee_pileup=1`, `tap_area=1`, `touch_flow=1`, `builder_visible=1`, `art_release=1`, `seat_colours=1`; 689 pins, 0 changes. `Web.wasm.unityweb` SHA-256 `e3cd8a1e54c792ae850ce6edff5e87f1f204679ad7378174af74632972efffa9`, `Web.data.unityweb` `5f875a5f0ed54954b35dc69960bc289c69d5f2f6a31b28ff3c28eb8833ee9615`.

**Next:** the game-playtester watches one Barracks fight and one Hall fight on a phone and judges the see-through roof and the glide.
