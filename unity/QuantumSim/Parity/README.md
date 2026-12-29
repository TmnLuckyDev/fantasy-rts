# Quantum parity

Use .NET SDK 5.0 and Node.js. From the repository root:

```powershell
dotnet run -c Release --project unity/QuantumSim/Tools/OracleRunner -- unity/QuantumSim/Parity/ai-221.replay ai-221.jsonl
node unity/QuantumSim/Tools/compare-summary.mjs ai-221.jsonl ai-221.expected.jsonl --areas=match,units,bank,queues,fog,buildings
```

## Scenario catalog

| Scenario | Tier | Map | Seat 1 | Areas exercised |
|---|---|---|---|---|
| `ai-224.replay` + `ai-224.extras` | Legacy slice | First Land | Scripted, with computer thinking paused | Retired as a parity check (AI-414): the Quantum side was removed. The three-path OracleRunner invocation still plays it on the oracle. |
| `ai-221.replay` | P2 baseline | Twinmere Basin | Computer and recorded orders | 428 orders over 3,000 ticks. Economy, construction, training, progression, hero combat, ferry boarding/unloading and seat-0 fog. |
| `ai-222.replay` | P2 baseline | Twinmere Basin | Human | 329 orders over 3,000 ticks. Both seats build, explore, train, research and ferry with independent fog. |
| `p1-fight-chase-anchor.replay`, `p1-fight-chase-return.replay` | P1 (AI-454) | First Land | Flagged computer, thinking off | The anchor of an attack-move against a fleeing Grunt; the leash filter before the ranking when a Defend runs out (row `defend <tick> <unit> <homeX> <homeY>`). |
| `p1-fight-chase-far.replay`, `p1-fight-chase-attack.replay` | P1 (AI-466) | First Land | Flagged computer, thinking off | A Defend that runs out outside the idle leash; a direct Attack during an attack-move chase. |
| `p1-fight-chase.replay` | P1 (AI-454) | First Land | Flagged computer, thinking off | Chase limit: attack-move against a fleeing Grunt, idle Footmen answering a passing raider and an Archer and walking home, an Attack order that keeps following. |
| `p1-economy-first-land.replay` | P1 (AI-237) | First Land | Flagged computer, thinking off | Gather of all three resources by both seats, group rings, Return, Stop, Move and back, passage crossing, 6 rejected orders. 1,500 ticks. |
| `p1-economy-ashford.replay` | P1 (AI-237) | Ashford Crossing | Human | Dwarf vs Undead, finite stock (60 gold, 60 stone per deposit), race loads (29 / 23), tapped deposits, exhausted deposits. 2,400 ticks. |
| `p1-economy-pinewatch.replay` | P1 (AI-237) | Pinewatch Vale | Flagged computer, thinking off | Elf vs Orc, unlimited stock, file-map deposits and A* routing. 1,500 ticks. |
| Planned P1 area scripts | P1 | First Land and one file map | Per area | Area owners add bounded movement, economy, fog, combat, construction, queues, ferry and race-ability scripts with expected summaries at ten-tick intervals. |

| Area | Replay baseline | P1 scenario and checkpoint focus |
|---|---|---|
| Movement and commands | AI-224 and AI-222 | First Land passage and a file-map water crossing. Check ordered moves, positions, accepted/rejected commands and unit orders. |
| Economy and population | AI-224, AI-221 and AI-222 | First Land gather/drop-off and a finite-stock file-map deposit. Check resource banks and used/reserved population by seat. |
| Buildings and queues | AI-221 and AI-222 | Place two foundations, finish them in queue order, then train and cancel at a producer. Check building HP/work and ordered producer and worker queues. |
| Fog and exploration | AI-221 and AI-222 | Explore from both seats and withdraw one scout. Check each seat's explored and visible counts. |
| Combat and hero abilities | AI-224, AI-221 and AI-222 | Resolve melee and ranged hits plus race abilities. Check living IDs, HP and orders at each checkpoint. |
| Ferry and naval | AI-221 and AI-222 | Board, cross and unload in Twinmere Basin. Check unit positions and orders alongside the ship. |
| Whole-match outcome | AI-221 and AI-222 | Continue through a headquarters defeat in the dedicated whole-match gate. Check the outcome and the first tick that reports it. |


