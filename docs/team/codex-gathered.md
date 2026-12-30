# Codex card gather

## 2026-12-30 · AI-553 · Batch 7 integration in progress

Codex owns AI-553 on `codex/gathered`. All requested parents are integrated through `54c44d52`. Each new merge passed the marker scan, uncalled-fixture check and coordinator Quantum compile with scratch schema fields. Next action is to run the three-mission lab after verifying the campaign handoffs.


**2026-12-30 · Gathered on `codex/gathered`.** Codex owns this gather. The finished queue through AI-545 is integrated. The latest mission-one tip is `7d0c7c93`. Room version is `b7-1`.

| Source, newest gather commit first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-545-mission-two` | `96951ec1` | `d1da7826` |
| `codex/ai-544-gull-narrows` | `a3c978e2` | `9949fc03` |
| `codex/ai-543-hales-delve` | `2180adc4` | `0e265bb5` |
| `c/ai-526-mission-one` update | `7d0c7c93` | `8cfee2d8` |
| `codex/ai-536-review30-fixes` | `79181bea` | `4b7edd0c` |
| `codex/ai-532-reedmarsh` | `7aca1af7` | `6e5996ef` |
| `codex/review-30` (report file only) | `0cb9c566` | `672b72a9` |
| `codex/ai-518-hero-at-sea` | `416e932a` | `9310b209` |
| `codex/ai-142-edge-scroll` | `02efa69c` | `d3b0c789` |
| `codex/ai-529-mission-enemy` | `d2c05db1` | Already in starting base `937a5e00` |

**Conflicts.** AI-518, AI-536 and AI-545 kept both sets of fixture registrations in `Timed(...)` form, including the shared scout timing input. AI-536 also kept the campaign economy guard and applied CSS scaling to the idle-worker button. Both missions are in `FirstMatchMissions.All`. `5af02c1a` documented the fixed prop identifiers for determinism lint.

**Checks.** Windows, .NET SDK 5.0.401. Each merge passed the conflict-marker scan, the uncalled-fixture check (only `VerifyAi095UnknownKindFallback`) and the coordinator Quantum compile project with its output redirected into the worktree. The first compile found stale generated `WKeep` and passed with the AI-526 worktree's schema snapshot. AI-536 onward additionally used a compile-only projection of the QTN `WorldUnit.Seen` field. Ten new meta GUIDs passed length and uniqueness checks. Determinism lint passed on 55 files using a local .NET 5 project. Reedmarsh's route check passed.

**Mission and replay evidence.** The Silent Bell and Eyes in the Reeds each won 12/12 per difficulty with the good scripted player (72/72 total). Mission core, enemy and both mission fixtures passed, including save/resume. All 90 offline replays matched on repeat. Against `7d0c7c93`, 89 summaries matched and `p1-walls-unseen` first differed at tick 1600 in fog after the wall-routing changes. The same 11 archived expectations differed on the base and gathered builds.

**Unity gates pending.** In Unity 6000.6.5f1, regenerate the real Quantum schema, run the full Editor fixture and pin comparison, verify Quantum parity and replay checksums, and run WebGL phone-sized campaign and PvP checks. Human mission pacing is unverified.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.
