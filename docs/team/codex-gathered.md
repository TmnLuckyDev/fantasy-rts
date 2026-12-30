# Codex card gather

## 2026-12-30 Ã‚Â· AI-553 Ã‚Â· Gathered and verified offline

Owner is Codex. Branch is `codex/gathered` in `.tmp/codex-ai-425`. The coordinator owns the Unity gates.

| Source, newest merge first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-581-scenery-all-missions` | `fb75b88b` | `b4ebab86` |
| `codex/ai-540-time-of-day` | `9973861e` | `82ed6a62` |
| `codex/ai-546-mission-four` | `d53c0591` | `e238330b` |
| `codex/ai-559-mission-eight-ending` | `3a0173c9` | `0f2f5663` |
| `int/batch7` | `d8a8271f` | `227aa399` |
| AI-554, AI-550, AI-549, AI-547 | `59efaf00`, `cfccd776`, `3df1c3a6`, `2553aa40` | Included by `int/batch7` |
| `c/ai-526-mission-one` | `7d0c7c93` | `8cfee2d8` |
| AI-545, AI-544, AI-543, AI-536, AI-532, AI-529, AI-518, AI-142 | `96951ec1`, `a3c978e2`, `2180adc4`, `79181bea`, `7aca1af7`, `d2c05db1`, `416e932a`, `02efa69c` | Already gathered |
| `codex/review-30` report only | `0cb9c566` | `672b72a9` |

AI-546 conflicted in the mission registry and fixture list. Mission04 now follows Mission03, and the fixture keeps every registration from both sides in shared `Timed(...)` form. The other merges were clean. The registry has Missions 01Ã¢â‚¬â€œ05, 07 and 08 in order. The finished queue had no Mission 06 branch. AI-552 was outside the finished list.

The conflict marker scan and fixture call scan passed after each merge. The only uncalled fixture was `VerifyAi095UnknownKindFallback`. Coordinator `qc.sh` used worktree-local output and the existing compile-only Quantum schema projection. The runtime and focused Editor fixtures compiled separately against Unity 6000.6.5f1 references on Windows with .NET 5.0.401. The Editor compile used stand-ins for shared helpers. Determinism lint passed for 61 files. Eight new metadata GUIDs passed length and uniqueness checks.

**MissionLab and replays.** Good scripted players won 184 of 186 runs, with wins on every mission and difficulty. Missions 01?04 swept 12/12 per difficulty. Mission 05 went 12/12, 12/12 and 10/12. Missions 07 and 08 each won 1/1 per difficulty. The core, enemy and all seven mission fixtures returned `MISSION_OK`, including save and resume checks. All 96 offline replay pairs matched byte-for-byte and matched the previous gather. The 11 archived expectations still differ as on the previous gather.

**Coordinator Unity gates.** Regenerate the Quantum schema, run `FirstMatchFixtureVerifier.RunOpeningEconomy`, compare pins and run Quantum parity and replay checksums. In portrait WebGL, check the briefing, PLAY position, lighting, fog-gated scenery, Mission 8 bell and closing reload, human pacing and two-client PvP.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.
