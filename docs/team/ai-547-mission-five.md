# AI-547 — The Empty Camp

**Status.** Codex Coder implemented the data and offline fixture on `codex/ai-547-mission-five` from AI-526 (`7d0c7c93`). Implementation commits `0c8b9f97` and `61312594`. Uses the AI-534 story and AI-522/527/529/537 mission support. `Mission05.cs` registers `c1-05` on Pinewatch Vale. The map and shared unit stats were kept as supplied.

Aldren leads the expedition past two orc outposts. A shrine by the second mine heals nearby allies. The optional sparing goal protects the two named older workers in a side clearing while five other Peons run the AI economy. Completing the Stables brings the Steward's two Knights once. The Great Hall's fall reveals the chest and opens the second objective. Aldren opening it changes the prop state and sends four Human Knights up from the rear toward positions around the chest. The arrest lines precede the scripted win. Losing the starting Town Hall takes priority, and Aldren can be bought back while it stands.

## Measured

Windows, .NET SDK 5.0.401 Release, offline simulation and production save codec with a .NET JSON stand-in. Twelve seeds per row. New reacts about every 3 s and uses no hero skills. Average reacts about every 2 s and uses War Cry and Shoulder Charge. Good reacts about every 1.7 s, uses Banner Plant when available and pulls a wounded Aldren back earlier. The players miss cast opportunities, use imperfect recruitment and keep one army. Time includes the arrest delay. Hero HP is final percent, and losses include recruited combat troops, excluding Aldren and workers. Cells below show medians with ranges.

| Player | Difficulty | Won | Time (s) | Hero HP (%) | Troops lost |
| --- | --- | ---: | ---: | ---: | ---: |
| New | Easy | 12/12 | 155.4 (151.6–167.5) | 100 (45–100) | 6 (4–8) |
| New | Normal | 12/12 | 230.1 (166.4–301.0) | 100 (36–100) | 10 (7–13) |
| New | Hard | 12/12 | 323.3 (241.2–1039.7) | 100 (72–100) | 14 (10–53) |
| Average | Easy | 12/12 | 177.2 (170.6–185.2) | 100 (100–100) | 1 (0–3) |
| Average | Normal | 12/12 | 182.2 (173.1–189.8) | 98 (54–100) | 7 (3–12) |
| Average | Hard | 12/12 | 196.0 (178.4–322.9) | 68.5 (19–100) | 12 (7–20) |
| Good | Easy | 12/12 | 171.7 (166.9–184.0) | 100 (100–100) | 0 (0–2) |
| Good | Normal | 12/12 | 177.5 (173.7–182.3) | 96 (46–100) | 6.5 (3–8) |
| Good | Hard | 12/12 | 203.2 (179.7–280.0) | 87.5 (41–100) | 12.5 (7–20) |

**Evidence.** `MISSION_OK mission05=1 mission_core=1 mission_enemy=1`. The timed fixture checks 120 orders per difficulty for the five goal and gift events, skipped and late optionals, the same-tick hall and chest transition, the four Knights' advance, Town Hall defeat priority, hero buyback and identical hashes after saves before and during the arrest. Passive Normal and Hard runs lost at 985 s and 902 s. Passive Easy was still active at 1,920 s. Local guarded harness and raw measurements are in `.tmp-ai-547` in the named worktree. Run `dotnet run --project .tmp-ai-547/AI547.csproj -c Release -- 12` to repeat the matrix.

**Open.** The 12–14 minute human target and the Unity 6000.6.5f1 Editor/WebGL gates remain unverified. The runtime on this base has dialogue cards and simulation prop state, but no mission chest renderer, evening tint action or paused camera scene. The data format also lacks a condition for an unaffordable hero buyback with every source of recovery gone. The fixture establishes the scripted paths and save parity; it cannot establish that every reachable economic state can resolve.

**Exact next action.** The coordinator runs one first-time Normal playthrough in a phone-sized Unity build and records the elapsed time against 12–14 minutes.
