# AI-481 · Rejoin an online match

**Owner** Codex · **Status** Design and pure logic complete · **Base** `895d6739` (`int/m480`). Depends on AI-470 connection handling, AI-480 rules and the menu owners for later integration.

## What happens today

For a started PvP round, source inspection gives these outcomes. Timing depends on browser suspension, socket survival and server detection.

| Interruption | Player who left | Player who stays |
| --- | --- | --- |
| Reload | Boots to the normal menu. Session matches are skipped by Save, and a normal join uses a fresh UserId. No seat recovery. | Once the room drops below two actors for one gameplay second, gets VICTORY / “Your opponent left the match” if the round is unresolved. |
| Lock 20 seconds | Lock can suspend WebGL. If the socket survives, the same session can continue and the stall banner clears with confirmed ticks. If disconnection is detected, sees NO RESULT / “Connection lost” on return. | Can keep playing while verified ticks arrive. Shows the stall banner if they stop, or wins once the peer is removed and the departure check fires. |
| Lock 2 minutes | Suspension is likely long enough for disconnect. Same loss path when execution resumes, or the normal menu if the browser discarded the page. A surviving connection still follows the short-lock path. | Same departure victory after removal, potentially long before unlock. |
| Network loss | A brief stall can recover on the same connection. A client/plugin disconnect latches loss and has no retry. While stalled, LEAVE MATCH can end the local round with NO RESULT. | May continue on verified ticks, see a stall if those stop, or win when the actor disappears. If both lose connection, either local client can reach NO RESULT. |

