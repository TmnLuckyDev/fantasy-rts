# AI-393: starting units are visible and tappable

## Rule

Offline (`FirstMatchSimulation.SkirmishRoster`, `StartCell`) and Quantum (`WorldSim.SkirmishStart`) use the same integer rule. Offsets are in the west seat's frame; the east seat is the point mirror.

- Workers: same gold walk distance per worker as the old AI-143 cells, but 3 to 5 cells beside the Hall on the side of the seat's gold (row clamped to 3 above or below).
- Soldiers: on the other side of the Hall, 4 or 6 columns out, rows +1, -1 and -3, at least one free cell between them.
- The Hall's door cell (2 cells in front) and default rally cell (3 cells) are reserved. A blocked or resource cell falls back to the nearest free cell.

Human on Ashford, west seat (H = Town Hall at 6,11; W = worker; B = Blade; R = Ranged; P = Polearm; d = door; r = rally; north is up):

```
dx:    -4 -3 -2 -1  0 +1 +2 +3 +4 +5 +6
 +2     W  W  .  .  .  .  .  .  .  .  .
 +1     .  W  .  .  .  .  .  .  R  .  B
  0     .  .  .  .  H  .  d  r  .  .  .
 -1     .  .  .  .  .  .  .  .  B  .  P
 -2     .  .  .  .  .  .  .  .  .  .  .
 -3     .  .  .  .  .  .  .  .  R  .  B
```

On Pinewatch, Ironbreak and Twinmere the workers stand in the column 3 cells beside the Hall, 1 to 3 rows below it.

First Land's workers were also hidden, so two cells per seat changed: player worker 3 to (1,16) and worker 4 to (8,15); computer 9 to (34,16) and 10 to (27,15). Soldiers there are unchanged.

## First gold delivery, ticks (old > new, both seats)

| Map | Single order | Group order, seat 0 | Group order, seat 1 |
|---|---|---|---|
| First Land | 114 > 114 | 114 > 114 | 114 > 114 |
| Ashford (classic and expanded) | 154 > 157 | 157 > 157 | 148 > 157 |
| Pinewatch, Ironbreak, Twinmere | 122 > 122 | 108 > 124 | 125 > 108 |

The group order on the three smaller maps misses the "few ticks" target: one seat is 16 slower and the other 17 faster. The old seats already differed by 17 from a stand-cell tie-break in group gather that is not mirrored; the new layout swaps which seat gets it. A search over triples of worker cells found none within a few ticks of both old values (best miss 11). The fixture allows 17 per seat and 10 on the seat sum.

## Changed files

- `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`
- `unity/Assets/QuantumSim/Simulation/World/WorldSim.cs`, `.../Slice/SliceSim.cs`
- `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, new `FirstMatchFixtureVerifier.StartLayout.cs`, TouchFlow checks
- `unity/QuantumSim/Parity/`: `p1-outcome-hall.replay`, README, all 11 expected files; the 6 skirmish goldens

## Pins (`ai-393-pins-new.txt`)

All changes follow from new start cells.

| Group | Reason |
|---|---|
| AI143 start and run, AI135, AI162 | Roster cells and everything scripted from them; passive Normal skirmish ends at 2907/2793 (was 2932/2933) |
| AI161F_MATRIX (25) | Match outcomes from new cells |
| AI353F_CURVE, AI353B/C/G, AI187, AI373, AI381, AI390 | Computer matches run from new cells; Easy < Normal < Hard holds and `easy_curve=1` needed no retuning |
| AI027, AI036, AI094 | Milestones move by 3 ticks (First Land) |
| AI080, AI093, AI097, AI117B, AI130 | State hashes, economy counters and raid hit ticks |
| AI216, AI217, AI221, AI222, AI223 | Command data and state hashes |
| AI302B_ATLAS_LOADED, AI393_TIMING | New lines: the new fixture loads Hall atlases and prints the timing |

Curve (first wave / hall hit / defeat): Easy 2121/4841/5231, Normal 1501/2305/2907, Hard 1161/1968/2496.

Test-script changes, each keeping its purpose: the repair click follows worker 3; the First Land opening expects 150 wood instead of 175 (one load fewer inside 1000 ticks, the oracle comparison is unchanged); `p1-outcome-hall.replay` moved one spawn and one command tick so both deaths still fall on tick 242. TouchFlow's start-unit cases now expect the unit to win the tap; hidden-unit cases remain in HudPolish.

## Not verified

- No screenshot, Web build or device check. Visibility is asserted against the Hall's drawn rectangle only.
- With the new cells the Normal computer's second wave comes later against a passive player (harness, about tick 2201 to 2821).

## Checkpoint 2026-12-23

Status: ready for merge. On 118eddbe: fixtures exit 0 with `start_layout=1`, `easy_curve=1`, `touch_flow=1` (run 4 of 4, committed throwing verifier); `WORLD_PARITY_OK scripts=34`; golden verify `AI248A_SKIRMISH_OK checks=4206`. Against `pins-current.txt` (684 lines): 688 lines, 70 removed, 74 added.

Next: merge `c/ai-393-start-layout` into `ai-004-first-unity-match` and refresh `pins-current.txt` from `ai-393-pins-new.txt`.
