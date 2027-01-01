# AI-572 · Race table after soldier strengths

**In progress.** Owner Codex. Depends on AI-553 and the approved AI-503 strengths. Base `1f8d208e`. AI-052 measured only Ashford Classic, with 24 matches per cross-race pair, and its CSV had no building breakdown.

The Windows .NET SDK 5.0.401 Release build passed with zero warnings and errors. The lab is running all 25 ordered pairs on Ashford Classic and Pinewatch Vale, with 24 mirrored openings in both seats for each ordered pair. It records outcomes, ticks, completed structures, trained troops and final state hashes. The run also tests a lab-only bot policy that skips the Range when its planned troops use another producer.

The historical rerun uses the rules and maps at `5976b21c`. All 240 historical reruns reproduced the published winner, end tick and first attack tick. The exact openings also completed on the live rules, and Pinewatch Vale is in progress. Both lab builds passed. The counter replay reached tick 200 with fingerprint `30fac81e` and final state hash `1a3084ceaa8e83dd`. The source-text check returned no misses. Roslyn found no duplicate partial runtime signatures across 38 files for editor, Android, iOS and WebGL defines.

**Unity gate.** The coordinator runs the existing Unity 6000.6.5f1 editor fixtures and verifies the approved strengths in play.

**Next action.** After the four live shards and historical rerun finish, run `node unity/Tools/RaceTableLab/analyze.mjs --collect unity/Tools/RaceTableLab/obj unity/Tools/RaceTableLab/results`.
