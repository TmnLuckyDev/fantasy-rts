# Codex card gather

## 2026-12-31 · AI-553 · Gathered and verified offline

Codex owns the gather in `codex-ai-425`. The coordinator owns Unity acceptance.

| Finished source, newest first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-551-campaign-review` (report only) | `c3074dd0` | `b623eb80` |
| `codex/ai-562-campaign-in-a-row` | `0304fc9b` | `8686bfc7` |
| `codex/ai-563-mission-save-storm` | `358e83db` | `94a67c96` |
| `codex/ai-583-polish-missions-4-6` | `af9cc1f7` | `c1b9485d` |
| `codex/ai-584-polish-missions-7-8` | `49e8f1d3` | `36bdce9c` |

Both base tips were already ancestors, `int/batch7` at `d8a8271f` and `c/ai-526-mission-one` at `7d0c7c93`. Earlier branch and commit inventory is in this report at `e645c386`. AI-552 is outside the finished list.

AI-584 kept shared recovery, the scouted side-gate route, Hall Level 2 reinforcements, and callbacks to earlier choices. AI-583 kept the Mission 05 spare-workers goal index and adopted its arrest scene as the closing beat. Best optional credit and the latest cage choice both persist. AI-563 retained lab observers alongside save/reload hooks. AI-562 kept retry acknowledgement and the saved kit and difficulty together. Defeat resumes until acknowledged. The fixture list uses `Timed(...)`. The registry is Mission01 through Mission08 and the room version is `b7-2`.

Every merge passed the conflict scan, `uncalled.py` with only `VerifyAi095UnknownKindFallback`, Quantum compile using `qc.sh` with worktree-local output/schema, and MissionLab and focused Runtime/Editor compile on Windows .NET SDK 5.0.401 with Unity 6000.6.5f1 references. Determinism lint passed for 62 files. Offline evidence is under `.tmp/gather-round4`.

**MissionLab.** Good scripted players won in all 24 mission/difficulty combinations, 214/222 overall. Hard results were 10/12 in Mission 01, 11/12 in Mission 04, and 7/12 in Mission 06. Mission 06 Hard was 10/12 in the previous gather. Core, recovery, enemy and all eight mission fixtures returned `MISSION_OK`.

**Offline replays and campaign sequence.** All 97 replay pairs matched byte-for-byte, and all 97 matched the previous gather. The same 11 archived expectations differ. A single campaign record per difficulty carried all eight missions through victory, retry, save/reload and progression checks (`MISSION_OK campaign_row=1`). Mission 05 passed three save-storm pairs with 2,475 reloads through victory and closing dialogue.

**Unity handoff.** Regenerate the Quantum schema, run `FirstMatchFixtureVerifier.RunOpeningEconomy`, compare fixture pins, and run parity and replay checksum gates. In portrait WebGL, exercise briefing and PLAY, campaign dialogue and save recovery, retry and star scoring, the crossing and finale, and touch controls and visibility. Run the two-client custom-kit handshake and hero buy-back.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.