Run the P1 economy scripts on both sides with `powershell -File unity/QuantumSim/Tools/world-parity.ps1` (areas match,units,bank,buildings; `queues` and `fog` are empty placeholders on the Quantum side until AI-238 and AI-240). The expected files are oracle output of `gen-p1-economy.mjs` scripts. AI-366: all checked-in `*.expected.jsonl` (p1-movement, p1-economy, p1-combat, ai-221, ai-222) were regenerated from the current oracle (`OracleRunner <replay> <file> --computer=off` for p1-*, default for ai-221/222). `world-parity.ps1` does not read them, so regenerate them after any rule change. The script now also fails when a Train/Build kind in a `p1-*.replay` is not in `rules-export.json` (`Tools/check-replay-kinds.mjs`).

Regenerate the P2 recordings with `MatchReplayBatch.Record -replayOut <file>`; add `-replayNoComputer 1` for AI-222. Commands execute in file order before the step out of their scheduled tick. The `nocomputer` setup token selects two human seats. `--computer=off` pauses thinking while preserving seat rules; `--computer=on` requires a computer seat. The default follows the script.

## Summary version 2

UTF-8 JSON Lines. The first object has `format: "ash-and-iron-summary"`, `version: 2`, the resolved `map`, booleans `computer` and `computerSeat1`, the `soldierCounters` table fingerprint, and the replay's `ticks` and `every`. The comparison rejects differing fingerprints before comparing checkpoints. `p1-soldier-counters.replay` exercises counter hits. Write a row at scheduled tick zero, at multiples of `every`, and at the final scheduled tick. The scheduled `tick` keeps increasing if the simulation stops at an outcome.

| Area | Snapshot |
|---|---|
| `match` | Oracle `stateTick`, cumulative external command counts `accepted` and `rejected`, `outcome`, `outcomeReason`, and `outcomeTick` (null until resolved). |
| `units` | Living units by ascending id. Each row has `id, team, kind, x, y, hp, order, cargo, cargoType`. Order and cargo keep the oracle's values, including internal anchor encoding. |
| `bank` | `bank` in seat order, gold/wood/stone per seat. `used` and `reserved` are population by seat. |
| `queues` | Active producer records by building id with the ordered kind IDs and remaining ticks. Construction records `worker, active, sites` by worker id. Preserve the order of waiting sites. |
| `fog` | Per-seat arrays of undiscovered, explored and currently visible cell counts. The computer's untracked fog is `[0,0,0]`. |
| `buildings` | Living structures and headquarters by ascending id, with `id, team, kind, x, y, hp, order, work`. |

Header and checkpoint coverage are always checked. Selected areas compare exactly, including order and integer values. Extend the contract with a version or a new opt-in area so existing snapshots retain their meaning. Exit codes are 0 for equality, 1 for a selected-area difference and 2 for input or format errors. Unversioned AI-224 text files retain the legacy comparator and its explicit `--defend-as-idle` flag.

## Deviation register

Record deviations before accepting them. Include an ID, owner, area/tier, scenario and tick, expected/observed data, reason, named compare flag if approved, and the fixture that bounds the deviation.

| ID | Owner | Area/tier | Scenario and tick | Expected / observed | Reason | Compare flag | Fixture |
|---|---|---|---|---|---|---|---|
| AI-224 legacy labels | Quantum slice owner | Units / legacy | AI-224 Defend checkpoints | Oracle Defend / slice Idle | The slice omits retaliation labels and their encoded anchor | `--defend-as-idle` (legacy only) | AI-224 slice parity (retired, AI-414) |
| AI-237 none | Quantum world | Economy / P1 | all three p1-economy scripts | none: 0 diffs at tolerance 0 in match, units, bank, buildings | none | none | `Tools/world-parity.ps1` |

## AI-239 movement scripts and register rows

`p1-movement-first-land`, `p1-movement-ashford` (file map, A* route step) and `p1-movement-pinewatch` (file map, 90 extra units, a refused `no_room` group) come from `gen-p1-movement.mjs`. Header rows `spawn <seat> <Role> <x> <y>` (between `every` and the first `cmd`) add extra units at tick 0 on both sides (OracleRunner and `WorldParity.Make`), so groups have 10+ members. They cover group Move, Advance and Retreat with slots, slot sharing between groups, the First Land passage queue (up to 13 units inside it), and rejections (rock cell, duplicate, foreign id, Hall id, single Retreat, single worker Advance). Contact is avoided: no hostile combat unit within 3 cells of a mover.

