# AI-579 | Saves stay small in long matches

**Status** .NET verification passed. Unity gate pending. Owner Codex. Dependency AI-553 is on the 1 January 2027 base `1f8d208e`. Measurement commit `fbdee0a9`, fix commit `931e1505`.

**Cause and fix.** Army rally history kept IDs after casualties and demolition. Producer rallies could survive their building until another rally was set. Active rally lists now keep living IDs, including embarked units. Demolition and combat remove producer rallies, and revision-1 saves drop stale rally entries on load. Combat effect deduplication expires old casts and shots. The optional command recording stops at 16,384 commands and saves the prefix through its last complete tick. Fog and remembered walls are bounded by map cells and seats. Statistics store totals, units hold their current orders, construction queues allow eight sites per worker, and the simulation retires spent missiles, corpses and completed jobs.

**Measured.** Windows, .NET SDK 5.0.401 Release. Run `dotnet run -c Release --project unity/Tools/MissionLab -- --save-growth`. Five writes every 30 simulated seconds and at the final tick, 990 writes per run. Timed the actual native save-store path including backup rotation, with the .NET JSON stand-in for Unity's serializer. Bytes are for one current file. Timings are wall-clock median / p95 / max and varied between runs on the shared machine.

| Scenario | Duration | First / last / peak bytes after fix | Write time after fix (ms) |
| --- | ---: | ---: | ---: |
| Ironbreak Pass skirmish, 240 simulated producer losses | 40:00 | 46,213 / 46,273 / 46,273 | 5.257 / 26.346 / 79.171 |
| Hard c1-05 | 16:36 | 34,703 / 33,839 / 40,336 | 13.696 / 70.026 / 105.266 |
| Hard c1-08 | 12:43 | 43,123 / 50,042 / 56,046 | 17.163 / 78.660 / 105.841 |
| Hard c1-04 | 10:30 | 65,569 / 70,109 / 71,309 | 27.893 / 77.833 / 107.222 |

The same pre-fix skirmish ended at 54,886 bytes with 240 entries in each of the three rally lists. It now ends with all three lists empty. All eight scripted Hard missions won and retained their byte sizes, with an overall peak of 76,060 bytes in c1-03. Every sampled save reloaded with the same state hash. Three archived saves loaded and advanced 3,000 ticks each. A legacy save with stale rally IDs and a truncated replay passed their regression checks.

**Hashes and Unity.** Expected hashes were left intact. All eight campaign final hashes and 108,009 skirmish trace rows matched the base. The synthetic producer-loss skirmish final hash moved from `3b50c165007dd9ee` to `51692558c4bd2b9e` because `MatchHash` includes the producer rallies removed on death. Source fixture literals passed `srcchecks.py`. A Roslyn check found 1,181 unique `FirstMatchRuntime` member signatures. Unity 6000.6.5f1 still needs to verify the Editor fixtures and WebGL PlayerPrefs autosave, reload and combat effects.

**Next action.** The coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` on this branch in Unity 6000.6.5f1.
