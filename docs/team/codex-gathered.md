# Codex card gather

## 2026-12-31 · AI-553 · Gathered and verified offline

Codex owns the local `codex/gathered` worktree. The coordinator owns Unity acceptance.

| Source, newest integration first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-582-polish-missions-1-3` | `7c516f22` | `dd62740b` |
| `codex/ai-565-campaign-texts` | `6539c886` | `a202d98e` |
| `codex/ai-560-no-mission-stalls` | `f90622e4` | `84ca6963` |
| `codex/ai-557-campaign-review-fixes` | `d82a6dd7` | `7078d6af` |

AI-557 keeps Mission 05 chest-loss handling and fog refresh after scripted orders. AI-560 folds that chest check into shared recovery and keeps the defeat reason. AI-565 keeps the defeat explanation alongside the revised star feedback and applies the Mission 08 text while keeping the side gate hidden until scouted. AI-582 keeps the shorter Mission 02 closing scene, Tam's clue, and Mission 03 revision 3 with the defensive win setting. Older fixture calls remain in `Timed(...)` form. The registry is Mission01–Mission08 and the room format is `b7-2`.

All four merges passed conflict-marker scans and coordinator `qc.sh` with the worktree-local schema projection. The fixture call scan lists only `VerifyAi095UnknownKindFallback`. Runtime and focused Editor compile passed using Windows .NET SDK 5.0.401 and Unity 6000.6.5f1 references. Determinism lint passed for 62 files. Evidence is under `.tmp/gather-round3`.

**Offline replays.** All 97 OracleRunner pairs matched byte-for-byte, and all 97 matched the prior gather. The same 11 archived expectations differ.

**MissionLab.** Good scripted players won in all 24 mission and difficulty combinations, with 216/222 victories. Missions 01, 05 and 06 each won 10/12 on Hard. All other combinations swept their samples. Mission core, recovery, enemy and all eight mission fixtures returned `MISSION_OK`.

**Unity handoff.** In Unity 6000.6.5f1, regenerate the Quantum schema, run `FirstMatchFixtureVerifier.RunOpeningEconomy`, compare fixture pins, and run parity and replay checksum gates. In portrait WebGL, exercise briefing and PLAY, campaign dialogue and save recovery, star scoring, Mission 05 chest and defeat recovery, Mission 07 crossing, Mission 08 ending, touch controls and visibility. Run the two-client custom-kit handshake and hero buy-back on `b7-2`.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.

## 2026-12-30 · Prior gather

| Source or cards, newest integration first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-556-batch7-review` (report only) | `bfcdd456` | `e62accc5` |
| AI-564, AI-587, AI-558, AI-548, AI-586 | `5416808b`, `fc2accaf`, `5f4b927b`, `8be4e228`, `354e085a` | `1d05bb7b`, `ab94ac5b`, `d5c78ab3`, `3c051b6b`, `cc4b293e` |
| AI-581, AI-540, AI-546, AI-559 | `fb75b88b`, `9973861e`, `d53c0591`, `3a0173c9` | `b4ebab86`, `82ed6a62`, `e238330b`, `0f2f5663` |
| `int/batch7` (includes AI-554, AI-550, AI-549, AI-547) | `d8a8271f` | `227aa399` |
| `c/ai-526-mission-one` | `7d0c7c93` | `8cfee2d8` |
| AI-545, AI-544, AI-543, AI-536, AI-532, AI-529, AI-518, AI-142 | `96951ec1`, `a3c978e2`, `2180adc4`, `79181bea`, `7aca1af7`, `d2c05db1`, `416e932a`, `02efa69c` | Already gathered |
| `codex/review-30` (report only) | `0cb9c566` | `672b72a9` |

Both base tips were already ancestors at the start of the December 31 gather. AI-552 and AI-584 were outside the finished list. The prior lab and replay baseline is recorded at `17384a3f`, with evidence under `.tmp/gather-round2`.
