# AI-555 Remembered walls

**Status.** Implementation and offline verification complete. Unity gates pending. Codex owns this follow-up to review 30, finding 4, after AI-517 and AI-536. Base is local `int/batch7` at `d8a8271f`. Simulation, save and fixture changes are in `d7cd31b5`. The replay and report are in the follow-up commit on `codex/ai-555-remembered-walls`.

**Rule and files.** `FirstMatchWalls.cs`, `WallTerrain.cs` and `FogRules.cs` refresh visible wall cells per seat and feed retained observations into the existing routing views. Hidden demolition leaves the cell closed for soldiers and workers. Offline storage uses sorted cells via `FirstMatchState.cs` and `MatchSaveStore.cs`, with legacy saves seeded from surviving seen walls. `MatchHash.cs` includes live wall `seen` bits and remembered cells. Quantum keeps the same observations in the frame via `World.qtn`. Offline refresh walks the remembered set. Quantum updates memory by fog word and reads it while building each cached seat view.

**Evidence.** Windows, .NET SDK 5.0.401. The registered `Timed(VerifyRememberedWalls, autoKeys)` fixture in `FirstMatchFixtureVerifier` passed as `remembered_walls=1` in the .NET harness with a JSON substitute. It covers both seats, worker and soldier routes, legacy saves, persisted memory and hash sensitivity. Determinism lint passed for 60 files. `qc.sh codex-ai-428` compiled with zero errors using a temporary compile-only projection for `WRememberedWalls` and the base worktree's missing `Seen` and `WKeep` fields.

**Offline replays.** All 96 existing gameplay summaries matched at every recorded checkpoint. All 92 wall-free recordings also kept their hashes. Three existing recordings gained wall-knowledge hashes at first sight: `p1-structures-wall` at tick 2, `p1-build-first-land` at 685 and `p1-walls-unseen` at 1585. The new `p1-walls-remembered-after-demolition.replay` accepted all 13 commands. At tick 2801 the old view had already opened (23,12) under fog. The patched view kept it closed at 2980 and opened it by 3000, when the cell was visible again.

**Pending.** Real Unity serialization, `RunOpeningEconomy` and its AI217 pins, Quantum WorldParity, rollback/rejoin and native frame checksum pins. The coordinator must regenerate Quantum code. The schema adds serialized frame words, so native checksum pins need checking even for wall-free matches.

**Next action.** Regenerate Quantum code from `World.qtn` in Unity 6000.6.5f1 in this worktree.
