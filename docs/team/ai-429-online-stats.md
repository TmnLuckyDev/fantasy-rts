# AI-429 online match statistics

Implementation and managed verification are complete on `codex/ai-429-online-stats`, based on `198fe38c`. Owner is Codex. The result projection depends on AI-424 and AI-251, and uses the verified outcome frame from AI-270. Implementation commit is `0807dd7f`. Quantum and Unity gates are pending.

## Counter mapping

| Oracle call site | Quantum event and exclusions |
| --- | --- |
| `FirstMatchSimulation.NewMatchCore`, `NewMatchOnMap`, the PvP match initializer and `Step` call `Ensure` | `WorldSim.InitWorld` starts with zeroed globals. Starting bank, starting roster and replay-spawned actors use their existing initialization paths without stat increments. Offline save validation still checks the same fields and now allocates no temporary array. |
| `FirstMatchSimulation` calls `Delivered` on deposit | `WorldSim` credits `WGathered` by seat and resource at the existing bank credit, before clearing cargo. Loads and spending do not affect the tally. |
| `FirstMatchSimulation` and `FirstMatchScout` call `Trained` on successful spawn | `BuildRules.ProduceOne` in `BuildProduction.cs` counts both producer and Hall queues after `AddActor`. Workers count as units only. Finished scouts and heroes count as troops. Cancels, blocked spawns and raises do not count as training. |
| `FirstMatchSimulation` calls `Built` when work reaches completion | `BuildRules.BuildTick` counts the transition to Ready, including each wall segment. Placing, cancelling or replacing a foundation, and upgrading a finished building, do not add a completion. A replacement counts when its own build finishes. |
| `FirstMatchSimulation.ApplyDamage` and `SkillHit` call `Destroyed` on a live-to-dead transition | `WorldSim.ApplyHitEffects` in `CombatRules.cs` counts the same transition for ordinary hits, deferred melee, missile landings, retaliation and ability hits. HQs, walls and damaged foundations count as structures. Heroes, scouts, workers, ships and killed summons count as units. Overkill cannot count again, and cancellation, dismissal and demolition bypass the hit path. |
| `FirstMatchCorpses.Step` and `FirstMatchFerry.Sweep` directly increment `unitsLost` | `WorldSim.StepSummons` and `WorldSim.SweepFerry` count a summon expiring or a passenger sinking as one loss. Neither grants a kill. Boarding and unloading do not count. |
| `FirstMatchStats.Read` in the result screen, note and fixtures | `QuantumMatchView` reads cumulative counters, `RoomMatchView` maps both seats to local order and `FirstMatchRuntime.FillShadow` copies clamped values into the existing MatchState. `FirstMatchStats.Read` still computes army size and gold from the living roster. Copied summon IDs keep raised skeletons out while allowing trained Skeleton Warriors. |

`World.qtn` adds 20 `Int32` entries per frame, or **80 bytes** of global payload. There are ten entries per seat, with the three delivery counters grouped by resource. Updates allocate no simulation memory and their values are never read by game rules. The regenerated layout and checksums remain to be verified.

The offline launch now requires sight of the shooter. The online launch still requires sight of both endpoints. The gate surrounds the projectile drawing call, so the existing launch sound rule, hit feedback and simulation damage use their existing paths.

## Verification and gates

- OracleRunner built on Windows x64 under .NET SDK 5.0.401 with zero warnings and errors. All 38 existing P1 replays ran with computer thinking off, validating 25,314 checkpoints. Every counter started at zero, had the expected length and stayed monotonic. Dropping `stats` from the opt-in summary produced the same parsed rows as the default output. A rerun of the overkill script matched its 51 stats checkpoints after the allocation-free validation change.
- Managed compile passed for the runtime, the shared view, `RoomMatchView` and the new partial fixture using Unity 6000.6.5f1's managed references and Roslyn through dotnet. The managed harness ran the fixture's result projection and offline projectile visibility assertions, including repeated reads and partial or negative data. The two existing Quantum-dependent editor fixtures for online fog and online menu were stubbed in the temporary compile only.
- Expect one additional `online_stats=1` key in `FirstMatchFixtureVerifier.RunOpeningEconomy`. The new Unity fixture also checks the actual offline arrow pool and hit feedback with the shooter seen and hidden. AI-429 adds no offline gameplay or state-hash pin changes relative to the supplied base.
- The P1 `stats` area is off by default. From the worktree root, run `powershell -File unity/QuantumSim/Tools/world-parity.ps1 -Areas match,units,bank,buildings,stats`. Expect zero stats differences at every scheduled checkpoint. The checked-in expected JSONL summaries need no AI-429 refresh. The existing ferry replay covers boarding and unloading, so its zero losses do not exercise sinking.
- Both sets of Skirmish checksums are expected to change from the new globals. Regenerate all six `skirmish-{combat,movement}-{ashford,first-land,pinewatch}.golden` files after parity, using `AshAndIron.QuantumSpike.Editor.WorldSkirmishTest.Run -skirmishPhase golden -writeGolden 1`. Re-run the golden gate without the write flag and check the two-run cache-flush equality.
- Quantum generated field access, the Quantum simulation, `QuantumMatchView`, and the Quantum parity writer could not be compiled without code generation. Unity was not started and no build target was built. The native effects fixture, live result screen, Quantum parity and Skirmish goldens remain coordinator checks. The project editor is Unity 6000.6.5f1.