| ID | Owner | Area/tier | Scenario and tick | Expected / observed | Reason | Compare flag | Fixture |
|---|---|---|---|---|---|---|---|
| AI-239 none | Quantum world | Movement / P1 | all three p1-movement scripts | none: 0 diffs at tolerance 0 | none | none | `Tools/world-parity.ps1` |
| AI-239 stubs | Quantum world | Movement / known gaps | Advance/Raid/Defend target acquisition; slot visibility; Elf ambush | not modelled: Advance walks like a Move, a hostile on a slot cell blocks it even in fog | needs fog (AI-240) and combat (AI-241) | none | `WorldMoveTest` (Raid route) |

## AI-241 combat scripts and register rows

`p1-combat-first-land` (Human vs Orc, seat 1 flagged computer), `p1-combat-ashford` (Dwarf vs Undead, two human seats, file map) and `p1-combat-pinewatch` (Human vs Orc, flagged computer, file map) come from `gen-p1-combat.mjs`. They cover melee 6 against 6 with an Advance that meets enemies, ranged 4 against 4 at 4 cells (arrows in flight), worker retaliation and the Defend order set by retaliation (anchor in `cargo`), a mixed 20 against 20 (Blades, Polearms, Ranged, plus Ghouls against Delvers), single Attack orders (accepted and refused), a Hall assault ending in Victory (death, removal, population, outcome), and the computer-seat rule (only Blades answer CallDefenders on a flagged seat 1). Tolerance 0 on units (id, position, exact hp, order, anchor), bank, match and buildings.

