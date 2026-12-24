# AI-436 Construction damage

Status **Ready for coordinator gates**. Owner Codex Coder. Base `879b41be` includes AI-425 simultaneous strikes, AI-435 worker passage and AI-429 match stats. Implementation `fe867074`. Windows, .NET SDK 5.0.401, OracleRunner Release. Project editor Unity 6000.6.5f1. No Unity target built.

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
- Saves already persist HP and work. A pre-card save resumes from the values it stored, including wounds still present when it was saved. No schema change. A separate .NET run wrote a pre-card Farm save at tick 1 with work 1 and 98 HP. The patched save loader finished that Farm at tick 100 with 296 HP after the attacker was removed.

## Computer building losses

The existing `FirstMatchEasyBot` played New, Average, Good and Passive on Ashford Classic, at offsets 0, 47, 93, 141 and 187, up to 24,000 ticks. Totals below count the computer's `buildingsLost[1]`, including a razed Hall, in 20 games per difficulty. The harness read the counter from the bot's end state without changing the scripted orders.

| Difficulty | New | Average | Good | Passive | Total before ? after |
| --- | ---: | ---: | ---: | ---: | ---: |
| Easy | 0 ? 0 | 5 ? 5 | 5 ? 5 | 0 ? 0 | 10 ? 10 |
| Normal | 0 ? 0 | 2 ? 2 | 5 ? 5 | 0 ? 0 | 7 ? 7 |
| Hard | 0 ? 0 | 0 ? 0 | 5 ? 5 | 0 ? 0 | 5 ? 5 |

No per-run loss count, outcome or end tick changed. The AI-404 late attack at Easy offset 0 also stayed at one building lost and Victory at tick 29987.

## Existing fixture expectations

The extracted non-Unity fixture bodies produced 39 identical lines before and after, without assertion failures. Exact values exercised include the 235 HP at work 40 and 550 HP at completion for an undamaged Barracks, the wall's 360 HP at completion and 460 HP after the level upgrade, both AI-080 stats vectors and the six `MapRaidPin` first Hall hit ticks. The compared logs also cover `AI135_SKIRMISH_PASSIVE`, `AI187_COMPUTER_PASSIVE`, `AI161F_MATRIX`, `AI353F_CURVE`, `AI353G_NATURAL_SCOUT`, `AI353F_DETERMINISM`, `AI390_EASY_NEW` and `AI390_EASY_AVERAGE`. No asserted fixed number changed in that subset. The full Unity fixture remains the check for other pins.

## Parity and goldens

38 before/after OracleRunner world replays with computer thinking off and stats on. 37 summaries were byte-identical. In `p1-structures-wall`, wall 15 first differs at tick 124, 77 → 37 HP. It completes at tick 178 in both runs, 360 → 320 HP, and is gone at tick 1056 → 1024. Wall 14 ends at 308 → 270 HP. Final state hash `ffbfb85768a5ccbe` → `177a82934e2bc524`. Expect Quantum Oracle to match. All 11 replay outputs with checked-in JSONL expectations and the legacy AI-224 oracle summary were also unchanged between builds. The six combat/movement replays that feed Skirmish goldens show no oracle changes, so AI-436 has no confirmed Skirmish golden changes. Run all six Quantum checksums to verify the Skirmish route.

Logs in `.tmp/ai436`. Both OracleRunner Release builds and the focused fixture builds passed. Replay kind validation passed for 69 entries. `git diff --check` passed. Quota data was unavailable. The full Unity fixture, Quantum compilation, parity comparison and Skirmish goldens await the coordinator.

Next action. Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-436-construction-damage` and check for `construction_damage=1`.