## Oracle final pins

Each seat column lists gold/wood/stone delivered, then units trained, troops trained, buildings built, buildings razed, enemies killed, units lost and buildings lost. The tick is the last scheduled checkpoint.

| Replay | Tick | Seat 0 | Seat 1 |
| --- | ---: | --- | --- |
| p1-abilities-classic | 750 | 0/0/0 0 0 0 0 3 0 0 | 0/0/0 0 0 0 0 0 3 0 |
| p1-abilities-racial | 800 | 0/0/0 0 0 0 0 4 1 0 | 0/0/0 0 0 0 0 1 4 0 |
| p1-build-ashford | 660 | 0/0/0 1 1 2 0 0 0 0 | 0/0/0 3 2 2 0 0 0 0 |
| p1-build-first-land | 1170 | 0/0/0 3 2 7 0 0 1 0 | 0/0/0 0 0 0 0 1 0 0 |
| p1-build-pinewatch | 720 | 125/0/0 3 3 4 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-build-queue-followup | 240 | 0/0/0 0 0 2 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-combat-ashford | 1600 | 0/0/0 0 0 0 0 10 10 0 | 0/0/0 0 0 0 0 10 10 0 |
| p1-combat-first-land | 1500 | 0/0/0 0 0 0 1 10 7 0 | 0/0/0 0 0 0 0 7 10 1 |
| p1-combat-pinewatch | 1400 | 0/0/0 0 0 0 0 20 7 0 | 0/0/0 0 0 0 0 7 20 0 |
| p1-economy-ashford | 2400 | 110/275/178 0 0 0 0 0 0 0 | 180/138/83 0 0 0 0 0 0 0 |
| p1-economy-first-land | 1500 | 150/175/25 0 0 0 0 0 2 0 | 575/50/100 0 0 0 0 2 0 0 |
| p1-economy-pinewatch | 1500 | 325/450/150 2 0 0 0 0 0 0 | 125/250/325 0 0 0 0 0 0 0 |
| p1-ferry-ashford | 180 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-fight-acquire | 600 | 0/0/0 0 0 0 0 2 1 0 | 0/0/0 0 0 0 0 1 2 0 |
| p1-fight-leash | 900 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-fight-overkill | 500 | 0/0/0 0 0 0 0 3 2 0 | 0/0/0 0 0 0 0 2 3 0 |
| p1-fight-priority | 600 | 0/0/0 0 0 0 0 1 2 0 | 0/0/0 0 0 0 0 2 1 0 |
| p1-fight-worker | 700 | 375/0/0 0 0 0 0 1 2 0 | 0/0/0 0 0 0 0 2 1 0 |
| p1-fog-elf-ambush | 100 | 0/0/0 0 0 0 0 1 1 0 | 0/0/0 0 0 0 0 1 1 0 |
| p1-fog-scouting | 240 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-heroes-dwarf | 3300 | 0/0/0 1 1 4 0 10 0 0 | 0/0/0 0 0 0 0 0 10 0 |
| p1-heroes-elf | 2300 | 0/0/0 1 1 0 0 10 0 0 | 0/0/0 0 0 0 0 0 10 0 |
| p1-heroes-human | 2300 | 0/0/0 1 1 0 0 10 0 0 | 0/0/0 0 0 0 0 0 10 0 |
| p1-heroes-orc | 2300 | 0/0/0 1 1 0 0 10 0 0 | 0/0/0 0 0 0 0 0 10 0 |
| p1-heroes-undead | 2900 | 0/0/0 2 2 0 0 14 3 0 | 0/0/0 0 0 0 0 3 14 0 |
| p1-movement-ashford | 2600 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-movement-first-land | 1800 | 0/0/0 0 0 0 0 11 2 0 | 0/0/0 0 0 0 0 2 11 0 |
| p1-movement-pinewatch | 2400 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-outcome-draw | 215 | 0/0/0 0 0 0 1 0 1 1 | 0/0/0 0 0 0 1 1 0 1 |
| p1-outcome-hall | 260 | 0/0/0 0 0 0 1 0 1 0 | 0/0/0 0 0 0 0 1 0 1 |
| p1-outcome-surrender-both | 60 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-outcome-surrender-hall-loser | 260 | 0/0/0 0 0 0 0 0 1 0 | 0/0/0 0 0 0 0 1 0 0 |
| p1-outcome-surrender-hall-winner | 260 | 0/0/0 0 0 0 0 0 1 0 | 0/0/0 0 0 0 0 1 0 0 |
| p1-outcome-surrender | 60 | 0/0/0 0 0 0 0 0 0 0 | 0/0/0 0 0 0 0 0 0 0 |
| p1-progression-ai221 | 1771 | 0/0/0 0 0 2 0 0 0 0 | 0/0/0 0 0 2 0 0 0 0 |
| p1-progression | 2430 | 0/0/0 0 0 5 0 1 0 0 | 0/0/0 0 0 0 0 0 1 0 |
| p1-structures-tower | 960 | 0/0/0 0 0 1 0 2 1 0 | 0/0/0 0 0 0 0 1 2 0 |
| p1-structures-wall | 1200 | 0/0/0 0 0 3 0 0 0 1 | 0/0/0 0 0 0 1 0 0 0 |

## Next action

The coordinator runs `powershell -File unity/QuantumSim/Tools/bootstrap.ps1 -ForceCodegen` from the AI-429 worktree root.
