# AI-214 · PvP transport plan (Unity client on the existing Node server)

Owner: Game Architect. Docs only. No code edited, no live-site connection, nothing committed. Read at branch `ai-004-first-unity-match`, HEAD `ecb93f6`. Backlog note: AI-214 was allocated by the brief; the highest ID found in `docs/team/backlog.md` was below it and no `ai-214-*` file existed.

## Recommendation

1. **Unity is a renderer and command sender in online matches. Do not try to make the C# sim bit-identical with the TS sim.** The Node server is fully authoritative: it runs its own float sim at 20 Hz and pushes per-player, fog-filtered snapshots (10 Hz). It does not relay commands for lockstep, so lockstep or client prediction of rules is neither possible nor needed. The Unity sim stays the offline/solo engine.
2. **No server work is required for the five races.** `src/shared/protocol.ts:10` already lists human, orc, dwarf, elf, undead, and `src/shared/race-rules.ts` has rows for all three extra races. The server limits are two seats, 1v1, and the six TS map ids (not Unity's `first-land`).
3. **Transport:** JSON text over a WebSocket to `/socket`; Unity side uses one thin `IWireTransport` over a vendored, pinned WebSocket wrapper that works on WebGL (JS) and Android (`System.Net.WebSockets`), and Newtonsoft JSON for typed DTOs (`JsonUtility` cannot read these messages).
4. **First card (smallest end to end):** Unity connects to a local server, creates or joins a room, shows both seats and the other player's Ready flag. Everything else builds on it.
5. **Development never touches the live site.** The server already starts locally with one command (below). Three tiny items need a user decision (see end), none is required for card 1.

## Verified facts

Everything in this section was read from source in this session; line numbers are at HEAD. Nothing was executed.

### Server authority and tick handling

- The server owns the match. `Rooms.step` runs `room.match.step()` once per call (`src/server/rooms.ts:331-332`), called from `setInterval(..., 1000 / TICK_HZ)` (`src/server/index.ts:139`), with `TICK_HZ = TICKS_PER_SECOND = 20` (`src/shared/match-settings.ts:7`, `src/server/match.ts:27`).
- Clients never send a tick. A `command` is applied immediately on receipt, between ticks (`rooms.ts:177-193` calls `Match.execute`/`executeGroup`/`trainGlobally` at once). There is no command queue, no scheduled-for-tick field, no input log. This is state-sync, not lockstep.
- Snapshots: `rooms.ts:337` broadcasts every 2nd tick (10 Hz), plus one on match start, finish, attach (`rooms.ts:282`) and rematch. Each peer gets its own view: `Match.view(faction)` filters entities by fog and strips enemy-only details (`src/server/match.ts:2073-2116`). The server therefore never leaks hidden information to a client; a Unity client cannot become a maphack.
- Pause: if a seat has no peer during a live match, `paused()` is true (`rooms.ts:362-364`), ticks stop and commands get the error `The match is paused until everyone reconnects.` (`rooms.ts:178-181`).
- Wire format: JSON text frames only. A binary frame closes the socket with 1008 (`index.ts:127-130`). Inbound limit `maxPayload: 16_384`, `perMessageDeflate: false` (`index.ts:63`). Outbound sends are skipped for a peer whose `bufferedAmount >= 256_000` (`rooms.ts:49`, `372`, `384`).

### Message protocol

Types are in `src/shared/protocol.ts:204-234`; parsing and validation in `src/server/validate.ts:13-178`.

Client to server (`ClientMessage`):

| type | fields | validation and behavior |
|---|---|---|
| `create` / `solo` | `race` or legacy `faction`; `opponentRace` (solo only); `settings?` | `validate.ts:23-31`. Settings go through `parseMatchSettings`; a bad value rejects the whole message. Room code is 5 chars from `ABCDEFGHJKLMNPQRSTUVWXYZ23456789` (`rooms.ts:13`, `256-259`). Room cap 40 (`rooms.ts:15`, `255`). |
| `join` | `code` (`^[A-Z2-9]{5}$`), `race` or `faction` | `validate.ts:40-43`. Fails with `Room is unavailable or already full.` if the room has a match or two seats (`rooms.ts:116-119`). Second joiner gets the other faction. |
| `resume` | `code`, `token` (64 hex) | `validate.ts:44-45`, `rooms.ts:95-111`. Unknown room or token gives `error` with `resetSession: true`. An already-attached old socket is closed with code 4000 `Session replaced`. |
| `leave` | none | `rooms.ts:134-137`, `285-308`. In a lobby the seat is removed; in a live match it is a forfeit (`winner: opposite`, `reason: 'disconnect'`). Against the computer it closes the room. |
| `faction` | `faction` | Lobby only, and only while you are alone in the room (`rooms.ts:196-205`). Resets race to the faction name. |
| `race` | `race` | Lobby only; resets Ready for both seats (`rooms.ts:206-209`). |
| `settings` | full `MatchSettings` | Lobby only, host (seat 0) only, else error `Only the host can change match settings.`; resets Ready for both (`rooms.ts:210-217`). |
| `ready` | `ready: boolean` | `rooms.ts:218`. When two seated, connected seats are Ready the match starts (`rooms.ts:219-223`). |
| `queue` / `cancel-queue` | `queue` has `race` | Public matchmaking, see below. |
| `rematch` | `map?`, `swap?` | Needs a finished two-human match with both peers attached; first vote stores options, second vote starts it (`rooms.ts:138-176`). |
| `command` | `ids: number[]` (max 1000, positive safe ints), `order` | `validate.ts:65-69`. Empty `ids` is legal only for `build` and `wall-line` (server picks an automatic builder). Order kinds in `protocol.ts:161-194`; each parsed field-by-field in `validate.ts:93-178`; unknown kinds yield `null`. |
| `group-command` | `group` (troop group), `order` (move/advance/attack/halt) | `validate.ts:60-64`; applied to every owned unit in the group (`match.ts:368-377`). |
| `global-train` | `unit`, `count` | `validate.ts:58-59`, `rooms.ts:183-187`, `match.ts:1157`. |

Server to client (`ServerMessage`, `protocol.ts:229-234`): `session {code, token, faction}`, `room {room: RoomState, faction}`, `error {message, resetSession?}`, `queue-status {waiting}`, `snapshot`, and (only on the delta subprotocol) `delta`.

- `RoomState` (`protocol.ts:133-149`) carries `code, map, mapSeed, settings, host, report, mode, phase ('lobby'|'playing'|'finished'), players[{faction, race?, connected, ready}], result, paused, reconnectSeconds, rematchReady, rematchOptions`. Built in `rooms.ts:396-421`. `race` is omitted when it equals the faction name.
- `Snapshot` (`protocol.ts:228`): `tick, entities[], effects[], resources, population, fog (base36 string), upgrades, income, deposits, depleted, alerts, templates, hallLevel, controlScore, controlSites, corpses`. Positions are floats in world pixels (`TILE = 32`, `src/shared/map.ts:4`).
- Delta: the client may offer WebSocket subprotocol `ash-iron-delta-v1` (`snapshot-delta.ts:3`, `network.ts:98`). If it does not, `peer.protocol !== deltaProtocol` and the server sends full JSON snapshots every time (`rooms.ts:386-389`). A delta carries `base` (previous tick); `applyDelta` returns nothing if `base` differs from the held snapshot (`snapshot-delta.ts:78-79`) and the client then closes with 4001 and reconnects (`network.ts:112-117`). A new `session` message resets the base (`network.ts:123-127`).

### Validation and stale-state rejection

What the server does reject, and how:

- Ownership: `command` rejects the whole order if any id is missing or not owned by the seat (`match.ts:360-364`, returns false, so the generic error `That order cannot be issued.`, `match.ts:313-317`). Group orders only ever touch owned units (`match.ts:375`).
- Target and rule checks happen inside `issue` and helpers (`constructionError`, `trainGlobally`, rally tile checks at `match.ts:380-386`) and come back as an `error` string. These errors are free text, uncorrelated with the command that caused them (no sequence number).
- Stale references: ids of units that died are simply "not found", so the order is rejected. Two explicit revision guards exist: `cancel-training-run` carries `revision` and is refused when the queue changed (`match.ts:454-457`); `template-replenish` carries `expected` and is refused when the planned additions differ (`match.ts:991-1000`).
- Result: after `match.result` is set, `command` returns false (`match.ts:348`, `374`).
- Rate and abuse: token bucket of 20 messages, refill 0.012 per ms (about 12 per second); an empty bucket closes with 1008 `Message limit` (`index.ts:113-131`). Five invalid messages close with 1008 (`index.ts:134`). Max 150 sockets (`index.ts:105`). A 25 s pong timeout terminates the socket (`index.ts:140-145`); `ws` clients answer pings automatically.
- Origin: a browser `Origin` header must be in `allowedOrigins` (mobile origins plus env `ALLOWED_ORIGINS`/`WEB_CLIENT_ORIGIN`) or equal the request host (`index.ts:94-110`). A request with no `Origin` header is accepted. Path must be exactly `/socket`.
- What does not exist: a client tick, a command sequence number or ack, a protocol version in any handshake, and server-side input logging. Staleness protection is therefore "ids and revisions are re-validated against live state at apply time", plus the delta base check and the resume token.

### Lobby, reconnect, rematch, queue

- Lobby: seat 0 is the host and owns settings. Reconnect window 45 s, 90 s with `extendedReconnect` (`rooms.ts:14`, `314`, `344`); an empty or 30 min idle lobby closes (`rooms.ts:16`, `315`). A finished room closes after 5 min (`rooms.ts:17`, `321`).
- Reconnect: the client keeps `{code, token, faction}` and sends `resume` on every open; backoff 500 ms doubling to 5 s; closes on app inactive; code 4000 clears the session (`network.ts:91-141`). The seat stays attached to the match for the window; on expiry the connected player wins by `disconnect` (`rooms.ts:349-359`).
- Restart recovery: with env `MATCH_SAVE_FILE` the server autosaves every 5 s and restores rooms with all seats detached (`index.ts:65-92`, `rooms.ts:59-81`). Only rooms with a match are saved; lobbies are lost on restart.
- Rematch: faction swap re-sends `session` with the new faction (`rooms.ts:169-171`); the match restarts with new `Match.start` and `revealed`/`snapshots` caches cleared.
- Public queue (`rooms.ts:228-252`): first-come pairing, no skill rating. The server picks everything: human seat to the earlier waiter, map `ashford-original`, 12 minutes, population cap 120, both Ready, match starts immediately. The queue is dropped on `create`/`join`/`resume`/`solo`. The client picks only its race.

### Unity runtime facts relevant to the transport

- `MatchState` is JSON (`JsonUtility`) with integer `x`, `y`, `hp`, `team` (0/1) and string `kind` (`unity/Assets/AshAndIron/Simulation/FirstMatchState.cs:10-43`). The server uses float pixels, faction `human`/`orc` as seat id, and kind strings such as `blade`, `heavy`, `headquarters`. A mapping layer is needed in both directions.
- `Packages/manifest.json` has only `androidjni`, `imgui`, `physics`. There is no WebSocket package and no JSON package. `FirstMatchFlow.cs:217,243` already uses `UNITY_WEBGL` conditionals, and `MatchSaveStore.cs` already splits WebGL (PlayerPrefs) from native (file), which is the pattern to copy for the saved seat token.
- `FirstMatchRuntime.cs` mixes the tick loop with presentation (architecture note in the assignment). One writer at a time; online mode must not run the local tick loop.
- Unity's `first-land` map is Unity-only (no such id in `src/`). Unity already accepts the TS ids `ashford-original`, `ashford-expanded`, `pinewatch-vale`, `ironbreak-pass`, `twinmere-basin` (`FirstMatchSettings.cs:32-33`). `shattered-isles` and its naval rules are AI-163 territory.

## Unity client design

### WebSocket and serialization (recommendations, not verified in Unity here)

- Unity 6000.6 `System.Net.WebSockets.ClientWebSocket` works on Android/Standalone but not in WebGL; browsers need a JS bridge (`.jslib`). So WebGL and Android need different backends behind one interface.
- Recommended: define `IWireTransport { Connect(url, subprotocols), Send(string), event OnText/OnOpen/OnClose(code)/OnError, Tick() }` and implement it once with the open-source NativeWebSocket package (MIT; WebGL via jslib, native via `ClientWebSocket`), **vendored at a pinned commit under `unity/Assets/AshAndIron/Runtime/Net/`** rather than a floating git URL package. Reason: reproducible builds, no network fetch in CI. A card gate must prove it compiles for WebGL and Android and reports close codes (4000/4001 matter). If the vendored library cannot report close codes on WebGL, replace it with a ~150-line jslib of our own; the interface makes this a local change.
- Do not send `ash-iron-delta-v1` in the first cards. Without a subprotocol the server sends full snapshots (`rooms.ts:386-389`), which removes the delta-base failure mode while the client is young. Add the subprotocol in a later optimization card after a bandwidth measurement (a full JSON snapshot with hundreds of entities every 100 ms is the cost being deferred; measure before deciding).
- Serialization: JSON text. `JsonUtility` cannot handle optional/polymorphic shapes or `Record<...>` maps, so use the official Unity Newtonsoft package (`com.unity.nuget.newtonsoft-json`) with typed DTO classes and a `link.xml` to keep them under IL2CPP stripping. Ignore unknown fields (server adds fields over time). Keep DTOs in a Runtime file group separate from `Simulation/`.
- Platform specifics: WebGL needs `wss://` from an `https` page and a server `Origin` allow-list entry (below). Android needs the `INTERNET` permission, `wss://` in release, and a debug-only cleartext allowance (`ws://10.0.2.2:PORT`) for emulator tests. Android lifecycle should mirror `network.ts:68-81`: close on pause, `resume` on focus.

### Bit-identical or renderer of server state

- Choice: **renderer of server state.** The server never accepts a client state or hash, the client never sends a tick, and each client receives only its fog-filtered view, so even a perfect C# port could not reproduce the hidden state.
- Concrete parity risks if the Unity sim is also run for online matches (reason to forbid it): (1) numeric: TS uses float pixel coordinates and speeds divided by `TICK_HZ` (`match.ts:1699`, `2054`) while Unity uses integer cells and a different pathing/combat order (documented deviations, `ai-160-typescript-parity-audit.md`); results would drift within seconds. (2) Content: the Unity offline sim lacks or differs on rows the audit lists as Missing (naval AI-163, formations AI-124, Army Groups, Control objective) and has Unity-only behavior (Unity `first-land`). (3) Client-side prediction of orders would show things the server then rejects.
- Consequences the cards must handle:
  - Costs, stats and affordability shown in the command card still come from Unity tables; they can disagree with the server. The server wins: the UI may grey out locally but must never block an order the table calls illegal without a server refusal path, and every `error` string is shown as a toast.
  - Unknown entity kinds or fields must render a placeholder rather than throw.
  - Features present offline but not on the server (anything in `FirstMatchComputer`, Unity-only maps, Unity-only settings) are hidden or disabled in the online lobby.
  - Features the server has but Unity does not render (formations option, templates/Army Groups, ships, `controlSites`) are acceptable gaps if they only appear in snapshots the player can ignore; each is named in the card that exposes the setting.
  - Result screen: online uses the server `report`/`result`; the offline stats object is not reused.
- Interpolation: the client renders between 10 Hz snapshots using `moving`, `facing` and position deltas; no extrapolation of combat.

## Races on the server

Verified: the TS server is not Human/Orc only. `races = ['human','orc','dwarf','elf','undead']` (`protocol.ts:10`); `isRace` gates `create`, `join`, `race`, `queue` (`validate.ts:25`, `42`, `39`, `49`); `Match.start(settings, races)` takes a per-seat race (`rooms.ts:220-222`, `match.ts:176`). Entity names for all five races exist (`protocol.ts:42-77`). `PlayerId`/`Faction` stays `'human' | 'orc'` as a seat label only (`protocol.ts:8`). Not verified by running: that every race behaves correctly end to end in `Match` (the repo has `tests/races.test.ts` and `tests/siege-races.test.ts`, which the Playtester should run once at the transport gate).

Server work implied by the Unity roster: **none required.** Constraints to accept: exactly two seats; seat label is `human`/`orc` independent of race, so a Unity team 0/1 maps to host-faction/other-faction by arrival, with `swap` available at rematch; naval content needs map `shattered-isles`, which Unity cannot play yet.

Optional server changes (Phaser `src/` is read-only for agents, so each needs your explicit approval). None blocks cards 1 to 7:

1. Add a protocol version field to `session` (or a `hello`), so a stale Unity build can be refused cleanly instead of failing on a new field.
2. Echo a client `seq` on `error` (and a new `ack`) so the UI can attach rejections to the order that caused them.
3. Let `queue` carry a map preference and expose queue settings (today fixed `ashford-original`, 12 min, cap 120, `rooms.ts:237`).
4. Config only, not code: add the Unity WebGL host to `ALLOWED_ORIGINS` (or serve the WebGL build from the same host) when it is hosted anywhere other than the Render origin.

## Local server for tests (no live site)

The server runs locally with no code change:

```
PORT=3100 ALLOWED_ORIGINS=http://localhost:4185 node --experimental-strip-types src/server/index.ts
```

(Windows PowerShell: set `$env:PORT`, `$env:ALLOWED_ORIGINS`, then the same `node` command.) It prints `Ash & Iron listening on port N` (`index.ts:165`); `PORT=0` picks a free port, which is how `tests/socket.test.ts:54-60` starts it, and `/healthz` returns `{"status":"ok"}`. The existing `npm run dev` also starts Vite, which Unity does not need. `npm start` needs a prior `npm run build`.

Recommendation: wrap this in `unity/Tools/serve-local.mjs` (spawns the server, prints the port, accepts `--save-file`, `--stop-after`) plus `unity/Tools/ws-peer.mjs` (a scripted second player built on `ws`, already a root dependency, for join/ready/command/leave scenarios). Both live under `unity/` and import nothing from `src/` except by spawning it. Guard: the Unity transport refuses any URL whose host is `ash-and-iron.onrender.com` unless a build flag `ALLOW_LIVE_SERVER` is set (the default dev URL is `ws://127.0.0.1:3100/socket`), so a test cannot hit the live site by accident.

## Sliced plan

Convention: PV card names are re-cuts of AI-167a..e. The coordinator allocates real IDs; the IDs below keep the AI-167 prefix so the backlog umbrella and the audit rows P-100..P-105 stay valid. One executing agent per card, one fixture run per card (test budget). Chains: Runtime for UI and transport, Simulation untouched. `FirstMatchRuntime.cs` and the scene have one writer at a time. Unity fixtures print `AI167_*` marker lines and are counted in the verifier like earlier cards. "Golden" = JSON transcripts recorded from the local TS server by `unity/Tools`, stored under `unity/Assets/AshAndIron/Editor/Wire/`.

| Card | Scope | Depends on | Gate (pass/fail) |
|---|---|---|---|
| **AI-167a0** Local harness and golden wire | `serve-local.mjs`, `ws-peer.mjs`, recorded goldens for create, join, race, settings, ready, start snapshot, error, resume, leave, rematch, queue. Document the protocol table above as the Unity DTO source. No Unity code. | none | Script starts a server on a free port, two scripted peers create/join/ready and receive a `snapshot` with `phase: playing`; goldens committed; `tests/socket.test.ts` still passes (run once). |
| **AI-167a1** Transport and DTOs | `IWireTransport` + vendored WebSocket wrapper, Newtonsoft DTOs for `session/room/error/queue-status/snapshot`, URL guard, saved-seat store (PlayerPrefs on WebGL, file on native). Editor/batch only. | a0 | Fixture parses every golden; unknown fields ignored; guard rejects the Render URL; compiles for WebGL and Android Player (build only, no run). |
| **AI-167a2** First end-to-end: connect, seat, see the other Ready | A debug IMGUI "Online test" panel and a batch-mode method: Unity creates a room on the local server, shows the code and both seats, the scripted peer joins and sets Ready, Unity shows the peer Ready and sends its own Ready, then both see `phase: playing`. Tick loop stays off; one snapshot is parsed and its tick shown. | a1 | Log lines `AI167_LOBBY` with code, own faction, peer `connected` and `ready`, and `AI167_SNAPSHOT tick>0` in Editor batch mode against the local server; one WebGL build served on localhost opens the socket and shows the same lines (origin allowed via `ALLOWED_ORIGINS`). |
| **AI-167a3** Lobby screen | Replace the debug panel: private Create / Join by code, invite code and link, five-race picker (reuse the AI-208 cards), opponent seat with race and Ready, host settings (map from TS ids Unity supports, minutes, starting resources) read-only for the guest, Ready / Cancel Ready, Ready reset display after race or settings change, Leave. Hide offline-only settings. | a2, AI-162 | Two-client scenario on the local server (Unity plus `ws-peer`): race change by peer clears both Ready; guest cannot edit settings and shows the server's error; each of the five races can be selected and appears in `room.players`; layout fits 420x740 and 412x915 with 48 px targets. |
| **AI-167b0** Online match seam | Split `FirstMatchRuntime` so presentation reads an `IMatchView` (entities, resources, pop, fog, effects, tick) that has a local-sim implementation and a server-snapshot implementation. No behavior change offline. | a2; writer slot on `FirstMatchRuntime.cs` | All existing fixture keys unchanged (run once), AI-009 pins byte-identical; one offline match plays as before. This is the riskiest card; give it high effort. |
| **AI-167b1** Render server snapshots | Snapshot to `IMatchView` adapter: kind and coordinate mapping, 10 Hz interpolation, fog string decode, own-versus-enemy by `faction`, unknown-kind placeholder. Read-only (no orders). Use `ws-peer` as the opponent with a scripted opening. | b0, a3 | Goldens drive fixture checks for the mapping and fog decode; a live local match shows both bases, own workers and resource/pop counters; frame time not worse than the offline view on the same machine; no exceptions for any kind in `protocol.ts:21-23` across five races. |
| **AI-167b2** Send commands | Map Unity orders to `command`, `group-command`, `global-train`: move, attack, gather, build, train, upgrade, rally, hero and unit ability, halt, cancel. Local legality hints only; server `error` shown as toast; coalesce and cap sends below the server bucket (20 burst, 12/s) and under 16 KB. | b1 | Every produced JSON passes `parseMessage` (a Node check imports `src/server/validate.ts` read-only); a live order changes the next snapshot; a deliberate bad order shows the server text; spam test of 40 orders in 1 s does not trigger code 1008. |
| **AI-167b3** Stale state and result | Tick-monotonic guard, `revision` use for cancel-training-run, resume-on-gap behavior, finished-match handling (full reveal), `report` to the result screen, forfeit by `leave` with confirmation. Add the delta subprotocol only if the measurement from b1 shows a need. | b2 | Scripted checks: an order for a unit that just died is rejected and the UI recovers; a stale queue revision is refused; result `winner/reason` and `report` shown for HQ, forfeit and time; (if delta enabled) forced base mismatch triggers reconnect and a full snapshot. |
| **AI-167c1** Reconnect and pause | Persist `{code, token, faction}`, `resume` on every open, 500 ms to 5 s backoff, pause on app background (Android lifecycle, WebGL visibility), paused banner using `reconnectSeconds`, session-replaced (4000) and `resetSession` handling. | b3 | Local: kill the Unity socket mid-match, it resumes and the snapshot continues; the peer sees `paused` and the countdown; expiry gives the peer the win; second Unity instance with the same token gets 4000. Android background behavior stays Blocked on AI-011 (emulated only). |
| **AI-167c2** Server restart recovery | Behavior when the server restarts with `MATCH_SAVE_FILE`: resume succeeds and the match continues; lobby loss shows a clear message. Extended reconnect (90 s) setting exposed. | c1 | Local server started with a save file, stopped with SIGTERM equivalent, restarted; client resumes the same seat and tick advances; a lobby-only room reports unavailable and returns to the menu. |
| **AI-167d1** Rematch | Two-sided rematch vote: first proposer sets map and swap, second accepts, `session` re-send on swap, snapshot caches reset, new match starts. | c1, AI-162 | Two clients: one proposes with map change and swap, the other sees the proposal and accepts; both land in a fresh match with swapped factions and the new map; a leave before acceptance clears votes. |
| **AI-167d2** Result and post-match polish | Result screen fed by server `report`, opponent name placeholders, return to lobby. | d1 | Report numbers equal the server's for the golden finished match; screen at both phone sizes. |
| **AI-167e1** Public queue | Find opponent / Cancel search using `queue` and `queue-status`; match start from the pairing; fixed server settings shown; the server dropping the queue on resume is handled. | b3, AI-107 | Two Unity clients (or one plus `ws-peer`) pair on the local server; cancel returns to idle with no match join; requeue works; each gets the right seat and race. |
| **AI-167e2** Practice while queued | Keep the offline solo save untouched while searching; switching to the online match suspends or ends practice with a confirmation; never join a match from a cancelled search. | e1 | The prior solo save is byte-identical after a queued online match; cancel then pair does not attach the cancelled peer. |
| **AI-167f** Device smoke | Android build connects, lobbies and plays a short match on a physical Pixel 3 against a local or staging server over wss. | e2, AI-011 | Blocked until AI-011 has a device; evidence must say emulator versus device. |

Dependencies in one line: a0 → a1 → a2 → (a3, b0) → b1 → b2 → b3 → c1 → (c2, d1 → d2, e1 → e2) → f.

Parallelism: a0 (Node tooling) and a1 (Unity transport) can run in parallel; b0 touches `FirstMatchRuntime.cs` and must not overlap any other Runtime writer. Do not interleave PvP cards with scene-wide visual work.

## Gates that apply to every card

- No outbound connection except to `127.0.0.1` or a configured local/staging host; the URL guard enforces this.
- Pure rules remain in `Simulation/`, unchanged by these cards (b0 aside, which must be proven neutral). First Land and AI-009 pins stay byte-identical.
- Purchases and entitlements never appear in the wire protocol; online features must not reference them.
- Build target evidence is explicit: Editor, WebGL on localhost, or Android emulator. Nothing here is physical-device evidence.

## Open decisions for the user

1. **May Claude add two small tool scripts under `unity/Tools/` (local server launcher and a scripted second player)?** Recommendation: yes; no `src/` or `package.json` change needed.
2. **Which Unity maps ship for PvP first?** Recommendation: `ashford-original` only (it is also what the public queue uses); `shattered-isles` waits for AI-163.
3. **Allow the optional server changes (protocol version, command `seq`/ack, queue map choice)?** Recommendation: version field only, later, after card b2; the rest can wait for playtest evidence.
4. **Where will the Unity WebGL build be hosted for PvP?** If anywhere other than the Render origin, the Render service needs `ALLOWED_ORIGINS` set (config change, no code). Recommendation: decide before card a3, test only on localhost until then.
5. **Vendor NativeWebSocket (MIT) pinned, or write our own jslib?** Recommendation: vendor pinned; fall back to our own if close codes are not exposed on WebGL.
6. **Adding the `com.unity.nuget.newtonsoft-json` package to `Packages/manifest.json`?** Recommendation: yes (official package; `JsonUtility` cannot read these shapes).
7. **Online and offline share the lobby UI?** Recommendation: yes; online uses the same race cards and hides settings the server does not support.
8. **Is 1v1 the only PvP mode for now?** Recommendation: yes; the server has two seats and a 100v100 PvP needs a server performance study that is out of scope.

## Open risks and unknowns (not verified)

- Coordinate scale between Unity cells and server pixels is not confirmed in this read; card b1 must pin it with a fixture (the TS tile is 32 px).
- Snapshot size and 10 Hz bandwidth on a mobile network at large unit counts is unmeasured; the delta subprotocol exists for it.
- Whether the Render free plan sleeps and delays the WebSocket upgrade is a deployment fact, not checked (no live access); local tests cannot show it.
- The five-race correctness of the TS `Match` was inferred from protocol and tests present, not run.
- `NativeWebSocket` WebGL close-code behavior and IL2CPP stripping are from memory of the library, not tested here.

### AI-214 / Game Architect
- Status: Done
- Completed: Read server (index, rooms, validate, match authority/view), shared protocol and delta, client network and endpoint, Unity state/package/platform facts, AI-160 audit and follow-up; wrote the transport plan, race answer, 15-card re-cut of AI-167a..e with gates, local-server recipe, and user decisions.
- Decisions and files changed: only `docs/team/ai-214-pvp-transport-plan.md`. Recommendation: Unity renders server state, no bit-identical sim, no server changes required for races, JSON over WebSocket with pinned vendored wrapper plus Newtonsoft.
- Validation and results: source reading only; no code run, no Unity build, no live-site connection, no server started.
- Remaining work or blockers: user answers to decisions 1-8; physical device evidence (AI-167f) blocked on AI-011.
- Recommended effort for next assignment: medium for AI-167a0 and AI-167a1; high for AI-167b0.
- Exact next action: coordinator adds the AI-167 sub-cards to `backlog.md`, then dispatches AI-167a0 (local harness and goldens) after the user answers decision 1.
