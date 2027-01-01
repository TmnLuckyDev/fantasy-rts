# AI-569 Rooms stand up to broken input

Offline checks passed. The Unity gate is pending. Codex owns this card, which depends on AI-553 and uses `c4aa023e` as its updated base.

## What failed and what changed

- Invite handling now bounds the fragment and accepts only a canonical room code. Shared links use a valid HTTP(S) page. Room diagnostics omit room codes and their derived tags.
- Room protocol `b7-3` checks the rules version, round identity, setup types and bounds, race and approved hero kit. Both seats agree on the exact opening setup and kit pair before play. The driver checks the negotiated world config against that agreement. A room property can no longer declare a running match out of sync. The coordinator removed the block on the signature ability (War Cry and the like): it is learned from level 1 and is cast that way online.
- The command reader bounds varints, text and actor runs before consuming them. Invalid payloads follow the deterministic rejection path. Rematch votes belong to the finished round, with a matching proposal from the old host and local consent. Rejoin checks the persisted record, room, round and seat, and uses the server seat result for refusals.

## Evidence and Unity handoff

- Guarded `RoomInputLab` passed **2,236 assertions** on Windows with .NET SDK 5.0.401 and the local Quantum `BitStream`. Cases include wrong, missing, oversized, older and hostile inputs, approved kit and rematch fixtures, runtime config overrides, the existing valid command wire bytes and 2,048 seeded packets decoded independently by two readers.
- Fixture source scan against `c4aa023e` was clear. The editor/development syntax scan found zero duplicate members across 38 `FirstMatchRuntime` files. No expected match hash files changed. No pinned runtime hash movement was measured. `RejectHash` and the Quantum frame checksum can differ from the old implementation for malformed orders and direct legacy casts by the chosen PvP kit hero because those inputs now take the rejection path.
- The offline Quantum compile script reported 13 errors from stale generated definitions for `WorldUnit.Seen`, `WRememberedWalls` and `WKeep` on the updated base. The project pins Unity 6000.6.5f1. Editor and WebGL transport, full two-frame ownership and checksum behavior, SDK diagnostics and the current match pins remain unverified. No Photon connection was opened.

**Next action**

In Unity 6000.6.5f1, regenerate Quantum code and run the offline Editor gate for `RunOpeningEconomy` and `AshAndIron.QuantumSpike.Editor.CommandLayerTest.Run` on this branch.
