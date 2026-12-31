# AI-566 — What a mission costs per tick

**Owner** Codex · **Status** .NET verified, Unity gate pending · **Input** `5417af39` (includes `int/batch7`) · **Implementation** `d0082ce0`

Triggers repeatedly searched actor lists and allocated delegates for guard orders and exclusions. Hero recovery could scan the entire map for finite resources. The simulation also allocated actor snapshots, and combat approaches built a distance field for each candidate destination.

Mission trigger checks now use a reused actor index refreshed once after production and updated as scripted actors spawn. Recovery starts from map tile counts and subtracts recorded extraction. Shared ticks reuse actor, missile and route buffers. Combat approaches share distance fields, and fog reveal fills precomputed sight rows.

Release .NET 5.0.10 on Windows 10 x64, tiered compilation disabled. MissionLab `--tick-cost` steps each Normal opening without player input. Each of three paired runs warms for 1,000 ticks, then measures wall time and current-thread managed allocations for ticks 1001–2000. Each column gives the middle of the three per-run medians and the middle of the three per-run worst ticks. Normal matches compare with `83a220c5`. Missions compare with `5417af39` because `83a220c5` predates the campaign.

| Scenario | Before µs median / worst | After µs median / worst | Before B median / worst | After B median / worst |
|---|---:|---:|---:|---:|
| First Land | 13.10 / 54.4 | 12.40 / 47.9 | 912 / 1,712 | 0 / 160 |
| Ashford | 22.00 / 5,642.0 | 20.60 / 4,333.7 | 1,224 / 49,616 | 0 / 33,472 |
| C1-01 | 78.95 / 316.2 | 60.30 / 161.7 | 4,408 / 4,408 | 0 / 0 |
| C1-02 | 53.20 / 145.8 | 50.30 / 166.2 | 3,256 / 3,480 | 0 / 64 |
| C1-03 | 146.85 / 558.1 | 132.80 / 727.2 | 8,760 / 8,816 | 0 / 0 |
| C1-04 | 36.35 / 27,928.8 | 34.40 / 9,652.0 | 1,464 / 3,697,664 | 0 / 924,016 |
| C1-05 | 115.00 / 1,071.7 | 117.85 / 939.4 | 5,504 / 59,768 | 0 / 33,736 |
| C1-06 | 48.10 / 173.3 | 45.60 / 126.9 | 3,128 / 3,152 | 0 / 0 |
| C1-07 | 63.70 / 167.2 | 62.10 / 307.8 | 2,680 / 2,928 | 0 / 64 |
| C1-08 | 75.90 / 1,015.8 | 77.70 / 786.9 | 3,304 / 72,072 | 0 / 43,640 |

C1-04 still grows route caches at tick 1576, with its slowest tick at 1560 in all three final runs. Slower isolated maxima for C1-02, C1-03 and C1-07 occurred on different ticks across runs. The 108,009 skirmish trace rows matched both comparison revisions byte for byte. All eight 1,000-tick mission trace digests matched the incoming branch. No expected hash constants changed. The campaign fixtures returned all 11 `MISSION_OK` checks (214/222 seeded wins). A .NET Standard 2.1 Simulation build and 120 finite-stock comparisons against the full-map calculation passed.

**Unity gate** Unity 6000.6.5f1 still owes `FirstMatchFixtureVerifier.RunOpeningEconomy` and an Android development-player Profiler capture around C1-04 ticks 1560–1576 for simulation time, managed allocations and the resulting frame spike.

**Next action** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-566-mission-tick-cost` with Android selected.
