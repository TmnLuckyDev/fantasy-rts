# Codex card gather

## 2026-12-30 · AI-553 · Offline verification in progress

Owner is Codex. Branch is `codex/gathered` in `.tmp/codex-ai-425`. The coordinator owns the Unity gates.

| Source, newest merge first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-540-time-of-day` | `9973861e` | `82ed6a62` |
| `codex/ai-546-mission-four` | `d53c0591` | `e238330b` |
| `codex/ai-559-mission-eight-ending` | `3a0173c9` | `0f2f5663` |
| `int/batch7` | `d8a8271f` | `227aa399` |
| AI-554, AI-550, AI-549, AI-547 | `59efaf00`, `cfccd776`, `3df1c3a6`, `2553aa40` | Included by `int/batch7` |
| `c/ai-526-mission-one` | `7d0c7c93` | `8cfee2d8` |
| AI-545, AI-544, AI-543, AI-536, AI-532, AI-529, AI-518, AI-142 | `96951ec1`, `a3c978e2`, `2180adc4`, `79181bea`, `7aca1af7`, `d2c05db1`, `416e932a`, `02efa69c` | Already gathered |
| `codex/review-30` report only | `0cb9c566` | `672b72a9` |

AI-546 conflicted in the mission registry and fixture list. Mission04 now follows Mission03, and the fixture keeps every registration from both sides in shared `Timed(...)` form. The other merges were clean. The registry has Missions 01–05, 07 and 08 in order. The finished queue had no Mission 06 branch. AI-552 was outside the finished list.

The conflict marker scan and fixture call scan passed after each merge. The only uncalled fixture was `VerifyAi095UnknownKindFallback`. Coordinator `qc.sh` used worktree-local output and the existing compile-only Quantum schema projection. The runtime compiled against Unity 6000.6.5f1 references on Windows with .NET 5.0.401. Determinism lint passed for 61 files.

The coordinator still owns real Quantum schema generation, Editor fixtures and pins, Quantum parity and checksums, and portrait WebGL and two-client PvP checks.

**Exact next action.** Finish the ordered campaign MissionLab run and record each difficulty result.
