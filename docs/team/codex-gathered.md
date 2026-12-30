# Codex card gather

## 2026-12-30 · AI-553 · Gathered and verified offline

Owner is Codex. The branch is `codex/gathered` in `.tmp/codex-ai-425`. The coordinator owns Unity acceptance.

| Source, newest integration first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-556-batch7-review` (report only) | `bfcdd456` | `e62accc5` |
| `codex/ai-564-missions-one-to-three-pace` | `5416808b` | `1d05bb7b` |
| `codex/ai-587-standard-skills-choosable` | `fc2accaf` | `ab94ac5b` |
| `codex/ai-558-mission-seven-ships` | `5f4b927b` | `d5c78ab3` |
| `codex/ai-548-mission-six` | `8be4e228` | `3c051b6b` |
| `codex/ai-586-hero-buy-back` | `354e085a` | `cc4b293e` |
| `codex/ai-581-scenery-all-missions` | `fb75b88b` | `b4ebab86` |
| `codex/ai-540-time-of-day` | `9973861e` | `82ed6a62` |
| `codex/ai-546-mission-four` | `d53c0591` | `e238330b` |
| `codex/ai-559-mission-eight-ending` | `3a0173c9` | `0f2f5663` |
| `int/batch7` | `d8a8271f` | `227aa399` |
| AI-554, AI-550, AI-549, AI-547 | `59efaf00`, `cfccd776`, `3df1c3a6`, `2553aa40` | Included by `int/batch7` |
| `c/ai-526-mission-one` | `7d0c7c93` | `8cfee2d8` |
| AI-545, AI-544, AI-543, AI-536, AI-532, AI-529, AI-518, AI-142 | `96951ec1`, `a3c978e2`, `2180adc4`, `79181bea`, `7aca1af7`, `d2c05db1`, `416e932a`, `02efa69c` | Already gathered |
| `codex/review-30` (report only) | `0cb9c566` | `672b72a9` |

Both base tips were already in the branch. All five new merges were clean. The previous AI-546 conflict kept both sides' fixture calls in `Timed(...)` form and placed Mission04 after Mission03. The registry now runs from Mission01 through Mission08. The room version is `b7-2`. AI-552 is outside the finished list.

All five merges passed the conflict marker and fixture call scans. The only uncalled fixture was `VerifyAi095UnknownKindFallback`. Coordinator `qc.sh` compiled with worktree-local output and the existing compile-only Quantum schema projection. Both new metadata GUIDs are unique and 32 hexadecimal characters long. Determinism lint passed for 62 files after `9c43b777` documented the private, initialization-only skill approval set.

**MissionLab.** Good scripted players won 218 of 222 runs across all eight missions and all three difficulties. Missions 05 and 06 each won 10/12 on Hard. Every other mission and difficulty swept its runs. Mission core, enemy and all eight mission fixtures returned `MISSION_OK`, including save and resume checks through the JSON stand-in.

**Offline replays.** All 97 OracleRunner pairs matched byte-for-byte, including the new buy-back replay. Three existing summaries changed in the hero and match hashes: `p1-kit-standard-orc-first` and both `p1-rank2-warchief-captain` variants. AI-586 adds the fallen-hero state to those hashes. The 11 archived mismatches also existed in the prior gather. Evidence is under `.tmp/gather-round2`.

**Test environment and Unity handoff.** Windows .NET SDK 5.0.401 compiled the runtime and focused Editor fixtures in separate assemblies using Unity 6000.6.5f1 references and shared fixture stand-ins. In Unity, regenerate the Quantum schema, run `FirstMatchFixtureVerifier.RunOpeningEconomy`, compare pins, and run parity and replay checksum gates. For portrait WebGL, play through the briefing and PLAY, check the eight missions' pacing, touch and persistence, inspect lighting and fog-gated scenery, and exercise the Mission 07 crossing, Mission 08 ending, hero buy-back, and two-client PvP with custom kits on `b7-2`. AI-556 flags Mission 05's chest/Hall progression and campaign save recovery for reproduction.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.
