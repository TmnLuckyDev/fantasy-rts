# AI-505 Faster fixture checks

**Status** Implementation and .NET verification complete. Coder-owned on `codex/ai-505-faster-tests`, based on local `int/batch4` at `53ad4210`. Timing and optimization commits are `1b972e1c` and `68e82334`. The coordinator owns the Unity acceptance run.

| Method | Before | After | Why coverage is equivalent |
| --- | --- | --- | --- |
| `VerifyComputerTuning` and `VerifyComputerEscalation` | Tuning 13.41 s, escalation 14.56 s. Three separate natural-scout simulations consumed 13,822 ticks. | Tuning 4.78 s, escalation 21.97 s. Existing current-plan escalation matches supply the first scout tick through tick 9,600. Standalone tuning still runs its scout cases. | The opening, difficulty, Hall healing, and raider removal are identical. Each scout bound and every escalation observation still runs. |
| `VerifyComputerDeterminism` | 8.26 s. Three restored cases replayed a combined 5,800 ticks from match start. | 2.02 s. The uninterrupted cases supply the same three serialized checkpoints. | Both independent 6,000-tick Normal runs, all three reloads and validity checks, the saved scout and memory check, and all final hash comparisons still run. |
| `VerifyAi135SaveRestore` | 2.20 s. Replayed 3,301 prefix ticks to write two mid-wave saves. | 0.38 s. Writes both saves on the continuous baseline at ticks 1,501 and 1,800. | Each file is read through the save store and independently advanced to tick 2,400. The mid-wave assertion and both JSON comparisons still run. |
| `VerifyComputerWallsOpen` | 87.17 s. Recomputed reachability at all 175 race/map checkpoints. | 51.25 s. Reuses the flood result when the blocker set is unchanged within the same match. | Each checkpoint still checks every live computer structure, the Hall, and three deposits with the same adjacency and corner rules. |
| Source and Classic map checks | Reopened common source files and parsed the same valid map six times. | One read per cached path and one successful-map parse per run. | Each source assertion still executes. Malformed variants are independently parsed, and save reads stay live. |

Both supplied batch logs exited successfully with the opening-fixture marker and lack per-verifier times. The first Windows .NET SDK 5.0.401 Release sample ranked the wall matrix at 30.3 s, Easy curve at 17.8 s, Easy army cap at 12.2 s, tuning at 10.7 s, race matrix at 8.5 s, and difficulty guard at 6.4 s. The comparisons above are single wall-clock samples under varying machine load. The wall matrix needs all seven snapshots per match, the Easy bots need all offsets and their full-duration pins, and the race matrix and difficulty guard need their existing terminal outcomes.

**Evidence** The .NET comparison preserved 12 emitted pins byte for byte, including the determinism hashes, and the focused marker keys. It used the real simulation and save-store logic with .NET JSON in place of Unity's serializer. Source comparison found 501 opening Verify calls in their original order and 145 unchanged pin literals. Unity 6000.6.5f1 editor batch execution, full pin diff, and end-to-end timing are pending.

**Next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 batch mode with `ASHIRON_FIXTURE_TIMING=1` and compare the emitted pins and success marker against the coordinator's matching baseline.
