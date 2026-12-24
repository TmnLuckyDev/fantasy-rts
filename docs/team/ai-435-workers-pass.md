# AI-435 Workers pass through friendly buildings

**Status** Implemented and verified in the Windows .NET harness. Owner Codex Coder. Base AI-425 at `178cee9a`. Implementation and fixture at `e107a57f`.

## Rules

- The five worker kinds use their seat's land view. Friendly structures, including Hall cells, walls and foundations, stay open for transit. Enemy structure cells and the existing terrain barriers stay closed. Other land roles share a view with every structure cell closed. Ships still use water routing.
- Buildings remain unavailable as move destinations, work stands, idle spread cells and spawn cells. Moving to a footprint selects an available reachable cell. A worker with no onward step inside a friendly footprint walks toward the nearest exit using its normal stride. Placing a foundation on a friendly worker triggers the same rule and the builder works from outside. Leaving a footprint preserves the current order and creates no Gather order.
- Combat uses the worker's actual cell and entity ID. Existing fog and detection control target selection. Melee and ranged attacks use their usual reach and damage, including missiles already in flight. Approaching attackers select a free reachable cell within reach. The footprint grants no immunity.
- The oracle caches exact structure layouts and reuses the hop fields and route steps for each view. Quantum uses the same blocker selection and shares hop fields by goal, travel class and blocker hash. The simulations keep integer movement and add no save or frame field.

## .NET evidence

- Windows PowerShell, .NET SDK 5.0.401, Release. Both harness builds and OracleRunner built with zero warnings and errors. C# syntax checked across 14 changed source files. The focused fixture emitted `workers_pass=1`. Its call is before the trailing comment on the `autoKeys` line.
- The fixture uses all five worker kinds on both mirrored seats, a closed ring of farms, walls and foundations, and the same enclosure for a soldier and an enemy worker. It covers ten-worker group orders, free arrivals, a foundation placed on two workers, melee damage to a worker under that foundation, builder and idle egress, and a save taken during transit. Resumed and uninterrupted hashes match.
- A separate JSON save written by the AI-425 build at tick 53 loaded in AI-435 and delivered cargo under its existing Gather order. Independent reloads matched through tick 273. The .NET fixture exercises JSON with the harness serializer. Unity's own serialization is part of the editor gate.
- First Land stress case with 60 ordered workers, 40 constructed farms and walls plus the two starting Halls. Alternating moves every 120 ticks, outside the timed interval. Five 2,400-tick runs per build after warmup. Median was **73.88 µs/tick before** and **71.58 µs/tick after**. Measured ranges were 70.30–123.93 and 67.54–77.96 µs/tick. This measures the .NET oracle on this host.
- `REPLAY_KINDS_OK checked=69` and `git diff --check` passed. Harness sources, timing logs and fresh summaries are in `.tmp/ai435` in this worktree.

## Gather deliveries

One explicitly ordered Human worker per seat and resource, mirrored one cell inward from each Hall, standard deposits and no additional buildings. Each cell below shows ticks to the first, third and tenth **delivered** load. The AI-425 and AI-435 readings were identical on both seats, so each delta is **0 / 0 / 0**.

| Map | Gold | Wood | Stone |
| --- | --- | --- | --- |
| First Land | 136 / 392 / 1288 | 148 / 428 / 1408 | 191 / 563 / 1865 |
| Ashford Original | 173 / 481 / 1559 | 131 / 355 / 1139 | 172 / 500 / 1648 |
| Ashford Expanded | 173 / 481 / 1559 | 131 / 355 / 1139 | 172 / 500 / 1648 |
| Pinewatch Vale | 141 / 397 / 1293 | 128 / 364 / 1190 | 177 / 505 / 1653 |
| Ironbreak Pass | 141 / 397 / 1293 | 128 / 364 / 1190 | 177 / 505 / 1653 |
| Twinmere Basin | 141 / 397 / 1293 | 128 / 364 / 1190 | 177 / 505 / 1653 |

## Pins, parity and goldens

- Against the AI-425 oracle summaries, first changed checkpoints were tick 100 in `ai-221` and `ai-222`, tick 310 in `p1-combat-ashford`, tick 850 in `p1-combat-first-land`, and ticks 10, 1350 and 1420 in the First Land, Ashford and Pinewatch movement scripts respectively. The outcome scripts still end in Draw at 195 and Victory at 243. AI-425's Victory was at 242.
- The three economy summaries match the checked-in snapshots. Combat Pinewatch matches the AI-425 oracle result and still carries the outstanding AI-425 refresh against the checked-in snapshot. Refresh the changed expected summaries after zero-tolerance Oracle and Quantum parity.
- Check `workers_pass=1`, `wall_routes_around=1` and the placement ghost assertion in `RunOpeningEconomy`. The latter two now exercise worker-only crossing or worker-only placement. Review route-sensitive combat, group passage, computer raid and state-hash pins against the AI-425 baseline.
- Check all six Skirmish goldens. Expect differences in the three movement goldens and the Ashford and First Land combat goldens. Combat Pinewatch may already need the AI-425 refresh. Confirm structure and outcome replays at zero tolerance, including when a wall disappears and navigation refreshes.
- Unity editor fixture, Quantum compilation and runtime parity, and Skirmish goldens are coordinator gates. Project editor version is Unity 6000.6.5f1. No Unity target was built in this worktree.

**Next action** The coordinator runs `powershell -File unity/QuantumSim/Tools/world-parity.ps1` on the integrated branch with Unity 6000.6.5f1.
