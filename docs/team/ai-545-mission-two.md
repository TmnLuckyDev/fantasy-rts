# AI-545 · Eyes in the Reeds

**Implemented. Human pacing gate open.** Owner Codex Coder. Branch `codex/ai-545-mission-two` from AI-526 (`937a5e00`), with Reedmarsh AI-532 merged at `599efcaa`. Uses the approved AI-534 story and the AI-522/527/529 mission rules.

`Mission02.cs` defines `c1-02` for `c1-reedmarsh` and is registered in `FirstMatchMissions.All`. Nera starts at level 1, capped at 2, with Pinning Shot and Spotter’s Flare available. Clearing the three camps in any order wins. The back route, watch stone and fisher are optional. Nera falling ends the mission even on the last camp clear. The closing talk precedes the result, with a shorter version if Hob fell. Hob's ambush line plays after the first ambusher falls. The party starts with four Archers on every difficulty and Easy gives allies 30% more health. The placement format has a minimum difficulty and cannot express the brief’s fifth Archer on Easy alone.

## Scripted results

Windows, .NET SDK 5.0.401, Release, offline mission simulation and save codec through MissionLab’s .NET JSON stand-in. Twelve seeds per row. The new player uses no abilities and reacts every 3–4 seconds. Average uses Arrow Storm and reacts every 2–3 seconds. Good also uses Pinning Shot and reacts every 1–2 seconds. Both ability users sometimes miss a cast opportunity. Time is simulation time through the outcome, excluding paused dialogue and human planning. Hero health is final. Losses count seven starting companions and exclude Nera and recruited Oll. Values are median (range), including defeats.

| Player | Difficulty | Won | Time (s) | Hero HP (%) | Losses |
| --- | --- | ---: | ---: | ---: | ---: |
| New | Easy | 12/12 | 79.5 (71.9–90.2) | 100 (100–100) | 1 (1–2) |
| New | Normal | 12/12 | 91.3 (80.7–97.7) | 94.5 (54–100) | 5 (4–7) |
| New | Hard | 6/12 | 100.7 (87.6–110.2) | 0.5 (0–79) | 7 (6–7) |
| Average | Easy | 12/12 | 72.0 (64.0–77.7) | 100 (100–100) | 1 (1–2) |
| Average | Normal | 12/12 | 78.7 (70.6–86.8) | 98.5 (42–100) | 4 (2–6) |
| Average | Hard | 11/12 | 83.5 (77.4–97.3) | 60 (0–96) | 7 (5–7) |
| Good | Easy | 12/12 | 65.0 (60.7–69.2) | 100 (95–100) | 1 (1–2) |
| Good | Normal | 12/12 | 74.5 (69.8–80.5) | 100 (26–100) | 4 (3–7) |
| Good | Hard | 12/12 | 83.0 (76.0–89.7) | 76 (62–89) | 6 (4–7) |

All 108 runs reached an outcome. Easy was forgiving. Normal cost the average player a median of four companions. Hard cost the good player six and defeated six new-player runs. The 5–7 minute human target remains open. Even the longest scripted run took under two minutes of simulation.

**Verification.** `MISSION_OK mission02=1 mission_core=1 mission_enemy=1` and `REEDMARSH_OK`. The new timed verifier covers six camp orders on all three difficulties, detours and skips, Scout movement on the back path, hero loss on the last camp clear, and equal hashes through mid-run saves and at the end. The measurement harness called `PlayMission02` for each difficulty, player index 0–2 and seed 1–12. Unity 6000.6.5f1 Editor serialization, the WebGL build and human play were unverified.

**Exact next action.** Time a first-time Normal playthrough from the opening scene to the result on a phone-sized WebGL build and record it against the 5–7 minute target.