Sources (paths relative to `unity/`): `Shared/MatchView/MatchRoom.cs:45–57,69–81` (version and session seam), `Assets/AshAndIron/Runtime/FirstMatchRuntime.cs:95,289,1132–1135,1165` (startup, focus, save and pause), `FirstMatchRuntime.Quantum.cs:95–100` (online never locally paused), `FirstMatchOnlineMenu.cs:54–72` and `FirstMatchRuntime.OnlineMenu.cs:69–85,135–144` (2 s stall, 8 s at startup, 4 s more to leave, result latch), `FirstMatchResultScreen.cs:58–73` (result text), `Assets/QuantumSim/Driver/QuantumMatchDriver.cs:184,232–241,313–324,338–351` and `RoomMatchView.cs:30–39` (identity, room close, loss and victory). Runtime filenames without a directory are in `Assets/AshAndIron/Runtime/`. The stall timer runs per rendered frame. AI-470 left live two-seat behavior unchecked. [AI-470 report](ai-470-connection.md#not-checked)

## Photon and first release design

- Realtime 5 quick rejoin can reuse a live client's cached connection data. On reload, fresh-connect with the same UserId, region and app version, then rejoin the prior actor. An active old connection can briefly block fresh rejoin, so retry with bounded backoff. PlayerTtl reserves an inactive actor in milliseconds (matchmaking arguments take seconds). EmptyRoomTtl governs an empty room's lifetime. [Disconnects](https://doc.photonengine.com/realtime/v5/troubleshooting/analyzing-disconnects#quick_rejoin_reconnectandrejoin) · [Async C#](https://doc.photonengine.com/realtime/v5/connection-and-authentication/async-extensions) · [UserIds](https://doc.photonengine.com/realtime/v5/matchmaking/userids-and-friends) · [Room lifetime](https://doc.photonengine.com/realtime/v5/troubleshooting/faq)
- Quantum 3.1 needs a new runner after disconnect and the same Quantum ClientId to reclaim the player index. A returning/late client pauses locally for a verified buddy snapshot, then catches up. With both players gone, room retention alone cannot supply the snapshot. Use a bounded start timeout. Quantum can replace missing inputs. [Reconnecting and snapshots](https://doc.photonengine.com/quantum/v3/manual/game-session/reconnecting) · [3.1 release notes](https://doc.photonengine.com/quantum/v3/getting-started/release-notes/release-notes-3.1) · [Input flags](https://doc.photonengine.com/quantum/v3/manual/player/input-flags)
- Keep the seat **60 seconds from server-detected inactivity** (`PlayerTtlInSeconds = 60`, including rematch rooms). Set empty room TTL to zero for v1. The remaining player sees “Opponent reconnecting” and can play on. Existing orders continue. The absent seat sends no new orders and gets no AI, pause, shield or reset. A verified HQ/surrender result already decided stands. At expiry the remaining player wins by forfeit. Explicit surrender ends immediately. If both are gone before a result, show NO RESULT when known. Check the original actor, round and seat. Drop queued commands and gate new ones on verified sync before the original deadline. Preserve that deadline and banner even if the actor reconnects before sync. Latch one terminal outcome.
- Persist one origin-local record only after a round is verified as running. Store schema, public room locator and round ID, region, app/rules versions, opaque anonymous per-round UserId (also the ClientId), and UTC expiry. The locator and ID are public labels, with seat ownership enforced elsewhere. Store no invite secrets, credentials, personal data, snapshots or commands. Refresh every 5 s while the local verified game advances, expiring 90 s after the last refresh. Local expiry only governs the offer and retry bound. The server governs the seat/result, including when the local clock changes. Clear on terminal reply, explicit abandon or invalid/expired record. Cold start offers REJOIN MATCH. A visible live page can retry automatically; show RECONNECTING, then SYNCING, with input disabled until verified.
- A hidden page can be throttled, frozen or discarded (`ProjectSettings/ProjectSettings.asset:90` also disables background running). On return, re-check wall time and transport. A still-healthy session continues. Recovery relies on the earlier save, as unload and background callbacks can be skipped. [Unity Web performance](https://docs.unity3d.com/6000.0/Documentation/Manual/webgl-performance.html)

## Follow-up cards (one day each)

Serve the same build locally to separate browser profiles A/B. Use a local scripted transport with a controllable clock for UI/policy acceptance and the coordinator's authorized Photon setup for transport gates.

| Card / owner | Two-browser acceptance |
| --- | --- |
| Storage and lifecycle / Runtime | Reload B after play begins. Only B gets REJOIN MATCH. Hide B for 20 s then restore. Test expired/version-mismatched storage, explicit abandon and new round replacement. Inspect storage for allowlisted fields only. |
| Actor rejoin / Driver | Cut B's WebSocket and separately reload B. B reclaims the original actor in-window; 2 min away fails. Repeat with A as leaver and in a rematch. A duplicate tab or changed round cannot take the seat. |
| Snapshot and command gate / Driver | A orders units while B is away. After B returns, both agree on a verified frame, original seat and fog. B cannot issue commands until synced. Missing buddy times out; both tabs disappearing does not start a fresh round. |
| Presence and result / Rules | A plays on and sees the banner during B's absence. Script HQ defeat, surrender, return at expiry, both away and repeated drops. Both clients agree on the one result; a reconnecting transport never extends the original deadline. |
| Authority proof / Architect | On the local stub, copy B’s public labels to A and deny B’s seat to A. Feed conflicting outcomes and accept only the authority’s result. Identify the production authority before enabling release. |

**User decision** Approve 60 s play-on with a forfeit at expiry. Recommend approval and keeping release gated on authenticated seats and authoritative results. Client-supplied UserId alone permits impersonation.

**Evidence** `Shared/MatchView/MatchRejoin.cs` and the new partial fixture implement the record and decision table. Windows .NET SDK 5.0.401 built the shared sources and ran the fixture offline (`online_rejoin=1`, zero warnings/errors). Both new GUIDs are unique and 32 hex characters. Unity 6000.6.5f1 / WebGL, browser lifecycle, Photon rejoin and the full Unity fixture gate remain unverified. Menu wiring belongs to the follow-up.

**Next action** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and checks for `online_rejoin=1` and unchanged pins.
