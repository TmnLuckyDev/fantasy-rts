# AI-536 · Review 30 fixes

**Status** · Five fixes committed. Finding 4 awaits a Quantum schema change. Codex owns the card. The branch starts at local `int/batch6` and includes AI-517 via `0b4e5ee9`. The merge kept Batch 6's timed fixture registrations and added AI-517's check.

| Finding | Commit | Change and evidence |
| --- | --- | --- |
| 1 · Room version | `7f9856a6` | `MatchRoom.cs` uses `b7-1`. .NET first admitted `b6-1`, then rejected it with the existing message and admitted `b7-1`. |
| 2 · Result exit | `8d311f37` | The shared PvP layout keeps BACK TO MENU in view through rematch and disconnect. Solo uses the compact fallback if its menu would clip. .NET reproduced clipping at 568 × 200 and passed at that size, 568 × 148, 320 × 92 and 568 × 60, with DPR 1 and 2 and safe insets. |
| 3 · Worker approach | `cf919342` | Both simulations use the ordinary blocked-goal route toward hostile structures. The offline worker previously stopped at (8,15). Now it and the soldier settle at (15,11), next to the wall at (15,12). One partial verifier is registered as `Timed(VerifyReview30, autoKeys)`. |
| 5 · Room logs | `ec1798ad` | Lobby and Quantum diagnostics use a two-hex-character tag. Node found raw-code logging or log-dependent setup in five files before and zero after. Both live scripts now get the invite from the host's copy action and pass syntax checks. |
| 6 · Live invites | `5a8d785d` | The latest invite waits during play, in a room or while rejoin is offered. Joining still requires JOIN. Node went from a missing live reader to passing initial, changed, repeated and cleared fragments. The .NET pending-invite probe also failed before and passed after. |

**Finding 4 · Schema handoff.** The offline reproduction shows the route opens when a remembered wall dies in fog, and toggling `seen` leaves `MatchHash` equal. Quantum destroys the unit carrying `Seen`. Add a frame-owned wall-memory bitset in `World.qtn` (512 UInt64 words for two seats, like the fog grid). Refresh visible cells from enemy wall occupancy, including empty cells, and retain hidden bits across rollback and rejoin. Match that update and routing order offline. Persist the offline counterpart, seed legacy saves from surviving seen walls, and include ordered memory and structure `seen` in `MatchHash`. Finding 4 remains open in both simulations.

**Pins and replays.** The marker gains `review30_fixes=1`. All 89 existing offline replay summaries were byte-identical across the worker fix, including `p1-walls-unseen`, `p1-structures-wall`, AI-221 and AI-222. No existing offline fixture hash or parity summary is known to move for the five fixes. Check the six `skirmish-*.golden` checksum pins after AI-517 code generation. For finding 4, compare the `AI217_QHASH` Normal, Hard, Easy and save-round-trip lines and Quantum checksums. Extend `p1-walls-unseen` with a hidden kill followed by rescouting.

**Verification and next action.** Windows, .NET 5.0.401 and Node 24.18.1. Determinism lint passed for 50 simulation files. `qc.sh codex-ai-428` reported nine errors from stale generated code missing `WorldUnit.Seen` and `WKeep`. Unity fixtures, live WebGL rooms, device taps and Quantum parity remain unverified. Next action for the coordinator: regenerate Quantum code in Unity 6000.6.5f1 for this worktree and run `FirstMatchFixtureVerifier.RunOpeningEconomy`.
