# AI-546 The Long Night

Simulation and fixture complete on `codex/ai-546-mission-four` at `61cd77aa`. Owner Codex. Based on AI-526 (`7d0c7c93`), using the approved AI-534 story and the AI-522/527/529 mission APIs. `Mission04.cs` registers `c1-04` on Twinmere Basin. The Town Hall stands at the middle crossing. Seven waves alternate between the south bank and east bridge, with 5/7/8 raiders per wave. Hard splits waves 4-7 across both banks and brings a Siege Engine at dawn. The 3:00 sortie earns 200 stone. The hold locks in at 10:00 and the result follows the closing dialogue at 10:30.

## Measured balance

Windows, .NET SDK 5.0.401 Release, 8 command-timing seeds per row. New reacts every 5-10 seconds and uses basic recruitment. Average checks more often, tries the wagon and repairs. Good adds a tower, uses Brace, pulls back a hurt Aldren and tries to intercept the siege crew. Time is simulation time to outcome. Health and losses are means across all runs. The low is the lowest hero HP reached during a run. Falling counts as 0%. Unit losses include workers and reinforcements.

| Player | Difficulty | Won | Time | Aldren end / low | Fallen at end | Units / structures lost |
|---|---|---:|---|---:|---:|---:|
| New | Easy | 8/8 | 10:30 | 100% / 75% | 0/8 | 14.4 / 0.0 |
| New | Normal | 8/8 | 10:30 | 63% / 25% | 3/8 | 16.9 / 0.5 |
| New | Hard | 3/8 | 9:18-10:30 | 0% / 0% | 8/8 | 19.5 / 1.8 |
| Average | Easy | 8/8 | 10:30 | 100% / 79% | 0/8 | 11.8 / 0.0 |
| Average | Normal | 8/8 | 10:30 | 100% / 45% | 0/8 | 15.6 / 0.1 |
| Average | Hard | 2/8 | 9:20-10:30 | 13% / 1% | 7/8 | 19.0 / 1.2 |
| Good | Easy | 8/8 | 10:30 | 100% / 89% | 0/8 | 9.6 / 0.0 |
| Good | Normal | 8/8 | 10:30 | 100% / 63% | 0/8 | 16.6 / 0.0 |
| Good | Hard | 8/8 | 10:30 | 75% / 24% | 2/8 | 19.2 / 0.1 |

`MISSION_OK mission_04=1` from the production simulation and save codec with the MissionLab JSON shim. The timed fixture checks deployments on all tiers, arrival and kill orders at the wagon, the hold boundary, hero buy-back, passive defeat and matching end hashes after a Hard save at 5:50. The player driver lives in the fixture. The console entry point and raw rows are in this worktree's `.tmp/ai546-lab`.

Dawn uses a dialogue beat and the wagon uses a chest marker in the data. Terrain tint, cart rendering and the Whetstone need presentation or campaign support. The roughly 11-minute human target, HUD readability and Unity serialization are pending Unity 6000.6.5f1 Editor verification. No player build was run.

**Next action.** Coordinator runs `VerifyMission04` on the integrated branch in Unity 6000.6.5f1 and records `mission_04=1`.
