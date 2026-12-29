# AI-492 · Rules cost

**Dotnet verified.** Codex · baseline `bcffc05c` (`int/heroes2`), rules change `976c8aa7`. At 60v60, p95 fell by 44%, 30% and 22% on Classic, Expanded and Ironbreak respectively. Allocation fell by 34%, 24% and 17%. Baseline probes identified pathfinding and target selection as the largest fight costs. The change removes repeated target and route queries, avoids lookup allocations, and evicts one old terrain distance field when the 256-entry cache fills.

**Before → after.** The split is mean µs/tick for path/sight/targets/computer/in-step commands/external commands, measured at exclusive probes in separate passes. External commands sit outside Step. Worst ticks include scheduling and GC. Use the Ironbreak 60v60 split to identify hotspots only. The table uses the first focused pair, whose instrumented mean was 5.50 → 5.88 ms. Reversing the run order gave 2.70 → 7.66 ms. The plain pair measured 0.87 → 0.69 ms.

| Map and phase | Ticks | Mean µs | p95 µs | Worst µs | B/tick | Split µs/tick |
|---|---:|---:|---:|---:|---:|---|
| Ashford Classic early | 16000 | 73.7 → 63.3 | 161.4 → 161.0 | 21883.6 → 7283.8 | 4240.5 → 3576.1 | 12.46/10.12/35.28/1.72/0.00/0.16 → 12.11/11.19/24.15/1.73/0.00/0.16 |
| Ashford Classic middle | 14614 | 118.3 → 103.1 | 370.3 → 315.9 | 32149.6 → 31050.4 | 5850.6 → 4924.0 | 33.32/16.58/51.13/2.81/0.00/0.50 → 31.96/17.96/36.76/2.76/0.00/0.50 |
| Ashford Classic late | 5328 | 172.3 → 144.1 | 575.6 → 490.7 | 9342.8 → 8713.1 | 5319.2 → 4314.4 | 21.02/15.21/99.59/3.17/0.00/0.47 → 21.12/17.06/65.46/3.22/0.00/0.50 |
| Ashford Classic 60v60 | 1600 | 896.0 → 576.7 | 2499.8 → 1395.2 | 19754.9 → 6252.0 | 23788.5 → 15810.6 | 348.71/79.40/430.72/0.00/0.00/0.12 → 254.66/64.90/259.21/0.00/0.00/0.15 |
| Ashford Expanded early | 16000 | 99.2 → 92.7 | 403.4 → 400.0 | 19430.9 → 23277.7 | 8715.5 → 8028.3 | 29.22/26.14/31.61/3.42/0.00/0.27 → 29.47/28.79/20.59/3.23/0.00/0.24 |
| Ashford Expanded middle | 20983 | 304.1 → 281.5 | 1216.3 → 1155.7 | 31720.6 → 34240.5 | 12982.9 → 11958.7 | 177.58/44.79/56.80/7.46/0.01/0.49 → 192.01/50.31/42.17/8.11/0.01/0.53 |
| Ashford Expanded late | 13032 | 416.5 → 365.1 | 1379.1 → 1269.4 | 40274.1 → 37141.0 | 17624.2 → 15060.2 | 192.90/67.46/130.23/8.54/0.02/0.46 → 182.93/72.12/89.40/8.19/0.01/0.49 |
| Ashford Expanded 60v60 | 1600 | 1226.8 → 885.4 | 3539.6 → 2495.4 | 52645.6 → 26362.8 | 60389.5 → 45694.3 | 678.97/91.50/407.33/0.00/0.00/0.13 → 560.42/89.83/252.12/0.00/0.00/0.18 |
| Ironbreak Pass early | 16000 | 81.9 → 68.5 | 280.6 → 266.4 | 19257.1 → 18746.3 | 7124.2 → 6445.3 | 16.37/18.00/29.31/2.16/0.00/0.19 → 20.82/28.74/25.60/3.55/0.00/0.23 |
| Ironbreak Pass middle | 21000 | 200.3 → 168.1 | 788.3 → 639.4 | 28764.1 → 21213.3 | 11220.5 → 10107.9 | 71.71/33.67/65.51/5.03/0.00/0.65 → 116.61/51.22/64.31/7.51/0.01/0.72 |
| Ironbreak Pass late | 9489 | 270.1 → 202.1 | 1053.3 → 721.9 | 22641.8 → 16521.7 | 10322.0 → 8699.1 | 40.77/34.69/132.48/5.15/0.01/0.10 → 47.42/46.63/116.69/7.46/0.01/0.15 |
| Ironbreak Pass 60v60 | 1600 | 865.5 → 690.0 | 2951.4 → 2301.8 | 8865.3 → 4365.6 | 16272.7 → 13583.8 | 698.35/611.07/3954.38/0.00/0.00/0.20 → 991.78/709.84/3888.06/0.00/0.00/0.77 |

**Evidence.** All four full traces agree byte for byte at 3,950 100-tick MatchHash checkpoints and 72 end records. The focused run matches the Ironbreak staged subset. Of 60 scripted matches, 45 reached an outcome and 15 reached the 10,000-tick cap. The 12 staged fights start with 60 melee/ranged troops per side and sample 400 ticks. Regular windows are [200, 1,000), [3,000, 4,200) and [7,200, 8,400). The rule change leaves saved fields and tick phase order intact.

**Reproduce.** Windows x64, .NET 5.0.10, Release, one simulation thread pinned to one logical CPU. Set `DOTNET_TieredCompilation=0` and `DOTNET_PROCESSOR_COUNT=1`. Run `node unity/Tools/RulesCost/prepare.mjs --revision=bcffc05c` for the baseline, or omit the revision for the candidate. Run `dotnet build unity/Tools/RulesCost -c Release -m:1` and `dotnet unity/Tools/RulesCost/bin/Release/net5.0/RulesCost.dll <trace>`. For the split, add `profile` to the prepare and DLL commands. For the focused run, add `fight-only ironbreak-pass` at DLL launch.

**Quantum.** Separate implementations cover pathfinding (WorldNav, SkirmishNav, Nav/Core), sight (FogRules, FogExplore), targets (CombatRules, CombatTargets, CombatGrid) and commands (CommandSystem, WorldMove). PvP has no computer seat. The dotnet OracleRunner links the offline rules as its reference. The optimized code is outside the Quantum runtime.

**Drawing.** AI-469 measured 3.84–4.03 ms of CPU presentation time per frame in a separate 100-unit desktop Unity fixture. A matched phone capture is needed to compare rules with drawing. [AI-469 measurements](ai-469-big-fights.md)

**Next action.** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on this branch. Unity build and save/load checks, phone timing and the comparison with drawing are pending.
