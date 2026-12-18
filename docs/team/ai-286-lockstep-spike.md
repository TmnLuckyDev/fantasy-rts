# AI-286 Lockstep over Photon Cloud: feasibility spike

Date: 2026-12-18. Branch `spike/ai-286-lockstep` (commit 5862687, worktree `.tmp/lockstep-spike-20261218`, not pushed). No gameplay code changed.

## Question A: cross-platform determinism of the oracle

Result: equal. All 321 hash lines matched, tick 20 to tick 6400 plus the final line.

- Script: the AI-221 two-seat script (`MatchReplayBatch.Script`), computer on (seat 1 computer, difficulty `easy`), 428 recorded commands, 6400 ticks, one hash every 20 ticks. Final line `final:6400:461f94fd7271a57c`. All 321 hashes were distinct, so the state moved every window.
- Platforms: Windows editor batch (Mono) and the WebGL build (IL2CPP/wasm) in headless Chromium via Playwright, served on port 4250. Both ran `MatchReplayer.Run` on the same replay text (`Assets/AshAndIron/Spike/Resources/spike-replay.txt`). The web run took 2.97 s for 6400 ticks including the computer.
- Adjustments to reach 6000 ticks: the stock script ends the match at tick 4213 (the tick-2000 Advance) or 5473 (without Advance, Normal), so the spike drops the Advance commands and uses `easy`. The recorded commands are therefore partly rejected on replay (23 accepted, 404 rejected), which is deterministic and still exercises economy, training, builds, research, combat and the computer for 6400 ticks. A full-acceptance script on a longer match would be a stronger proof but is not expected to differ.
- Not covered: Android/iOS (ARM, IL2CPP), Safari/JavaScriptCore, and a faster/older CPU. Integer-only code makes a divergence unlikely, but the lint plus one hash run per target platform should be a permanent CI gate.
- Files: `Assets/AshAndIron/Spike/SpikeLockstepRuntime.cs` (`?lockstepSpike=1` prints `LSSPIKE_HASHES`), `Spike/Editor/SpikeLockstepEditor.cs` (Record, Hashes), `spike/web/lockstep-hash.mjs`.
- Build: Web build from the spike worktree (source abf5e89 plus the spike files), `Build/Web.wasm.gz` SHA-256 `5a2cee858a1e082ccfb59c4ace23f477fae0b2de62d909db3485edf5711c63da`, `Web.data.gz` `a5a92b35469467d755ea63e70e67c66283d0e5b6a6bd75e2c8b297617d58e022`. One build. Provisional on the spike commit.

## Question B: Photon Realtime relay with the existing Quantum app

Result: works. The Quantum-type app accepted plain Realtime rooms and events when its AppId was used as the Realtime AppId (`AppSettings.AppIdRealtime`), region `eu`. No separate Realtime app was needed for the test. The AppId was read from the file at runtime and never printed or copied.

- The Quantum SDK 3.1.0 has no standalone dll with the Realtime API. `PhotonClient.dll` (netstandard2.0, namespace `Photon.Client`) is the transport; the Realtime API (`RealtimeClient`, `LoadBalancingClient`, `AppSettings`, room and event calls) is one source file, `Assets/Photon/Quantum/Runtime/Realtime/Code/Realtime.Common.cs` (665 KB). A net5.0 console app (`spike/RealtimeSpike`) compiles that source in place and references the dll in place (nothing from the SDK is copied into the repo). Three workarounds were needed outside Unity: stubs for `ConnectionHandler` and `SystemConnectionSummary`, a tiny `UnityEngine` stub assembly (Vector2/3/4, Quaternion, Debug) because the dll references it, and `GenerateDependencyFile=false` because the unitypackage file is named `asset`. Run: `dotnet bin/Release/net5.0/RealtimeSpike.dll eu 1200 realtime`.
- Test: two clients in one process connect to EU, one room (MaxPlayers 2). A sends one reliable RaiseEvent per tick at 20 Hz for 1200 ticks (60 s); B echoes it. Both clients are on the same dev machine (Windows, home connection), so these are the latencies to the EU Photon servers from this location.

| Metric | Value |
| --- | --- |
| Joined (both in room) | 0.85 to 1.5 s from connect |
| Events sent / received by B / echoed to A | 1200 / 1200 / 1200 (no loss, reliable UDP) |
| Round trip A to B to A, median / p95 / p99 / max | 92.1 / 123.1 / 137.9 / 167.0 ms |
| One way A to B, median / p95 / max | 56.6 / 76.7 / 107.2 ms |