| ID | Owner | Area/tier | Scenario and tick | Expected / observed | Reason | Compare flag | Fixture |
|---|---|---|---|---|---|---|---|
| AI-241 none | Quantum world | Combat / P1 | all three p1-combat scripts | none: 0 diffs at tolerance 0 at every checkpoint (also at every tick in a one-off run) | none | none | `Tools/world-parity.ps1` |
| AI-224 legacy labels (resolved for the world) | Quantum world | Units / combat | Defend checkpoints | The world path emits the oracle's Defend order and anchor exactly (retaliation is real); the slice keeps `--defend-as-idle` | the 30-unit slice has no retaliation | legacy slice only | `p1-combat-*` and AI-224 slice parity |
| AI-241 stubs | Quantum world | Combat / known gaps | seat visibility; Elf ambush; towers, walls, siege (AI-242); research, heroes, abilities (AI-243..245) | not modelled: every combat visibility check answers through `SeatSeesCell` (true); scripts start orders at tick 3 and keep armies out of reach at tick 0 (the oracle's persisted fog is stale for units spawned at tick 0), keep group destinations beyond the enemy group (a hostile on a slot cell blocks it only while the seat sees it) and avoid Elf | needs fog (AI-240) | none | `WorldCombatTest` |

## AI-242 structure scripts

Both scenarios run on First Land with two human seats. One-tick checkpoints capture the exact order of damage, construction, upgrades, repairs and movement.

- `p1-structures-tower` orders a Guard Tower and two enemy workers. At tick 385 the tower finishes its first upgrade (460 to 545 HP). The first target takes 25 damage on the same tick and the second stays at 55 HP. A bulk order upgrades that tower to 630 HP at tick 565. A second tower hits the enemy headquarters for 15 HP at tick 897, matching the Unity oracle.
- `p1-structures-wall` builds and bulk-upgrades three wall cells. The enemy worker crosses the wall column at (12,10) at tick 500. The first siege impact at tick 617 reduces the center wall from 460 to 422 HP. Its first repair pulse at tick 740 restores 20 HP and costs one stone. Siege destroys it at tick 1088 and the returning worker crosses (12,12) at tick 1144.

## AI-248a Skirmish nav ruleset
`RuntimeConfig.WorldNavRuleset` ("oracle" default, "skirmish") is a checksummed frame field (`WNavRuleset`). Every `p1-*` oracle script runs under Oracle and stays equal at tolerance 0. Skirmish is not oracle-equal on purpose (no A* route step, FF-to-SLOT): it is gated by P3 invariants, the bounded-divergence gate and the Quantum-against-Quantum goldens `skirmish-*.golden` (checksum every 50 ticks for 700 ticks of the six movement and combat scripts, written by `WorldSkirmishTest -skirmishPhase golden -writeGolden 1`).

| Row | Side | Area | Scope | Difference | Reason | Owner | Gate |
|---|---|---|---|---|---|---|---|
| AI-248a ruleset | Quantum world | Movement and combat / Skirmish only | group Move/Advance/Retreat and every walk | by design: hop fields only, one field per group goal, slots by field cost, local step into the slot, no 81-unit refusal | AI-278 option b (scale) | RTS expert rules on shape and thresholds | `WorldSkirmishTest` (basic, golden, divergence) |

## AI-243 progression scripts

- `p1-progression` uses the `pvp1v1` Hall rules and checks Hall 2 and 3, rejected early hero requests, all seven research lines, the tower hit enabled by Reach and Fortress Engineering raising its maximum HP. The optional eighth field on the replay `settings` row selects the Quantum progression profile. The oracle uses the explicit progression flag in the preceding field.
- `p1-progression-ai221` replays the six accepted AI-221 Research and UpgradeHall rows at the original ticks and seats on a prepared First Land opening. Map-specific Blacksmith/War Forge IDs 23 and 28 become 13 and 15. The original AI-221 recording also includes computer decisions, such as the seat 1 Hall upgrade at tick 460. The reduced fixture retains only recorded progression commands and their construction setup.
- Both scenarios use the optional `progression` summary area. It compares each seat's Hall tier, Hall timer, research levels in generated table order and active jobs ordered by site ID.

## AI-331 fight scripts (AI-320, AI-340, AI-341)

`gen-p1-fight.mjs` writes five First Land scripts (human against Orc, both seats human, orders from tick 3, groups out of sight at tick 0): `p1-fight-acquire` (melee and Pikeman at 4 cells, Archer at 6), `p1-fight-leash` (the target runs, the chaser gives up and walks home), `p1-fight-worker` (idle and gathering workers hit by Grunts, Stop and Move that the fight must not override), `p1-fight-priority` (two Footmen against an Archer, a nearer Grunt and a Peon; Defend switches by rank) and `p1-fight-overkill` (four Archers against three Advancing Grunts, arrows in flight cover a target). The port is `WorldSim` in `CombatTargets.cs` (acquire, ranking, overlay, pending arrow damage) with hooks in `CombatRules.cs` and the unit loop in `WorldSim.cs`; the overlay state is `WorldUnit.FightTarget/FightHome/FightUntil` (checksummed with the frame).

| ID | Owner | Area/tier | Scenario and tick | Expected / observed | Reason | Compare flag | Fixture |
|---|---|---|---|---|---|---|---|
| AI-331 none | Quantum world | Combat / P1 | all 29 p1 scripts (24 earlier, 5 fight) | none: 0 diffs at tolerance 0 in match, units, bank, queues, fog, buildings, progression | none | none | `Tools/world-parity.ps1` |
| AI-331 gaps | Quantum world | Combat / known gaps | Hard raider worker preference; abilities (Steady Aim, Shield Wall, auras) in the arrow prediction | not modelled (computer AI-247, abilities AI-245) | the port has neither yet | none | none |

## AI-480 hall defense and Ogre scripts

`gen-p1-hall-ogre.mjs` writes two seat mirrors that exercise the three-cell range edge, one-second firing interval, full hall HP and the Ogre's single extra target. The Ashford replay keeps an Elf fighter concealed at the range edge until a friendly Scout arrives. The separate save fixture loads old hall HP and advances the match.

## AI-296 outcome scripts

`p1-outcome-hall` records Victory when the enemy Hall and a Peasant die on tick 320. `p1-outcome-draw` records Draw when both Halls and a Peasant die on tick 266. Both write every tick. AI-480b retimed the Peasant orders for the 2,000 HP halls.

`p1-outcome-surrender*` (AI-270, `Surrender` carries no ids): `-surrender` (seat 1 gives up on tick 21, a later surrender is refused), `-surrender-both` (both on one tick: Draw), `-surrender-hall-winner` and `-surrender-hall-loser` (the `p1-outcome-hall` script with a surrender on the death tick: a surrender by the side whose Hall stands makes it a Draw, by the side whose Hall falls changes nothing and the reason stays `headquarters`).

## AI-459 starting-hero scripts

`gen-p1-hero-start.mjs` writes five scripts with a `heroes <seat0>,<seat1>` row (0 = the race's first hero, 1 = the second; absent = no starting hero, so every earlier script is unchanged). Together they cover all five races and both kinds: three on First Land (a starting hero is killed and recruited again), one on Ashford Classic and one on Pinewatch (start cells, ids, move, cast). `WORLD_PARITY_OK scripts=50`.
