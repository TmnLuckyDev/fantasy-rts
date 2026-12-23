# AI-002: Unity migration architecture

**Status** Proposed migration architecture. The user confirmed that the Unity project will start in this repository. See [AI-012](backlog-archive.md#ai-012-unity-project-bootstrap) for project status.

## Recommendation

Target native Android and iOS with Unity, validating Android first and bringing iOS through the same acceptance gate. Keep browser play in scope through the existing Phaser/TypeScript build; do not make Unity WebGL a first-slice requirement. Preserve the current Node simulation as the online authority and `ws` service. Do not rewrite the backend for Unity. Make the first Unity slice an offline, one-map solo match so its core loop, touch UX, pause and local checkpoint can be proven without online-service dependencies. Add Unity online play as a later phase through a versioned protocol adapter to the existing service.

Use the offline Android slice as the working direction. Track later platform and online decisions as those phases approach. AI-008 verifies the toolchain and AI-012 starts the project.

## Verified baseline

- The audited prototype has a Phaser 3.90 / TypeScript client, Vite builds, and a Node server. It uses Capacitor 8.6.2 to package Android and iOS apps. [Package metadata](../../package.json) · [Mobile builds](../mobile-app.md)
- `src/server/match.ts` owns authoritative match state and advances at 20 Hz. Rooms send faction-filtered snapshots at 10 Hz; `src/server/rooms.ts` owns room lifecycle and seat recovery. The current service uses WebSocket (`ws`) and validates inbound messages ([architecture.md](../architecture.md)).
- The wire contract is a TypeScript discriminated union, not a separately versioned schema. The browser connection uses JSON WebSocket messages, a `delta` subprotocol, reconnect backoff and saved seat tokens ([protocol.ts](../../src/shared/protocol.ts), [network.ts](../../src/client/network.ts), [snapshot-delta.ts](../../src/shared/snapshot-delta.ts)). Server-side authorization, visibility and order validation remain authoritative.
- Offline solo is not a standalone shared simulation package: the worker runtime imports `Match` and `ComputerOpponent` from `src/server/`. It checkpoints match and AI state locally. The current mobile app is a packaged WebView; backgrounding pauses/checkpoints solo and closes/reconnects the online socket ([solo-runtime.ts](../../src/client/solo-runtime.ts), [mobile-app.md](../mobile-app.md)).
- Browser, Android WebView and iOS simulator checks exist. The docs explicitly leave physical-device touch, lifecycle and cross-platform online testing outstanding ([mobile-app.md](../mobile-app.md)). These are prototype checks, not Unity evidence.

## Architecture options

| Option | Benefits | Costs and risks | Assessment |
| --- | --- | --- | --- |
| Unity client + existing Node authority, `wss` | Reuses live rooms, server validation, fog-filtered snapshots and reconnect; smallest disruption to online service | Requires a Unity transport/DTO adapter; the current TypeScript contract is not versioned; Unity WebGL would need browser-compatible networking | Recommended for the online phase; not required to prove the offline slice |
| Move authority/simulation to a new Unity server | One C# rules implementation for Unity online and solo; possible future server deployment choices | Replaces proven Node room/runtime behavior, duplicates or migrates extensive simulation and tests, changes deployment and reconnect semantics | Defer; no evidence currently justifies a backend rewrite |
| Unity-hosted or peer-to-peer multiplayer | Could avoid a dedicated authoritative service | Host lifecycle, cheating, reconnect, NAT and mobile suspension become product risks; abandons current room authority | Do not pursue without a new product/technical decision |

## Boundaries and phases

1. **Verify prerequisites.** Confirm the Unity editor, license and Android toolchain in AI-008. Bootstrap the project in AI-012 and write the first-match rules in AI-009. Confirm iOS/Xcode availability when scheduling iOS work.
2. **Native offline slice, Android first.** Unity owns a small C# solo simulation and AI subset; package all required assets locally. Deliver one portrait land map, one human-vs-orc matchup, gather/build/recruit/move/attack/destroy-HQ loop, pause/background handling and local save/reopen. No online rooms, full roster, naval play or feature parity. Keep the existing Phaser browser and Capacitor builds unchanged and playable as the reference.
3. **Online client against existing service.** Add a versioned, transport-neutral message DTO contract and compatibility fixtures before connecting Unity. The Unity adapter uses secure WebSocket (`wss`) to the current Node service. Unity sends player intent; Node continues to own simulation, validation, visibility and outcomes. Preserve current clients during rollout. Negotiate protocol version and reject incompatible clients clearly. Keep deltas optional until full snapshots and recovery behavior are proven.
4. **Lifecycle and platform expansion.** Add seat-token storage and reconnect tests for Unity, including background/foreground and process restart. Port the approved gameplay breadth in slices. Pass Android gates before iOS parity; decide from native evidence whether a separate Unity WebGL client has enough value to justify its constraints.

### Protocol and persistence rules

- Treat JSON messages as DTOs, not shared runtime objects. Specify a schema/version, required fields, limits, error behavior and compatibility policy; generate or validate both sides from that contract where practical. Do not let Unity client state become authoritative online.
- Preserve the existing `ws`/`wss` service initially. Its current messages include queue/lobby/session, orders, room state, snapshots and deltas. Keep the service's validation, ownership checks and faction-specific visibility at the authority boundary.
- Unity solo saves should be local, versioned and migratable. Checkpoint on pause/background and periodically during play; test force-stop and reopen. A local save is not an online seat credential.
- For online recovery, retain server-issued seat tokens and the service's reconnect grace semantics. Store secrets with platform-appropriate secure storage in Unity; do not assume WebView `sessionStorage` behavior carries over. Define expiry, logout/leave and stale-token handling in the protocol phase.

## Risks and controls

- **Rules drift:** the Unity solo port and Node online engine will be separate implementations. Start with a deliberately small rule subset and shared scenario fixtures; compare outcomes before expanding.
- **Implicit protocol:** current TypeScript message types have no explicit version negotiation. Establish schema, fixtures and compatibility tests before exposing Unity clients.
- **Scope creep:** current prototype includes five races, heroes, upgrades, formations/templates, fog, naval maps, saves, reconnect and multiplayer. Keep the first slice narrow; add features only through backlog decisions.
- **Mobile lifecycle and devices:** WebView evidence does not prove Unity behavior, performance or usability. Gate on agreed minimum Android and iOS hardware, physical touch, safe areas, interruption and process-restart tests.
- **Web divergence:** retaining Phaser means browser and Unity features may differ during migration. Name Phaser as the supported browser/reference path and publish which gameplay slice is available on each client; revisit Unity WebGL only with demand and test evidence.

## Phone-testable vertical-slice boundary

The proposed first slice is an Android portrait install that runs entirely offline. A player can start a fresh match, gather resources, place a building, recruit a basic unit, issue a battlefield order, engage an AI opponent and reach a headquarters victory/defeat outcome. The app can pause, background, return and reopen a saved match without losing its checkpoint. The screen respects safe areas and exposes every required action through touch. One map, one matchup and a small set of basic units/buildings are enough; no multiplayer, reconnection, account, store, naval content or full-race parity is implied. Exact content and device gates require approval in AI-004/AI-005.

## Product decisions

The user confirmed a new Unity project in this repo and an eight-year-old Android reference phone. Use a 2018 Google Pixel 3 on stock Android 12 for physical testing. Confirm public release platforms and whether iOS parity is needed for the first public test once there is a playable Android slice. Revisiting the online authority or making Unity Web a requirement would change the migration plan.