- One way includes the 2 ms service-loop poll on the receiver. With one-way p95 near 77 ms and max 107 ms, an input delay of 3 ticks (150 ms) hides almost everything; 4 ticks (200 ms) is safe for most mobile links.
- Plan facts to verify (coordinator said: Quantum product type, 100 CCU, 300 GB/month): the test shows the Quantum app type serves Realtime. From public Photon docs, a Realtime app on the free plan is 20 CCU, paid plans scale by CCU, and traffic is billed per GB; not verified here against the dashboard, so the coordinator should confirm that Quantum 100 CCU applies to Realtime rooms rather than a separate Realtime quota. Traffic estimate for lockstep: a command is tens of bytes, about 20 sends per second per player, so well under 10 KB/s per player including Photon overhead, roughly 36 MB per player-hour; 300 GB/month covers several thousand player-hours. Realtime rooms are limited to 100 CCU on this plan, so about 50 simultaneous 1v1 matches.
- Not tested: WebGL transport (WebSocket, `PhotonLibs/WebSocket`), mobile networks, reconnect/rejoin, unreliable events, region matchmaking, room-code lobby calls (`OpJoinRoom` by name, `OpCreateRoom`).

## Effort estimate for a lockstep MVP (cards)

1. LS-1 Relay client (S/M, 3 to 4 days): a `Runtime/Net` wrapper around `RealtimeClient` in a Unity package or asmdef: connect, room create/join, RaiseEvent of command batches, service loop, WebGL WebSocket. Reuse the SDK Realtime source (Quantum SDK license terms need a check) or the Photon Realtime UPM package.
2. LS-2 Command wire format (S, 1 to 2 days): binary encode `MatchCommand` plus tick and seat, deterministic order per tick (seat, sequence), per-tick empty-turn acks so both sides know a tick is complete.
3. LS-3 Lockstep turn scheduler (M, 4 to 5 days): fixed 20 Hz sim; input delay of 3 ticks adaptive to RTT; stall when a turn is missing; catch-up after a stall; both seats run the computer-free two-human path (AI-222 human seat 1).
4. LS-4 State hash check and desync handling (S, 2 days): exchange `MatchHash` every 20 ticks, flag a desync, show a dialog, dump the replay (the AI-221 recorder already exists).
5. LS-5 Room-code lobby (M, 3 days): 4-letter code to a Realtime room name, host sets map/race/settings and they travel in the first event; ready handshake; leave and cancel.
6. LS-6 Disconnect, pause and reconnect (M, 3 to 5 days): rejoin with the command log replay, timeouts, surrender; app background handling on mobile.
7. LS-7 Platform pass (M, 4 to 6 days): WebGL websocket and CORS, Android and iOS IL2CPP hash parity run, Safari, mobile network drop and handover.
8. LS-8 Cross-platform hash gate in CI (S, 1 to 2 days): the editor plus WebGL replay compare from this spike made permanent, plus Android.
9. LS-9 Spectator, ranked, anti-cheat (out of MVP): lockstep trusts clients, so a hostile client can read hidden state (fog) in memory and send commands the rules reject; plan an optional authoritative server later.

Total about 4 to 6 weeks of one developer for a two-player MVP with a room code; most of the risk is in LS-3, LS-6 and LS-7.

## Risks

- Hidden information: every client holds the full state, so fog of war and maphacks cannot be enforced (PvP integrity), a structural limit of lockstep.
- Determinism drift: any new float, `Dictionary` order, `HashSet` order or platform-dependent API breaks it; the lint plus the hash gate must stay on every card. Only Windows Mono against WebGL IL2CPP is proven so far.
- Latency feel: 57 ms one-way median means a 150 ms command delay; acceptable for an RTS, but any WAN worse than this one stalls both players; there is no rollback.
- Quantum SDK source reuse: the Realtime source ships with the Quantum SDK; check its license for use outside Quantum, or use the Photon Realtime package (needs an Architect decision on new packages).
- Plan limits: 100 CCU and 300 GB are enough for beta but a launch needs a plan check; Quantum product type may bill differently than a Realtime app.
- Replay length: the stock replay ends the match near tick 4200 to 5500; a longer fully accepted script is still worth adding.
- Scope: Quantum rewrite (unity/QuantumSim) gives server-side snapshots, rollback and anti-cheat options; lockstep gives reuse of the existing rules at the price above.

## Next action

Decision for game-architect: approve LS-1, LS-2 and LS-3 as a two-week prototype (two editors, one room, the AI-221 script driven through the relay with the hash check), plus an Android IL2CPP hash run of this spike replay first, since it is a one-build check that closes the largest determinism gap.
