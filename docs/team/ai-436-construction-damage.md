# AI-436 Construction damage

Status **In Progress**. Owner Codex Coder. Base `879b41be` includes AI-425 simultaneous strikes, AI-435 worker passage and AI-429 match stats. Implementation `fe867074`. Windows, .NET SDK 5.0.401, OracleRunner Release. Project editor Unity 6000.6.5f1. No Unity target built.

Both main simulations credit the change in cumulative integer construction HP, then resolve the existing queued melee strikes. Zero HP sites use the existing destruction and builder paths. Fortress Engineering credits the change at the current progress for foundations and keeps the existing HP-fraction rule on completed structures. The legacy Quantum slice also grows HP by deltas and defers hits on its buildable Barracks until builders act.

## Construction fixture

The pin is `construction_damage=1` with 40 `AI436_CONSTRUCTION` rows. The .NET harness ran 160 combinations including the no-attacker controls, seat mirroring, traversal reversal and a tick-2 JSON resume. Every build tick checks cumulative damage and builder HP. The fixture checks destruction, no resource refund, the builder's next order, ordinary repair and Fortress Engineering mid-build on a wall and tower.

Before, all five races finished at 100 ticks and 310 HP for Farms and 140 ticks and 550 HP for Barracks under each attack count. The patched undamaged controls matched those values. The attacked runs below all use same-race melee.

| Race | Farm 1 | Farm 2 | Farm 4 | Barracks 1 | Barracks 2 | Barracks 4 |
| --- | --- | --- | --- | --- | --- | --- |
| Human | 100 / 184 | 100 / 58 | Razed 25 | 140 / 406 | 140 / 262 | Razed 85 |
| Orc | 100 / 184 | 100 / 58 | Razed 25 | 140 / 406 | 140 / 262 | Razed 85 |
| Dwarf | 100 / 193 | 100 / 76 | Razed 37 | 140 / 418 | 140 / 286 | Razed 133 |
| Elf | 100 / 139 | Razed 73 | Razed 13 | 140 / 346 | 140 / 142 | Razed 25 |
| Undead | 100 / 193 | 100 / 76 | Razed 37 | 140 / 418 | 140 / 286 | Razed 133 |

Finished cells give tick / HP. A razed site has zero live HP.

## Other HP paths

- Drag wall pieces and tower foundations run the same construction step. Wall and tower level upgrades already add the max-HP difference.
- The build queue changes worker orders and leaves each site's HP and progress in place. Destruction advances past the lost site. Hall upgrades change tier and unlocks without an HP write.
- No separate buildable gate or wall-to-tower conversion exists in either simulation at this base. Tower placement uses the normal footprint check against live walls. Building a new tower on a cleared cell creates a new foundation.
- Saves already persist HP and work. A pre-card save resumes from the values it stored, including wounds still present when it was saved. No schema change.

## Parity and goldens

38 before/after OracleRunner world replays with computer thinking off and stats on. 37 summaries were byte-identical. In `p1-structures-wall`, wall 15 first differs at tick 124, 77 → 37 HP. It completes at tick 178 in both runs, 360 → 320 HP, and is gone at tick 1056 → 1024. Wall 14 ends at 308 → 270 HP. Final state hash `ffbfb85768a5ccbe` → `177a82934e2bc524`. Expect Quantum Oracle to match. The six combat/movement replays that feed Skirmish goldens show no oracle changes, so AI-436 has no confirmed Skirmish golden changes. Run all six Quantum checksums to verify the Skirmish route.

Logs in `.tmp/ai436`. Quota data was unavailable. The full Unity fixture, Quantum compilation, parity comparison and Skirmish goldens await the coordinator.

Next action. Finish the before/after scripted-player matrix and compare the affected existing fixture pins.
