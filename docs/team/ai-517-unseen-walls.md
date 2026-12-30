# AI-517 · Unseen enemy buildings and walls no longer bend a player's path

**Rule.** A fogged seat plans around its own structures and the enemy structures it has had in sight. An unseen one still blocks the step into it. When it comes into view the next step is planned with it, and it stays known while it stands. The computer seat is not fogged and knows every structure, as before. Both simulations.

**How.** Paths come from per-match structure views (`FirstMatchWalls.View`, `WorldSim.StructureTerrain`), cached per cell layout, with distance fields cached per view (AI-492). The other walkers of a fogged team get their own view only while some enemy structure is unknown to it; otherwise they share the all-structure view as before. Memory is one bit mask per structure (`MatchUnit.seen`, `WorldUnit.Seen`), set after each fog recompute. Old saves load with 0 and learn again from what is in sight.

**Cost (dotnet, RulesCost 60v60 staged fights, 13 alternating runs, no walls, enemy hall unseen).**

| Map | Median mean µs/tick | Median p95 µs | B/tick |
|---|---|---|---|
| Ashford Classic | 902 → 908 (+0.7%) | 2237 → 2380 | 15851 → 18052 (+14%) |
| Ashford Expanded | 1100 → 1141 (+3.8%) | 3309 → 3431 | 45731 → 54603 (+19%) |
| Ironbreak Pass | 971 → 1002 (+3.2%) | 3272 → 3456 | 13625 → 15738 (+16%) |

Single runs vary by about 30% on this machine, so the time figures are rough. Fight traces are byte-equal before and after. `RulesCost.csproj` does not build as committed (it lacks `SoldierCounters.cs`); it was built from a scratch copy.

**Difficulty (guardlab, 25 matches, before → after).** Normal and Hard: every match identical. Easy: the same number of wins in both Easy rows. End ticks of Easy average move by at most 40; in Easy late attack the one win in five that changes place moves from the second start offset to the first. The computer did not change; the scripted player is a fogged seat and no longer knows computer buildings it has not seen.

**Checks.** `VerifyUnseenWalls` (key `unseen_walls=1`) passes on the new rules and fails on the old ones (dotnet harness, tick 9). World parity script `p1-walls-unseen` (`gen-p1-walls.mjs`): the old and new offline rules differ from tick 1600. Unity: `ONE_TEST_OK unseen_walls=1` (quick.sh) and `WORLD_PARITY_OK scripts=87 areas=match,units,bank,buildings,stats`. The full fixture was not run.

**Generated code.** `World.qtn` has a new field, so other worktrees need new Quantum generated files after the merge. Unity regenerated them in `.tmp/ai-400d/unity/Assets/QuantumUser/Simulation/Generated`.

**Expected pins.** Easy scripted-match lines, any line that prints a save size (each unit now has `seen`), and fixtures where a player unit routes past an enemy structure it has not seen. `unseen_walls=1` is new in the marker.

**Weak.**
- A structure destroyed out of sight stops blocking routes at once, so a path can reveal the gap. Keeping ghosts would need remembered cells and could block a route with nothing drawn there.
- `seen` is not part of `MatchHash`; a difference would show in positions. The Quantum frame checksum includes it.
- Group slots and spawn spread still judge by what is in sight now, as before.
- No phone timing, and no timing of a fight among many unseen walls.

**Next action.** Merge, refresh the generated files, and run the full fixture on the merged tree.
