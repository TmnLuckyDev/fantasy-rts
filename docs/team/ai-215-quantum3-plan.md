# AI-215 · Photon Quantum 3 plan for 1v1 PvP

Owner: Game Architect. Docs only. No code edited, nothing committed, no account created, no SDK downloaded, no personal data sent anywhere. Read at branch `ai-004-first-unity-match`, HEAD `7109951`. AI-215 was allocated by the brief. The user decision of 2026-12-15 is the starting point: PvP is 1v1 first, and everything possible is prepared for Photon Quantum 3. Card names below (`Q-P1`, `Q-1`, ...) are local labels; the coordinator allocates real IDs.

## Recommendation

1. **Do the SDK-free prep cards now (section 3). They pay off on every route** (Quantum, the AI-214 TS-server route, or a plain lockstep relay), and none of them needs an account.
2. **Do not start the Quantum port of the full sim before a spike gate.** After the user has done the account actions (section 4), run one small spike (Q-1..Q-3): about 30 units, one resource, one build order, two clients on Photon Cloud, one WebGL and one Android emulator client, with rollback. Decide on measured results, not on the brochure.
3. **Do not delete the AI-214 plan.** It is the cheapest route to a playable online 1v1 and has no vendor cost. Its first cards (AI-167a0 local harness, a1 transport) are TS-route-only and should wait for the gate. Its lobby UI (a3), the `IMatchView` seam (b0) and the result screen are reusable by both routes and are the right thing to build first.
4. **My honest lean:** for a 1v1 RTS, predict/rollback is worth less than for an action game (orders are sparse, a 100 to 150 ms start delay is hidden by an acknowledge animation). The real decision is not "rollback or not", it is **"one rules engine or two"**. AI-214 means a TS server sim for online and the C# sim for offline, forever, and every hero, race and skirmish rule built twice. Quantum (or any lockstep) means one C# rules engine for both, at the price of a full rewrite into Quantum's ECS and of full-state-on-every-client (no server-enforced fog). Choose after the spike. If the spike is clean on WebGL and the developer-seat cost is acceptable, Quantum wins on long-term cost; if either fails, AI-214 ships first and the prep cards still leave lockstep open.

## 1. Fit: how our sim maps to Quantum

### Verified facts about our sim (read in this session)

Sources: `unity/Assets/AshAndIron/Simulation/` (about 7,900 lines in 32 files), `Runtime/FirstMatchRuntime.cs` (1,520 lines), `Editor/FirstMatchFixtureVerifier.cs`.

| Topic | Fact |
|---|---|
| Tick | `FirstMatchSimulation.Step(MatchState, think, strike, notice)` is one 20 Hz step (`FirstMatchSimulation.cs:520`). The runtime accumulates `Time.deltaTime` in 0.05 s steps (`FirstMatchRuntime.cs:13, 173-174`). The step is a function of state plus the optional `think` callback. |
| Numbers | Positions are integer **cells** (`MatchUnit.x,y`), HP, cooldowns, timers and costs are `int`. Combat reach is compared on squared integers (`FirstMatchCombat.cs:44-75`). `FirstMatchNav` is integer A* (1000 straight, 1414 diagonal). |
| Floating point in rules | One place: `FirstMatchCombat.Separation` returns `double` via `Math.Sqrt`, used by `AutoTarget` and `TowerTick` (`FirstMatchSimulation.cs:1004, 1025`) and by presentation (`FirstMatchCombatFx.cs:331`). Everything else greps clean of `float`, `Mathf`, `Time.`, `DateTime`, `Guid`. |
| Randomness | No RNG in `Simulation/` (grep for `Random`/`seed`: only a user-facing string). The sim has no seed to sync. |
| UnityEngine in Simulation | `using UnityEngine` in 8 files, and the only types seen are `Vector2Int` (Nav, Path, Terrain, Scout, Walls, Simulation, Ferry, Computer; Ferry and Computer not checked for other types). Trivial to remove. |
| Entity storage | `MatchState` is a class graph: `List<MatchUnit>` for units and buildings, string `kind` and string `order`, nested optional blocks (seats, settings, missiles, progression, deposits, fort, buildQueue, rally, heroes, ferry, abilities, corpses), saved with `JsonUtility` (`FirstMatchState.cs`). Lookups are `List.Find` by id (O(n)). |
| Iteration order | Units and buildings iterate in `List` order, which is deterministic. `Dictionary` and `HashSet` use is lookup/cache only in what I read (`HashSet` in `BuildQueue.Seen`; `Dictionary` in race tables, terrain caches, `FirstMatchPath.Fields`). The Economy class iterates `Dictionary.Values` (`FirstMatchEconomy.cs:128, 231`) but only its constants are referenced elsewhere (grep found no other use of the class). |
| Static mutable state | `FirstMatchPath.Fields`, `FirstMatchTerrain.Loaded` and per-map `fields/steps/buildSites` caches. They are caches of immutable map data, but they are static, so two sims in one process (client plus a replay checker) share them. |
| Commands | Applied directly, outside `Step`, by the runtime: `Issue`, `IssueGroup`, `TryBuild`, `TryRepair`, `TryDismiss`, `TryDemolish`, `CancelFoundation`, `FirstMatchTroops.Train`, plus research, hall upgrade, hero and ability calls. The player seat is hard-coded as `0` in `FirstMatchRuntime.cs` (lines 483-501, 655, 696-749, 1089). A command carries no tick; it takes effect between two `Step` calls whenever the UI thread runs. |
| Seats | The computer is always seat 1: `Step` calls `ThinkComputer` when `think` is null (`FirstMatchSimulation.cs:531`). HQ ids 1 and 7 are hard-coded for the outcome (`:576`). Fog is stored for seat 0 only (`humanVisibility`). |
| State hash | None at runtime. The fixture verifier hashes `JsonUtility.ToJson(state)` with SHA-256 per tick after stripping some blocks (`FirstMatchFixtureVerifier.cs:4857-4889`); this is how AI-009 pins work. |
| Save | `MatchSaveStore` writes the full JSON (file on native, PlayerPrefs on WebGL), with a previous-copy rollback. |

### Mapping table

| Our concept | Quantum 3 concept | Port effort |
|---|---|---|
| Fixed 20 Hz integer step | `SessionConfig` Simulation Rate (Update FPS) is configurable, so 20 Hz is possible. Systems run in `SystemsConfig` order. | Nearly 1:1 in spirit. Our single `Step` body must be split into ordered systems that reproduce the same phase order. |
| Integer cells, `int` HP and timers | Components may hold plain `int`; `FP` (fixed point) is needed only for non-integer math. | **Ports nearly 1:1.** We need FP almost nowhere, which removes the biggest port risk. Only `Separation` must become a squared-integer compare or an `FP` sqrt. |
| `MatchUnit` class with string kind/order | `.qtn` component structs; strings are not blittable. Kind and order become enums or asset refs; `QString<N>` exists but should be avoided. | **Rewrite.** All `kind == "..."`/`order == "..."` branching (hundreds of sites) becomes enum or `asset_ref` data-asset lookups. This is the largest mechanical cost. |
| `List<MatchUnit>` plus `Find(id)` | Entities are indices into sparse-set component storage; `EntityRef` for cross-frame refs; `Filter<...>` iteration. | **Rewrite.** Nested optional blocks (heroes, ferry, abilities, corpses) become components, globals or frame-heap lists. Per-seat arrays (`bank`, `used`, `reserved`) become a singleton component or `global`. |
| Race and unit tables (`FirstMatchRaces*`, `Progression`, stats) | Quantum data assets (`asset_ref`), created in the Unity editor, readable from the sim. | **Ports with a generator.** Plan a one-shot exporter from the C# tables to asset data (like the AI-138 export), checked by a table-equality fixture. |
| Map, terrain, nav grid, deposits, fog | Map asset plus a grid data asset. Quantum has a deterministic navmesh and **Flow Fields** are named in the docs as the recommended approach for grid RTS with shared destinations. | **Mostly rewrite of the access layer; the algorithms port.** Our A* and per-target flow caches become frame data or asset data. Cache `Dictionary`s must live in the frame heap or be rebuilt deterministically. |
| Orders: Gather, Build, Move, Attack, Advance, Defend, Raid, Explore, Board | One order component plus per-order systems. | Rewrite per order; the rule logic ports. |
| Computer opponent (`FirstMatchComputer`, 394 lines) | A system running for bot-seat entities (Quantum also has a bot library). | Needed for offline play, not for PvP. Port later. |
| Command list (Issue, Train, Build, ...) | **Input vs Commands.** `Input` is a per-tick struct, polled every tick, delta-compressed, should be kept tiny. `DeterministicCommand` subclasses carry arbitrary data, are fully reliable, and are sent only when something happens. | **Use Commands for every RTS order.** Input stays empty (or holds only a camera-agnostic heartbeat or nothing). One command class per order family, mirroring our `Issue/Train/Build/...` entry points. Quantum 3.1 packs several commands per frame and polls them per player and type; 3.0 allowed one command per player per tick, so use 3.1. Exact byte limit not stated in the docs read; selection of up to 1000 ids must be sent as a ranged or compressed list and checked with `FailedTooBig`. |
| `Time.deltaTime` accumulator | The Quantum runner owns the clock, prediction and rollback. | Replace. Runtime stops ticking the sim; it reads the predicted frame. |
| `MatchSaveStore` JSON save | Quantum serializes frames for snapshots, replays and late join. Mid-match save of a PvP match is a different feature (reconnect, not save slots). | **Offline save stays on our JSON path, or must be redone as a frame dump.** Reconnect and late join are Quantum features, so AI-092 style PvP saves are not needed. |
| Fixture pins (`AI-009`, 420 keys, SHA-256 of JSON per tick) | Quantum has its own checksum/desync tooling. Our pins are keyed to the C# `MatchState` JSON. | **Pins cannot carry over.** Keep the C# sim as the **reference oracle** for first-land and AI-009 (the product rule says those stay stable) and write a parity harness: same scripted orders into the C# sim and into a headless Quantum sim, compare a small per-tick summary (positions, hp, bank). Expect to explain every difference. |
| Presentation (`Runtime/`, IMGUI HUD, art) | Quantum view code reads the frame (`Unity can read the full simulation state`) and receives events. | The `IMatchView` seam from AI-214 card b0 is exactly the needed cut and is shared work. |

What ports nearly 1:1: every integer formula (costs, damage, armor, ranges, production ticks, progression, pace/speed steps), phase order, targeting and acquisition rules, build placement rules, the A* and step logic once its storage changes, and the data tables (via export).
What must be rewritten: entity storage and all state types, every string-keyed branch, every `List.Find`, nested optional blocks, caches, the fog store, the command entry points, the runtime tick loop, the save format for PvP, and the HQ-id/seat-0 hard-codes.

### Scale prototype interaction (AI-150 to AI-159)

- AI-150 chose a **single-threaded SoA integer core with no ECS** for 1,000 units, and a separate lab (`unity/ScaleLab/`). Quantum is an ECS with its own storage, heap and allocator. **The two cannot share a core.** If Quantum is chosen, the 1,000-unit scale core becomes a Quantum system set (still integer, still flow fields), and the lab remains useful as a rendering and budget reference (VAT, `RenderMeshInstanced`, flow-field cost) but not as shared simulation code. That reopens the AI-150 "no ECS" decision and AI-159 (skirmish on the scale core through an adapter). Record that explicitly in the decision, not as a side effect.
- Quantum's heap model removes managed allocation and GC from the sim (docs: "no C# heap memory at runtime"), which is the right direction for the lab's goals. The cost is that dynamic lists must be allocated and freed by hand.
- Rollback multiplies cost: a misprediction re-simulates every frame since the last verified frame. See section 2.

## 2. Honest comparison with the AI-214 TS-server route

Facts about Quantum below come from the Photon docs and pricing pages read through `doc.photonengine.com` and `ai.photonengine.com` on 2026-12-15. Several doc pages returned 404 for the URLs I guessed (replay/snapshots, matchmaking, frames), so those topics are marked unverified.

| Dimension | AI-214 (Unity renders the Node server) | Photon Quantum 3 |
|---|---|---|
| **Work** | 15 cards (AI-167a0..f). No new rules. Unity never simulates online. | Estimated about 40 to 45 cards (section 5), dominated by the sim port. Plus the spike. |
| **Rules engines to maintain** | Two forever: TS server (online) and C# (offline). Every new hero, race, skirmish rule, balance change and AI-160 parity row is done twice, and the audit already lists Unity deviations. | One C# rules engine for online and offline (Quantum has a local mode), but the existing `Simulation/` is retired or kept only as an oracle. |
| **Authority and cheat resistance** | Strong. The server is authoritative and sends **fog-filtered** snapshots, so a modified client cannot maphack (`rooms.ts`, `match.ts:2073-2116`). | Every client runs the full simulation, so full state sits in each client's memory: **maphack and fog-peeking are inherent**. Order validation happens in the deterministic sim on all clients, so illegal orders are rejected identically, but information hiding is not possible without extra work. Photon sells a server plugin SDK that can run the sim server-side to arbitrate, which adds cost and work; its details are unverified here. For a 1v1 friendly or casual game this may be acceptable; for ranked it is a risk. |
| **Latency feel** | Orders show after about one round trip plus up to 100 ms snapshot interval; no prediction; visuals interpolate 10 Hz snapshots. Phaser already plays this way. | Local prediction: your own orders react immediately on your screen; the opponent's orders arrive with input delay. Mispredictions roll back and can cause visible corrections of enemy units. |
| **Rollback at 1,000 units** | Not applicable. The cost is server CPU for the TS float sim and JSON snapshot size/bandwidth, both unmeasured at 1,000 units. | Each rollback replays N ticks of the whole sim, so cost is roughly (sim cost per tick) x (frames to resimulate) in one frame on the slowest client. With 20 Hz and 150 ms latency that is about 3 ticks per correction, steady state cost is one extra sim step plus snapshot copy per predicted frame. This is fine for a cheap 100-unit tick and **unproven for 1,000 units on a Pixel 3 or in WebGL**, where Quantum's own docs say WebGL is slower, the sim runs on the main thread, and debug libraries "can be extremely slow". Rollback is the first thing to measure at the spike. Quantum can run in lockstep mode (no prediction), which removes the rollback cost for an RTS at the price of input-delay latency. |
| **Platforms** | WebSocket works on all targets with a pinned wrapper (AI-214). | Docs list Windows, macOS, Android, iOS, WebGL ("with special considerations"), consoles. **Unity 6000.6 is in the fully supported list for SDK 3.1.0 (build 2313)**, which matches our editor 6000.6.5f1. |
| **WebGL** | Plain WebSocket; same as Phaser. | WebSockets over TCP only (no UDP in browsers), so head-of-line blocking on bad networks; tab inactivity stops the sim unless `runInBackground`; LTO bug needs `com.unity.sharp-zip-lib`; release libraries required; 3.0 look-up tables are Addressables, 3.1 has none; multithreading is experimental in Unity 6. The docs themselves recommend a downloadable build for competitive play. |
| **Mobile** | Light client: render and send JSON. | Full sim on the phone. Battery and thermal cost; CPU budget shared with rendering (our Pixel 3 budgets in AI-014/AI-019 were set for rendering plus our own sim, not for a Quantum frame heap plus rollback copies). |
| **Cost** | Render hosting only (existing). No per-CCU fee. | Pricing page (USD, read 2026-12-15): **20 CCU development only, free (hard cap); 100 CCU free for launch, one app, commercial use allowed; 200 CCU $8 per month; 500 CCU $125; 1,000 CCU $250; 2,000 CCU $500**; extra traffic $0.05/GB (EU/US). A 1v1 match is 2 CCU, so 100 CCU means 50 simultaneous matches. **Developer seat:** the pricing page says Quantum needs a single-user developer seat (Photon Gaming Circle) tied to one Photon account; Single is **$125 per month**, Starter $500 (2 seats), Pro $1,000 (5 seats), with a 1-month free trial on application. The intro page says Quantum is "free for development". These two statements conflict or at least need a read of the licence terms before any payment. **Open question, user action.** |
| **Risk of vendor lock-in** | Low. We own the server. | High. Quantum is closed-source libraries plus Photon's relay; our sim becomes Quantum-shaped; leaving later means another rewrite. Online authority for the Phase after PvP stays the question from the existing architecture rule (Node/`ws` server). |
| **Fits architecture rule "deterministic rules isolated from entitlements and presentation"** | Yes. | Yes if systems read only frame data; purchases stay in the Unity layer. |
| **Time to first playable online match** | Fastest (15 cards, no vendor wait). | Slowest (spike, then port). |

Business hypothesis flag (for game-marketing): the cost of Quantum is mostly the developer seat and the engineering port, not CCU; 100 free launch CCU is enough for a long playtest. The risk is building a vendor-shaped game before knowing whether anyone wants to play it online.

## 3. Prep work we can do now (no SDK, no account)

Each card is small, one executing agent, one fixture run, and helps Quantum, the AI-214 route, and a plain lockstep relay. "Already true" lists what the code already satisfies, so cards do not repeat it. IDs are local labels.

### Already true (verified)

- The sim has no RNG and no wall-clock or `DateTime` use inside `Simulation/`.
- All gameplay math is integer except one `Math.Sqrt` in `Separation`.
- Entity iteration is `List` order (stable); the sim does not iterate a `Dictionary` or `HashSet` to decide outcomes in the files I read (Economy class excluded; unused in rules).
- `Step` is a pure function of `MatchState` (plus the `think` callback), and the fixture verifier already runs scripted orders and SHA-256 hashes the state per tick.
- `UnityEngine` use in `Simulation/` is `Vector2Int` only (plus the two files I did not fully check).

### Not yet true

- A runtime **state hash** API and a **per-tick command log** (only the verifier hashes, only over JSON, and orders are applied ad hoc).
- Commands as **data** (struct with seat, tick and parameters). Today they are method calls with `team = 0` hard-coded.
- Orders applied **at a tick boundary** by the sim, not between ticks by the UI thread.
- Two human seats: seat 1 is always the computer, HQ ids 1 and 7 hard-coded, fog only for seat 0.
- Float removed from `Separation`; `UnityEngine` removed from `Simulation/`.
- Static map caches are process-wide statics.

### Cards

| Card | Scope | Owner | Depends on | Gate (pass/fail) |
|---|---|---|---|---|
| **Q-P1 Command as data** | Add a `MatchCommand` struct (seat, tick, kind enum, ids, x, y, target, extra) and `FirstMatchCommands.Apply(state, cmd)` that calls the existing `Issue/IssueGroup/TryBuild/Train/...` entry points. `Simulation/` only; the runtime is **not** changed in this card. | Game Coder | none | A fixture applies a scripted list of commands through `Apply` and gets the **same per-tick SHA-256** as the same script through the direct calls, for first-land and one five-race map. All AI-009 pins unchanged. |
| **Q-P2 State hash** | `MatchHash.Compute(state)`: a stable 64-bit hash over explicit fields, in fixed order, with no `JsonUtility` and no strings in the hash path other than kind codes. Expose it from `Simulation/`. Document the field list. | Game Coder | none | Hash is equal across two runs of the same script and **differs after changing a single hp**; hash of a loaded save equals hash before save; verifier prints `QHASH` lines for three scenarios. Existing SHA-256 pins untouched. |
| **Q-P3 Recorder and replayer** | `MatchRecorder` writes `(seed-less) setup + settings + list of (tick, MatchCommand)` to a small text file; `MatchReplayer` runs it headless through `Step` and emits `hash@tick` every N ticks. Orders are applied at the **start of tick N** by the replayer. | Game Coder | Q-P1, Q-P2 | Record one scripted 3,000-tick match, replay it in a **second process** (fresh domain) and a second run after `Application` reload: every `hash@tick` is byte-identical; one tampered command changes the hash from its tick on. This is the lockstep-readiness proof. |
| **Q-P4 Tick-boundary apply in the runtime** | In `FirstMatchRuntime`, UI orders go into a queue; `Tick()` drains the queue into `FirstMatchCommands.Apply` at the start of the tick, logs through the recorder, then calls `Step`. Exactly one writer for `FirstMatchRuntime.cs` and the scene. Behavior offline unchanged (orders apply on the next tick, at most 50 ms later). | Game Coder (high effort) | Q-P3 | Offline match plays as before; verifier keys unchanged (run once); a live-recorded match replays to the same hashes; the one-tick order delay is noted in the report and judged by the gameplay expert (AI-021) as imperceptible, or the card reverts. |
| **Q-P5 Seats and no-computer mode** | `MatchSetup` option `computerSeat1 = false`; `Step` takes no `ThinkComputer` call for a human seat 1; the HQ ids for the outcome come from state, not literals 1 and 7; per-seat fog arrays (`humanVisibility` becomes per team, old field kept as seat-0 alias). | Game Coder | Q-P1 | AI-009 pins byte-identical; a two-seat script with commands from both seats runs and hashes equal across two replays; seat 1 never receives computer orders in a counter-check. |
| **Q-P6 Remove floats and UnityEngine from the sim** | Replace `Separation`'s double with an integer compare or a pure `int` sqrt helper used by `AutoTarget` and `TowerTick`; replace `Vector2Int` in `Simulation/` with a tiny own `Cell` struct (or `ValueTuple`). | Game Coder | none | `grep` shows no `using UnityEngine` and no `float`/`double` in `Simulation/`; all AI-009 pins and the 420 fixture keys unchanged; if a pin must change because of rounding at the exact reach boundary, the card **stops and reports** instead of re-pinning. |
| **Q-P7 Cache isolation** | Move `FirstMatchPath.Fields`, `FirstMatchTerrain.Loaded` and per-map caches under a `SimContext` owned by one state, or mark them clearly immutable-by-map-id and thread-safe. No behavior change. | Game Coder | none | Two `MatchState`s of different maps stepped alternately in one process give the same hashes as stepped separately. |
| **Q-P8 Determinism audit and lint** | A script (Editor or Node under `unity/Tools/`) failing the build on `System.Random`, `UnityEngine.Random`, `Time.`, `DateTime`, `float`/`double`, `Dictionary`/`HashSet` **iteration** (`foreach` over them) and `Guid` in `Simulation/`. Documents the allowed exceptions. | Game Coder (Sonnet) | Q-P6 | Lint passes on `Simulation/`; a planted violation in a scratch copy fails it. |
| **Q-P9 Data export for tables** | Exporter writing race, unit, building and upgrade tables (stats, costs, ticks) to a neutral JSON, with a table-equality fixture. Reusable for Quantum assets or for the TS-route parity checks. | Game Coder | none | Round trip: export, import into a throwaway struct, compare to the C# tables for all five races; fixture green. |
| **Q-P10 View seam** | The AI-214 card b0 (`IMatchView`). Do **not** duplicate; schedule it as the shared dependency of both routes. | Game Coder (high) | Q-P4 | As in AI-214. |
| **Q-P11 Quantum parity harness spec** | Docs only: the per-tick summary (unit count, sum hp, bank, positions of the first 20 units) and scripted scenarios used later to compare the C# oracle with the Quantum port. | Game Architect | Q-P3 | Scenarios and summary fields listed, with first-land and one five-race map as required. |

Order: Q-P2 and Q-P6 and Q-P7 can run in parallel with Q-P1 (different files). Q-P3 follows P1 and P2. Q-P4 is the only one touching `FirstMatchRuntime.cs` and must not overlap other Runtime writers. Q-P5 follows P1.

Test budget: one fixture run per card.

## 4. Exact user actions (in order, ask once)

Nothing below has been done; the agent has not contacted Photon. Items needing money are flagged.

1. **Create a free Photon account** at the Photon dashboard (use a normal email you control). Do not share the password with agents.
2. **Check the licence terms first.** On the pricing page, the Quantum row says a developer seat (Photon Gaming Circle) is required and "single-user, tied to one Photon account". The Single seat is **$125 per month**. The Quantum intro says "free for development". **Before paying anything**, read the Gaming Circle page and the Quantum licence/EULA, and if still unclear, apply for the **1-month free trial** that the pricing page lists, or ask Photon support. Report back which: (a) no seat needed to download and develop, (b) trial seat, (c) paid seat. This also decides whether the spike is allowed to start.
3. **Create a Quantum application in the dashboard** and copy the **Quantum 3 AppId**. Pick the **20 CCU, development only** plan (free, hard cap). Keep the AppId private: it goes into a local, git-ignored asset, never into the repository or a chat. Tell the coordinator the AppId is created, not the value.
4. **Download Quantum SDK 3.1.0 (build 2313, released 2026-11-16)** as a **Unitypackage** (the UPM tarball cannot yet toggle the debug DLL). It supports our Unity 6000.6.5f1 fully. Place it in a **new empty folder outside the repository** (for example `C:\projects\_sdk\quantum-3.1.0-b2313\`), do not run any installer. Also save the "What's New in 3.1" and "3.1 Migration Guide" pages as PDF into the same folder. Confirm the downloaded file's version and size with the coordinator, who records them in the report. (If the package page lists a newer 3.1.x by then, take the newest stable and say so.)
5. **Decide the region** for the Photon app (Europe is the default and the cheapest traffic tier: $0.05/GB for EU/US).
6. **Optional, only after the spike gate passes:** Start the 1-month trial or buy the Single seat, and add the Quantum **100 CCU free-for-launch** app for the real playtest build.

Agents then import the SDK into a **separate Unity project** `unity/QuantumSpike/` (not the main project), so the main project, Render deployment and CI are not touched.

## 5. Cards after the SDK arrives (all On Hold: user action)

All of these are **On Hold: user action** (steps 1 to 4 above). Estimates are order-of-magnitude, to be re-cut after the spike.

| Card | Scope | Gate |
|---|---|---|
| Q-1 Spike project | `unity/QuantumSpike/`, import SDK 3.1.0, empty sim, two local clients on the Photon dev app. | Both clients join a room and tick; checksum clean for 5 minutes. |
| Q-2 Spike sim slice | About 30 units, one resource, move, gather, attack, one build order as `.qtn` components and systems, orders as `DeterministicCommand`s. | The same recorded command script (Q-P3) gives the same summary in the C# oracle and in Quantum within the documented tolerance. |
| Q-3 Spike gate | WebGL build and Android emulator build on Photon Cloud; rollback measured at 30, 200, 1,000 units; frame heap size; sim ms per tick. | Numbers recorded; Pixel 3 evidence stays Blocked on AI-011. Decision: go, lockstep-only, or stop. |
| Q-4..Q-6 Data and map | Table export to assets (race, unit, building, upgrade), map and grid assets, deposits. | Table-equality fixtures, five races. |
| Q-7..Q-10 Core rules | World init, economy and construction, production and queues, movement, flow field and blocking. | Oracle parity scenarios. |
| Q-11..Q-13 Combat | Targeting, melee, ranged and missiles, towers, walls, siege. | Oracle parity scenarios. |
| Q-14..Q-18 Content | Heroes, abilities, ferry, corpses, progression and upgrades, per race. | Oracle parity scenarios per race. |
| Q-19..Q-20 Fog | Per-seat visibility as a system; view-side filtering only (inherent limit noted). | Both seats see only their own fog in the UI. |
| Q-21..Q-22 Commands | Full command set, validation, error feedback to the UI. | Every offline order type works online; bad order rejected on all clients. |
| Q-23..Q-26 Presentation | Quantum-fed `IMatchView`, HUD, FX events, interpolation of predicted frames. | Visual A/B on the same scene as offline; frame time budget. |
| Q-27..Q-29 Session | Room create and join, quick match, lobby (reuse AI-167a3 UI), reconnect, result screen. | Two-client scenario matrix. |
| Q-30..Q-32 Performance | 100 vs 100, then 1,000 units; rollback tuning (lockstep fallback); thread settings. | Budgets recorded in MAALEPLAN; Pixel 3 evidence needs AI-011. |
| Q-33..Q-34 Offline on Quantum | Local mode for solo; computer system; save and resume decision. | Decision on retiring or keeping the C# sim; AI-009 oracle remains. |
| Q-35..Q-37 Platforms | WebGL release build, Android build, LTO and zip-lib fixes, `runInBackground`. | Builds start and join a room (emulator, not device). |
| Q-38 Review and gates | Gameplay-feel (AI-021) and visual (AI-020) gates on the same frozen candidate. | Blockers with owner and retest recorded. |

About 38 cards plus the 11 prep cards, against 15 cards for AI-214. These are estimates, not measurements.

## Open decisions for the user

1. Approve starting prep cards Q-P1..Q-P9 (recommended: yes; no vendor involvement).
2. Hold AI-167a0/a1 (TS-route-only) until the spike gate (recommended: hold; lobby UI a3 and view seam b0 are shared and go ahead).
3. Do the account steps in section 4, answering the developer-seat question before any payment.
4. Accept the maphack limit if Quantum is chosen, or require server-side arbitration (extra work and cost).

## Not verified

- Whether the SDK download or development needs a paid seat (pages conflict).
- Quantum command byte limits, snapshot size, rollback cost at 1,000 units, WebGL frame cost, and Quantum matchmaking and reconnect behavior (doc pages for these returned 404 in this session).
- That a Quantum-ported sim reproduces our fixture behavior (nothing was built or run).
- Whether 20 Hz is acceptable to Quantum's input pipeline in practice.
- No Unity build, test or fixture was executed in this assignment.

### AI-215 / Game Architect
- Status: Done
- Completed: Read Unity `Simulation/` structure, command entry points, tick loop, save and fixture hashing; read AI-214, AI-150; read the Quantum 3 intro, input, commands, DSL, systems, navigation, WebGL, config and Photon pricing pages; wrote fit, comparison, 11 prep cards with gates, user action list and the on-hold card list.
- Decisions and files changed: only `docs/team/ai-215-quantum3-plan.md`. Recommendation: start the SDK-free prep cards, hold the full port behind a spike gate, keep AI-214 as fallback and share the view seam and lobby UI.
- Validation and results: source and web-doc reading only; no code run, no Unity build, no account, no SDK download.
- Remaining work or blockers: user actions in section 4; developer-seat terms unclear; Pixel 3 evidence blocked on AI-011.
- Recommended effort for next assignment: medium for Q-P1, Q-P2, Q-P6, Q-P7, Q-P9; high for Q-P4 (runtime writer) and Q-3 (spike gate).
- Exact next action: coordinator adds Q-P1..Q-P9 to the backlog and dispatches Q-P1 (command as data) and Q-P2 (state hash) in parallel; asks the user once for the section 4 actions.

### AI-217 checkpoint (2026-12-15, Q-P2 state hash)

- Status: done on branch `ai-217-state-hash` (worktree `.tmp/lobby-unity-20261213`); API `AshAndIron.Game.Rules.MatchHash.Compute(MatchState) -> ulong`, file `unity/Assets/AshAndIron/Simulation/MatchHash.cs`.
- Algorithm: FNV-1a 64 over little-endian int32 values, fixed order, no JsonUtility, no reflection. A string enters as `MatchHash.Code(text)` (FNV-1a 32 over its UTF-16 chars; null and empty are 0), so no table needs maintaining. Lists are length-prefixed; a null section hashes as -1 (or empty).
- Field list, in order: state (revision, tick, nextId, bank[6], used[2], reserved[2], humanVisibility[], outcome, outcomeReason); units and buildings (id team hp x y targetX targetY cargo cargoType work cooldown movement queued resource hero kind order); stats; seats (version, both races, difficulty); settings (version, mode, map, randomStarts, populationCap, starting, minutes, sites, stock, workers, progression); missiles; progression (hall, hallLeft, hallTotal, research, jobs); deposits (keys, taken); fort (levels, jobs); buildQueue; rally; heroes (xp, recover, ready, cry); ferry (cargo units, ship ids); abilities (timers, fortress); corpses (list, summoned). Not hashed: `selected`, `walking`, `retaliationTarget`, `harvestSite` (presentation or transient, never serialized).
- Gate: `state_hash=1` in the success marker; two runs of three scripts hash equal every 1000 ticks (`AI217_QHASH` lines); one hp +1 changes the hash and restoring it restores the hash; presentation fields do not change it; a state loaded through `MatchSaveStore` hashes like the saved one.
- Exact next action: Q-P3 (recorder and replayer) uses `MatchHash.Compute` for `hash@tick`.

## AI-219 checkpoint (2026-12-15): Q-P6 and Q-P7 determinism note

- Q-P6: `Simulation/` has no `using UnityEngine`, no `float`/`double`. `FirstMatchCombat.Separation` (Math.Sqrt) is replaced by `Dist2` + `CompareSeparation`, an exact integer compare of `32*sqrt(d1)-r1` vs `32*sqrt(d2)-r2` (squares only after signs are known; all longs). `AutoTarget`, `TowerTick` and the combat FX use it. Fixture `sim_portable` checks it against the old double order for 6 kinds x d2 0..90 pairs; all AI-009 pins unchanged.
- `Vector2Int` is now `Rules.Cell` (same members, text and hash). Runtime converts to `Vector2` at the one render call; the Editor verifier aliases `Vector2Int` to `Cell`.
- Engine seams left Simulation: map text comes through `FirstMatchMaps.TextSource` (installed by `Runtime/FirstMatchMapSource.cs`, and by an `[InitializeOnLoad]` Editor hook for batch runs); `NavGrid` JSON moved to `Runtime/NavGridJson`. A Quantum port must install its own `TextSource` or replace map loading with assets.
- Q-P7: no per-match cache move was needed. Static caches are `FirstMatchPath.Fields` (pure by goal on the fixed board), `FirstMatchMaps.Loaded` (pure by map id), `MapTerrain` memos (pure functions of the map, scratch `route` buffer), `firstLandGrid` (built once, copied from). Wall views are already per `MatchState`. Fields and Loaded are now behind locks; MapTerrain memos are not thread-safe (rules run on one thread). Fixture: three maps stepped alternately equal each run alone (JSON equal at tick 900).
- Remaining static mutable state to know for Q-P8/Q-3: `Scratch` list in FirstMatchWalls (transient), `FirstMatchRaces` tables (filled once in static init), `Dictionary` iteration is unchecked here.

### AI-220 checkpoint (2026-12-15, Q-P9 table export)

- Source of truth stays the C# tables; `FirstMatchTableExport.Export` (Editor, batch: `-executeMethod FirstMatchTableExport.Export`) writes `unity/Assets/AshAndIron/Data/rules-export.json` (UTF-8 no BOM, `\n`, stable key order, integers and ids only, 3158 leaf values, sha16 b9a10a1f19435818 of the file). The fixture `VerifyTableExport` (key `table_export=1`, pin `AI220_TABLES count=3158 sha=...`) re-reads the file and compares every leaf, in order, with a second build of the live tables, and cross-checks kinds, kindByRole (5 races), research and ability cooldowns against the public accessors.
- Sections: `roles`, `resources`, `mapTiles` (enum name lists, index = id), `economy` consts, `races/<id>/{faction,index,kindByRole[]}`, `kinds/<kind>` (role, producer role or -1, hp, damage, armor, baseRange, radius, cooldownTicks, sight, gold, wood, stone, ticks, foundationHp, buildRadius, pace, population, hallTier), `abilities/<kind>` (id, name, lasts, cooldown, duration, radius, bonus), `research/<line>` (per level gold, wood, stone, ticks with and without tiers, hall level needed; incl. fortress), `hall/level2..3` (cost, ticks, required roles; read by reflection from private tables), `heroes` (constants and level thresholds), `maps/<id>` (First Land passable grid; the five file maps with name, checksum, size, bases, tile digit rows, deposits [res,x,y]*, sources [res,tile,perHalf,stock,workers]*).
- Not covered: ability `Effect` delegates and the `lasts` rule bodies (code; Quantum maps `id`/`lasts` to its own system), Computer/AI tuning tables, difficulty and settings tables, hero skill logic, Ferry/Wall rules beyond their kind rows, visibility/combat formulas (code, not tables).
- Quantum consumption: a Quantum-side editor script (or a small Node tool under `unity/Tools/`) reads the JSON and creates one asset per kind (`UnitSpec`/`BuildingSpec`, indexed by `role`/`kinds` order), one `RaceSpec` per race from `kindByRole`, `ResearchSpec`, `AbilitySpec` and a `MapSpec` per map (tiles as byte rows). Re-run the export after any table change; the fixture fails if the committed file drifts from the live tables. Ticks are 20 Hz integers, so the assets need no float conversion.

### AI-221 checkpoint (2026-12-15, Q-P3 recorder and replayer)

- Status: done on branch `ai-221-replay` (worktree `.tmp/computer-unity-20261213`, from 484183b); not pushed, no Web build.
- Code: `Simulation/MatchReplay.cs` (`MatchRecorder`, `MatchReplayer.Run`; namespace `AshAndIron.Game.Rules`, no UnityEngine), `Editor/MatchReplayBatch.cs` (scripted match plus the batch entry points `Record` and `Replay`), `Editor/FirstMatchFixtureVerifier.Replay.cs` (`VerifyReplay`, one call in `RaceCardKeys`, key `replay=1`).
- File format (LF, invariant culture, no seed): `AIREPLAY 1`, `setup <player|-> <opponent|-> <difficulty|->`, `settings <map> <popCap> <gold,wood,stone> <stock> <workers> <progression 0|1>`, `ticks N`, `every N`, then `cmd <tick> <seat> <kind> <ids,|-> <x> <y> <x2> <y2> <target> <extra to end of line>`. Only the settings NewMatch resolves are stored. Commands must be in nondecreasing tick order; the replayer applies tick N's commands before the Step that leaves tick N, never calls the computer think, and prints `<tick>:<hash x16>` every N ticks plus `final:<tick>:<hash>`.
- Script: Human vs Orc on twinmere-basin, progression on, 30000 each; 428 commands (46 accepted, 382 rejected retries), 3,000 ticks. Accepted: Research (x4), UpgradeHall (2), HeroCast (2, seat 0 hero and seat 1 start hero), Build (7), Train (16), RallySet, ScoutTrain, Explore, Board (2 footmen on a Transport) and Unload. AbilityCast and the ship2 Warship were rejected (no ability / population).
- Gate: second process (separate batchmode launch, `MatchReplayBatch.Replay`, reads only the file) wrote 31 hash lines byte-identical to the recording process (SHA-256 B3DC5C3D...DD21DEE6, final `3000:80e48f863b66e609`). In the fixture: replay equals live, a second replay is identical, removing the first accepted command at tick 1770 leaves checkpoints up to 1700 equal and changes 1800 and the final hash.
- Pin: `AI221_REPLAY commands=428 accepted=46 rejected=382 hashes=31 bytes=16070 chain=e6cc82d19309afde final=final:3000:80e48f863b66e609 tamper_tick=1770 first_diff=1800`. Pin diff against `.tmp/pins-current.txt`: only this line added; fixture marker printed with `state_hash=1 replay=1`.
- Findings for later cards: seat 1 cannot build (TryBuild and PlacementError are seat-0 only: fog is seat 0's and the notice says "Only the Human side can build here"), so seat 1 only trains, researches, casts and gathers until Q-P5; "Application reload" (editor domain reload) was not run, only a fresh process.
- Exact next action: Q-P4 (tick-boundary queue in `FirstMatchRuntime`) can log through `MatchRecorder`; Q-P5 should lift the seat-0-only build and fog limit so a seat-1 build and ferry can be added to the script.

### AI-222 checkpoint (2026-12-15, Q-P5 seats and no-computer mode)

- Status: done on branch `ai-222-two-seats` (worktree `.tmp/lobby-unity-20261213`, commit 8621e10 on 8d8c7c5); not pushed, no Web build. Fixture marker printed with `state_hash=1 sim_portable=1 table_export=1 replay=1 two_seats=1`; pin diff against `.tmp/pins-current.txt`: only the new `AI222_TWO_SEATS` line added, no existing pin changed.
- API: `MatchSetup.computerSeat1` (default true; false = seat 1 is a second human; `NewMatch` then calls `FirstMatchTwoSeats.Enable`). New serialized block `MatchState.twoSeats` (`MatchTwoSeats`: version, humanSeat1, fog1), last member of the JSON; `humanVisibility` stays the seat-0 fog. `FirstMatchTwoSeats.Human1/HumanSeat/FogOf`, `FirstMatchTerrain.Fog(s, team, x, y)`, `FirstMatchSimulation.PlacementError(s, team, kind, x, y)` (old overload = seat 0), `HeadquartersAlive(s, team)`.
- Seat-0-only rules found and lifted (all gated on the mode, so the computer-seat mode is unchanged and seat 1 is still refused by command there): (1) `TryBuild` team check (`BuildTeam`) and the notice race; (2) `PlacementError` read seat 0's fog and `e.team != PlayerTeam` hiding; (3) `TryBuildWallLine` team check, `Preview` placement and notice race; (4) `TeamSees` and `TeamSeesCell` (counterattack, attack targets, occupancy) read the seat's own fog for a human seat 1; (5) `FirstMatchScout.Tick`/`Pick` (Explore was `Idle` for any non-seat-0 team and read fog 0); (6) `FirstMatchDeposits.Choose` (alternative deposits must be explored by the seat); (7) `CallDefenders` computer-only Blade filter; (8) outcome used `Find(s,1)`/`Find(s,7)`, now a living Headquarters unit per team; (9) `Step` thinks only when seat 1 is not human. Left on purpose: notices (`notice?.Invoke` for team 0) are local presentation, `Deposits.Inspect` is the seat-0 HUD hook, `BuildAtCheckpoint` is the seat-0 HUD path, computer-only code (`ThinkComputer`, `FirstMatchComputer`).
- Hash and JSON gating: `MatchHash` adds version, humanSeat1 and fog1 only when seat 1 is human, so every AI217_QHASH pin is unchanged. The new JSON block would change JSON-hash pins, so those hash the pre-AI-222 bytes: `AI216` per-tick SHA strips `Ai222DefaultTwoSeats` (like the other optional blocks) and `StripMissiles` strips it; four fixtures that asserted the JSON tail now expect the new default block last.
- Replay: header `setup <p> <o> <d> nocomputer` (absent = old files byte-identical); `MatchReplayBatch.Script(noComputer)`, `Record -replayNoComputer 1`. In no-computer mode seat 1 plays the whole AI-221 script: farms, barracks, smithy, range, tower, harbor, ship, research, hall 3, hero, two Blades walked to the shore, Board and Unload, hero cast. Pin: `AI222_TWO_SEATS commands=329 accepted=61 rejected=268 hashes=31 bytes=13063 chain=b16a1178ccf2077b final=final:3000:6162aa1bc8874472 seat1_accepted=11111 fog=7063/3549 idle_thinks=0`.
- Checks in `two_seats=1`: script accepted for seat 1, replay equals live and a second replay is identical; separate fog arrays; counter-check (1,200 ticks without commands: think delegate never called, null think skipped, seat 1 untouched; the default mode acts as a contrast); mirrored Barracks and wall line cost the same and each seat is `unexplored` on the other's ground; Scout of seat 1 explores only fog1; renumbered HQs keep the match running and end it when they die; old save without the block loads as computer mode; a no-computer save loads, hashes equal and continues like the straight run.
- Open: the Runtime (`FirstMatchRuntime.cs`, AI-223) still calls `Step` and the HUD for seat 0 only; seat-1 notices are not emitted; `FirstMatchComputer` still refers to `PlayerTeam` constants (unused in the mode); no second-process replay of the no-computer file was run (in-process twice only).
- Exact next action: Q-P4 (tick-boundary queue in `FirstMatchRuntime`) can feed both seats through `FirstMatchCommands.Apply`; merge `ai-222-two-seats` after AI-223.

### AI-223 checkpoint (2026-12-15, Q-P4 tick-boundary command queue in the Runtime)

- Status: code done on branch `ai-223-command-queue` (worktree `.tmp/computer-unity-20261213`, commit 4fbbe20 on 8d8c7c5, not pushed). Fixture marker green with the new key `command_queue=1`; pin diff against `.tmp/pins-current.txt`: only the new `AI223_QUEUE commands=36 accepted=19 rejected=17 callbacks=30 flushed=2 hashes=22 chain=d6a69ceb7aea0ee4 final=final:420:4b5e8145db0e6d59`. Web build (`FirstMatchWebBuild.BuildWeb`, AI018_WEBGL_BUILD_SUCCEEDED bytes=7984960, source 4fbbe20, Web.wasm.gz SHA-256 7d21d6caf76005ab5d399e31f767364375d345b4de07a611317cdbe10bc1a8c0, staged in the worktree `unity/Builds/Web`): `check-web.mjs --mobile` on port 4231 PASS (Pixel 7 emulation, 16351 ms); server stopped.
- New `Runtime/FirstMatchCommandQueue.cs`: `FirstMatchCommandQueue` (single writer: `Submit` / `SubmitBatch` stamp `LocalSeat` (= 0 today), `Drain(state)` applies in push order through `FirstMatchCommands.Apply` at `state.tick`, records to an optional `MatchRecorder`, then runs the UI callback with `CommandResult` {text, reason, bank and building count just before}) and `FirstMatchOrders` (the command factories and `Plan`, the Execute rule: group = one `IssueGroup`, Attack/Stop per unit). A callback may submit a follow-up; it applies in the same drain, before `Step`.
- Runtime: `Tick()` drains first, then `Step`. `Save()` drains first (and defers its own write to the end of a drain), so a queued order is never lost to a save and the queue is always empty in the saved state; a new match or a load calls `queue.Clear()`. `placeBusy` ignores a second CONFIRM while the first build is still queued. Debug flag: PlayerPrefs `ai.recordSession`=1 records a new match through `MatchRecorder` and writes `session-replay.txt` beside the save on each save (a loaded match is not recorded).
- Order paths converted (all through the queue): HUD and right-click Move/Attack/Gather/Stop/Explore/Repair/Board/Unload/Return (`Issue`, `Order`, `ExecutePointer`, `ArmedTap`), group Move and Retreat, group Gather, Build, wall line, queue-mode Build + QueueBuild (`FirstMatchPlacement.QueueSiteVia`), Resume (IssueGroup Build), Cancel foundation, Dismiss, Demolish, Train, Cancel newest, Hall upgrade, Research, Fortress, Upgrade one/all, Rally set/clear, Hero cast, unit Ability cast. Left direct (not orders): selection, camera, placement ghost, arm state, density fixture driver (`FirstMatchDensityFixture.Drive`, a measurement tool), and the read-only previews. `FirstMatchCommandCard.Execute`, `FirstMatchPlacement.QueueSite/GatherGroup/Resume` and `FirstMatchSheet.ConfirmHall/StartResearch` stay as direct helpers for the older fixtures only; the Runtime no longer calls them.
- Behavior difference: the notice, marker and toast of an order now appear when the next tick starts (at most 50 ms later; the Save follows it). An armed command disarms in the accepted callback, so a rejection keeps it armed as before. Hero and Fortress taps now stop at a failed `SelectGate` (before, a failed gate fell through to a "cast." notice).
- Fixture `command_queue=1` (`Editor/FirstMatchFixtureVerifier.Queue.cs`): 420-tick Elf vs Undead skirmish with the computer seat on; orders submitted between ticks through `FirstMatchOrders` / `QueueSiteVia` and `Ai216Script`, a mid-tick flush (the Save path), nested QueueBuild; the recorded file replays through `MatchReplayer` to the same hash at every 20 ticks; submitted = applied = recorded (none lost or doubled); every row carries seat 0; `Clear` empties the queue. `InputProbe` (the reflection harness of the old Runtime fixtures) now drains the queue after each call, which is the "next tick start"; ten source-text assertions were updated to the new wiring text (same intent), and the TryBuild single-call-site count now counts `MatchCommandKind.Build,`.
- Open: the one-tick order delay still needs the AI-021 gameplay judgment (card gate); the Runtime still steps and renders seat 0 only (AI-222's second human seat is not wired to the HUD); a debug recording written at a tick that had a pre-Step command at the final tick omits that command (the replayer stops before it).
- Exact next action: merge `ai-222-two-seats` and `ai-223-command-queue` (conflict risk: `FirstMatchCommands.cs` untouched here), then a game-playtester replay of the web build for the one-tick delay.

### AI-224 checkpoint (2026-12-15, Q-2 spike sim slice)

- Status: done, committed `312f136` on branch `ai-224-spike-slice` (worktree `.tmp/quantum-spike-20261215`, from fa76313); not pushed. Files only under `unity/QuantumSpike/` (no SDK, no AppId; AppId grep of the commit: 0 hits).
- Sim at 20 Hz: `SpikeSetup.ConfigureSim` sets the git-ignored `SessionConfig.asset` (`UpdateFPS 20`, `RollbackWindow 20`, `ChecksumInterval 20`, `InputDelayMax 20`; marker `SPIKE_SIM_CONFIG updateFps=20 ...`). The cloud run counted 2419 verified frames in 120 s.
- Code (`Assets/Spike/Simulation/`, own `asmref` to `Quantum.Simulation`): `Slice.qtn` (component `SliceUnit` for units and structures, global bank/tick/ids), `SliceSim.cs` (integer port of the oracle for first-land: Move, Attack, Gather gold, Build Barracks, BFS routing with direct-step preference, passage queue, exact `CompareSeparation`), `SliceSystem.cs` (commands of player 0 then 1, then the step), `SliceCommand.cs` (`DeterministicCommand`: Move, Attack, Gather, Stop, Build, Spawn; the seat is the sender's player index). FP is used only for `SliceUnit.Pos` (view lerp over one stride); rules are integers exactly as the oracle. Registration files `CommandSetup.User.cs` and `SystemSetup.User.cs` are tracked (gitignore negation); the rest of `QuantumUser` is not.
- Rules import: `node unity/QuantumSpike/Tools/import-rules.mjs` reads `rules-export.json` (hall/worker/blade/barracks rows of Human and Orc, First Land grid) and `Parity/slice-extras.txt`, writes `SliceTables.g.cs` (integers, static readonly, rules sha256/16 `0c01cb28742384b3`; `--check` detects drift). Not in the export, copied as code constants with their oracle source named in the file: gather work 42 ticks, load 25, passage wait 20, drop-off reach d2 <= 4.
- Map: First Land 36x26 grid as string rows in the generated table (deposits at (2,9) and (33,9) are closed cells, as in the oracle).
- Parity (script `Parity/slice-script.txt`, AI-221 format, first-land, Human vs Orc, 1,200 ticks, 30 units, 21 commands: 16 accepted and 5 rejected on both sides): oracle = `Tools/OracleRunner` (dotnet, links `unity/Assets/AshAndIron/Simulation/*.cs` read-only; Step with a no-op computer think because the slice has no computer player), Quantum = `SliceParity.Run` (batchmode, `FrameEmulator`, real `SliceSystem` and `SliceCommand`, no cloud). Compare `Tools/compare-summary.mjs --defend-as-idle`, summary every 10 ticks (120 blocks):

| Item | Oracle | Quantum | Result |
|---|---|---|---|
| units alive team 0 / team 1 at tick 1200 | 16 / 13 | 16 / 13 | equal in all 120 blocks |
| gold banked team 0 / team 1 | 3605 / 580 | 3605 / 580 | equal, tolerance 0 |
| wood/stone after Barracks | 20/15 | 20/15 | equal |
| buildings (Barracks id 31, hp 550, Ready, work 140) | 1 | 1 | equal |
| every unit position, hp, order, cargo | | | max difference 0 cells, 0 hp |
| accepted/rejected commands | 16/5 | 16/5 | equal |

  Tolerance used: positions 0 cells, gold 0, hp 0 (exact), plus one documented label difference: for 5 blocks (ticks 220..260) Grunt 11 shows order `Defend` in the oracle and `Idle` in Quantum (its own counterattack response after being hit); position, hp and gold are unaffected, so `--defend-as-idle` treats it as equal. Without the flag: 5 blocks differ, all that one label.
- Differences by design (each is a rule the slice does not model; the script avoids them, they would diverge if used): fog and sight (everything is visible; `Attack` on a fogged target and placement on unexplored ground are accepted); CallDefenders/Defend (idle combat units near a hit do not join); worker retaliation (4 damage); Advance, Raid, Guard, Repair, production queues, Farm and population, wood and stone gathering (only gold; `Gather` with another resource is rejected), walls, towers, missiles, research, heroes, abilities, ferries, corpses, computer player, outcome (HQ death does not end the match); Taken/ApproachCell treat all cells as seen; the oracle allows Build for seat 0 only (Q-P5 later), the slice allows both seats (tested only in the cloud run); `ApproachCell` uses one BFS from the unit instead of one per candidate cell (equal distances on open cells, proven by symmetry, verified by the run). Pathing is the oracle's integer BFS, so no FP-versus-int pathing difference arose; FP appears only in the view position. Ids: extras use fixed ids 12..30 and reserve them, so a Barracks gets 31 as in the oracle.
- Cloud run (Photon Cloud EU, region eu, room `ash-q2-150954`, two Windows batchmode clients with `-spikeSlice 1`, 120 s): both exit 0; DONE frames=2419 on both; 0 `CHECKSUM_ERROR`; 0 plugin disconnects; every checksum line of client A appears identically in client B (243 lines, 0 differing); the scene's own local debug runner also logs checksums, so about half of those are the cloud session (about 121 per client, every 20 frames). Bot: each client plays its team (spawn, gather, Barracks for both seats, footmen attack, late 4v4 raid across the passage); end state both clients: team 0 16 units 1 Barracks gold 6880, team 1 9 units 1 Barracks gold 6130 at sim tick 2304; commands 27 accepted, 4 rejected; ping 31..37 ms; `rolledBack=True` seen on both clients several times (prediction corrected) with no checksum error. Evidence: `.logs/run2/` in the worktree (not committed).
- Sim cost at 30 units: FrameEmulator batch (Unity Editor, Mono, 1,200 ticks, 30 actors): 0.06 ms per tick average (0.14 ms in an earlier run), worst tick 2.8 ms (10.7 ms in the earlier run, first-use outliers); the player's `Session.Stats.UpdateTime` stayed at or below 0.009 (unit not verified). Budget at 20 Hz is 50 ms per tick. Not measured: 200 and 1,000 units, WebGL, Android (card Q-3).
- Open issues: (1) the fresh-checkout codegen needs the manual stash step in `README.md` (the slice sources do not compile before the `.qtn` types exist) and the codegen method does not exit without `-quit`; (2) the scene's local debug runner doubles the checksum lines; (3) `UpdateTime` units unknown; (4) rules that matter in real matches (fog, Defend, retaliation, production) are the next parity scenarios; (5) the `.qtn` global `Bank` indexing matched the oracle layout (team * 3 + resource) but only gold moves.
- Exact next action: Q-3 spike gate (rollback and sim ms at 30, 200 and 1,000 units, WebGL and Android emulator builds) on top of `312f136`; or extend the slice with fog and Defend and add them to `slice-script.txt` before any production port.

## AI-226 spike gate (2026-12-15 and 2026-12-17, card Q-3)

Status: numbers recorded, one sub-part waits on a user action (Android emulator). Code: commit `01b519e` on branch `ai-226-spike-gate` (worktree `.tmp/quantum-spike-20261215`, on top of ac63869, not pushed; files only under `unity/QuantumSpike/`; AppId grep of the commit: 0 hits).

### What was measured and how

- Scenario (`ScalePlan`, `SliceCommand.Count`/`OpScale`): N units per team on fixed ids (40% workers, then blades), every 5 s a phase of group orders in mixed groups (workers gather; blade thirds move to the passage, to the far side and home; attack paired enemy workers or blades; stop; retreat), a top-up every 10 s refills the dead. One group order is one `DeterministicCommand` for an id range. Unit counts: 30 = 15 per team (max seen 41 with HQs and start units), 200 = 100 per team (max 211), 1,000 = 500 per team (max 1,011, typically 830 to 900 alive). `SliceSim.MaxActors` raised 96 to 1,200 (no change below 96).
- Sim ms per tick = wall clock of `SliceSystem.Update` (`SliceMetrics`, measurement only, never read by the rules), verified ticks only, after the first 20 s of each run. Predicted-frame updates are reported separately in the logs and match the verified numbers within 5%.
- Runs: two Windows clients (Mono development player, Quantum **release** DLLs, i7-8750H laptop, both clients on the one machine) on Photon Cloud EU, rooms `ash-q3-s{15,100,500}-*`, 160 s each, ping 27 to 37 ms, 20 Hz, rollback window 20. The scene's offline debug runner is removed in the client (it had doubled the load in a first run, which was discarded).
- Rollback: `Session.Stats.RolledBack` per rendered frame, depth = predicted updates per rollback frame (`Stats.ResimulatedFrames` stayed 0 in this SDK and is not usable), cost = `Stats.PredictionTime` on rollback frames. A full 20-tick window is calculated as 20 x average tick (plus a frame copy that is small, see state size); it was not forced on the wire.
- State size: `Frame.GetMemoryStats()` (entity bytes, heap) and the compressed `Frame.Serialize` checkpoint size.
- Evidence: `.logs/q3/` in the worktree (not committed).

### Numbers (Windows, Photon Cloud EU, 2 clients, 0 checksum errors in every run)

| Units (max) | Tick ms avg | p95 | p99 | worst | Rollback frames | Typical rollback depth | Prediction ms on a rollback frame avg / p95 / max | 20-tick window (20 x avg) | Entity bytes | Compressed checkpoint | Render fps |
|---|---|---|---|---|---|---|---|---|---|---|---|
| 30 (41) | 0.17 | 0.84 | 1.96 | 3.5 | 26.5% of frames | 1.9 ticks | 0.46 / 1.5 / 9.0 | 3.4 ms | 62 KB (preallocated floor) | 2.3 KB | 59 |
| 200 (211) | 1.26 | 4.7 | 9.4 | 17.8 | 26.3% | 1.9 ticks | 1.9 / 6.6 / 21 | 25 ms | 74 KB | 5.3 KB | 59 |
| 1,000 (1,011) | 12.7 | 37.6 | 69.8 | 117 to 126 | 35% | 2.5 ticks | 27 / 131 / 604 | 253 ms | about 150 KB at 789 entities (about 190 bytes per unit) | 16 KB | 33 |

Both clients of a run agree to within 1% (for example 12.67 vs 12.59 ms at 1,000). Budget at 20 Hz is 50 ms per tick. The Quantum heap stays near-empty (19 KB allocated of 2.1 MB reserved) because the slice stores everything in components, so the per-rollback frame copy is small (about 0.15 MB at 1,000 units); the rollback cost is the re-simulation, not the copy. Every checksum frame logged by both clients matched (161 shared frames in each of the three runs, 0 differing values).

How often rollbacks happen with real ping: on about 26% of rendered frames at 30 to 200 units (ping 27 to 37 ms, two remote orders per second), about 2 ticks deep, so a rollback re-simulates about 2 ticks, not 20. The 20-tick window is the worst case at a 1 s stall, not the normal case. At 1,000 units a 2-tick rollback costs 27 ms on average and 131 ms at p95 (it also re-runs the heavy ticks), which is what drops rendering from 59 to 33 fps.

### What dominates at 1,000 units (editor bench, Mono, same bot, 1,200 ticks, 823 units at the end, 13.9 ms average)

| Part | ms per tick | Share |
|---|---|---|
| Move orders (routing: one breadth-first field over the map per unit step, called twice per step) | 8.0 | 57% |
| Gather (the same routing for workers) | 2.1 | 15% |
| Attack (approach-cell search plus routing) | 2.0 | 14% |
| Idle auto-target scans (all-pairs, O(N^2)) | 1.2 | 9% |
| Commands, collect and sort | 0.6 | 4% |

So 1,000 units is not "far over budget" on this desktop: average 25% of a tick, p95 75%, p99 about 140%, worst 2.3x (about 1 to 5% of ticks exceed 50 ms; bursts come from many units stepping in the same tick after a group order). Two caveats make this a floor, not a ceiling: (1) the slice has no fog, production, missiles, towers, abilities or computer player; (2) the map is First Land, 36 x 26 = 936 cells; a 128 x 128 map is 17x more cells, so the per-unit breadth-first routing used here cannot ship. Routing must become cached flow fields shared per goal (the Q-7..Q-10 flow-field card), which also turns the 57% into a small number because a group order shares one field. These two points are estimates, not measurements.

### WebGL (one browser client against one Windows client, same cloud room)

- Build: `SpikeBuild.BuildWebGL` (IL2CPP, release Quantum libs, `com.unity.sharp-zip-lib` already in the manifest, compression off, 256 MB initial memory): succeeded, 56.5 MB (Web.wasm 43.5 MB, Web.data 12.6 MB), Web.wasm SHA-256 `529d5d89e43d5725929c557038e34ba6cc02ea18a619cfd39287383405ed87c6`, built from sources of `01b519e`. No code changes were needed for WebSockets, Photon switches transport by itself.
- Run: `Tools/web-spike.mjs` (serves the build on 127.0.0.1:4233, headless Chromium through Playwright, software GL, page console to a log; server stopped after each run, port 4233 closed). Config comes from the page URL query. The browser takes the second seat; the Windows client plays seat 0.
- Results: connects and joins in 0.9 s ("joined room players=2", region eu), session starts, runs 150 s per scale. 0 checksum errors on either side at 30, 200 and 1,000 units. Every checksum frame the browser logged equals the Windows one (155 of 155, 88 of 88 shared frames, 150 of 150), so the wasm build and the Mono build agree bit for bit. No page errors.

| Units | Browser tick ms avg / p95 / worst | Windows client in the same run (shares the CPU with Chromium) | Browser render fps | Browser ping |
|---|---|---|---|---|
| 30 | 0.27 / 1.2 / 13.3 | 0.23 / 1.1 / 6.8 | 45 | not logged |
| 200 | 2.0 / 9.4 / 30.8 | 1.3 / 5.8 / 25.8 | 43 | 27 ms |
| 1,000 | 26.2 / 65.6 / 167 | 19.1 / 49.6 / 134 | 3.8 | 510 ms |

Reading: wasm in a headless browser costs about 1.5 to 2x the desktop tick. At 200 units the browser is fine. At 1,000 units the browser is not playable with these rules: average tick 52% of budget, p95 above budget, the client falls to 3.8 fps, ping to the server rises to 510 ms because the page cannot service the network between long ticks, and 87% of frames roll back (prediction average 125 ms, worst 930 ms). The sim kept 20 Hz on average (3,107 ticks in 148 s) and stayed in sync, it just cannot render or answer. Headless software GL and a shared CPU make the browser numbers pessimistic, but not by 3x; do not expect 1,000 units in WebGL without the routing change and a cheaper rollback policy.

### Android

- Build: `SpikeBuild.BuildAndroid` (IL2CPP, arm64-v8a plus x86_64 for an emulator, min API 26, bundled Unity SDK, Gradle 9.3.1) succeeded: `Builds/Android/QuantumSpike.apk` (33.8 MB, 696 MB build size, SHA-256 starts `9fa24d81f4a86855`), id `com.ashiron.quantumspike`, built from sources of `01b519e`. Not committed (Builds is ignored).
- Emulator run: **User action: install an Android emulator (Android Studio).** Found: Android Studio is installed in `C:\Program Files\Android\Android Studio`, but there is no `emulator` package, no system image and no AVD (`%LOCALAPPDATA%\Android\Sdk` does not exist; Unity's bundled SDK has platform-tools and build-tools only). Steps: (1) open Android Studio, More Actions, SDK Manager, SDK Tools tab, tick "Android Emulator" and "Android SDK Platform-Tools", and in SDK Platforms tick API 34 plus the "Google APIs Intel x86_64 Atom System Image" (Hyper-V is present on this machine); (2) Device Manager, Create Device, Pixel 3, the x86_64 API 34 image, finish; (3) start it, then from PowerShell `adb install -r "c:\projects\Ash and Iron\.tmp\quantum-spike-20261215\unity\QuantumSpike\Builds\Android\QuantumSpike.apk"` (adb is in `...\AndroidPlayer\SDK\platform-tools`); (4) start a Windows client with `-spikeRoom ash-q3-and1 -spikeSeconds 200 -spikeSlice 1 -spikeScale 15`, then on the emulator `adb shell am start -n com.ashiron.quantumspike/com.unity3d.player.UnityPlayerGameActivity -e unity "-spikeRoom ash-q3-and1 -spikeSeconds 150 -spikeSlice 1 -spikeScale 15"` and read the `SPIKE` lines with `adb logcat -s Unity`. An emulator on x86_64 with Hyper-V says little about phone speed; Pixel 3 evidence stays Blocked on AI-011.

### Recommendation: GO, with a scale gate (not lockstep-only, not stop)

Reasons:
1. Determinism is proven where it matters: integer rules in Quantum matched the oracle exactly (AI-224), and across four cloud runs plus three browser runs there were 0 checksum errors, including Mono Windows against IL2CPP wasm.
2. Cost at the sizes of a normal 1v1 match is small: 30 units 0.2 ms, 200 units 1.3 ms (3% of a tick) on Windows, 2.0 ms in the browser. Rollback is shallow (about 2 ticks, 26% of frames) at real ping, and a rollback costs about 2 ticks of sim, because the frame copy is under 0.2 MB.
3. WebGL joins and stays in sync; Android builds. The platform risk is speed, not compatibility.
4. The 1,000-unit target is not met today, and not by a small margin on the web, but the cause is known and ours: breadth-first routing per unit step is 57 to 70% of the tick, plus all-pairs target scans. This is rules code we rewrite in Q-7..Q-11 anyway (flow fields, spatial buckets), not a Quantum limit.

Conditions (put these in the card gates): (a) no content cards (Q-14..Q-18) before the routing is shared flow fields with group-shared goals and the target scan uses cells; (b) Q-30 repeats this table at 1,000 units on WebGL and on a phone with the real rules, with the budget "p95 below 25 ms per tick in the browser"; (c) if that fails, the fallback is lockstep-only for large fights (no prediction while more than about 300 units are alive, input delay 3 to 4 ticks, which at 20 Hz is 150 to 200 ms) rather than leaving Quantum; the prediction cost at 1,000 units (27 ms average per rollback frame) is the number that would force it; (d) the sim budget must be shared with the render budget on phones, so aim at 10 ms average, not 25.

Where the recommendation changes: if after the routing rewrite the 1,000-unit tick in the browser is still above 25 ms average, choose lockstep-only for large games; if a 200-unit game on a phone-class device is above budget, stop and reconsider the AI-214 TS-server route.

### AI-226 checkpoint

- Status: done except the Android emulator run (User action above).
- Files: `unity/QuantumSpike/Assets/Spike/{Runtime/SpikeClient.cs, Runtime/ScalePlan.cs, Simulation/SliceMetrics.cs, SliceSim.cs, SliceSystem.cs, SliceCommand.cs, Editor/SliceScaleBench.cs, Editor/SpikeBuild.cs}`, `unity/QuantumSpike/Tools/web-spike.mjs`; this section. Parity of the slice below 96 actors is unchanged (the new `Count` field defaults to 0; parity was not re-run for this card, the 30-unit cloud run is the regression check).
- Open: the 30-unit slice parity script was not re-run after the `SliceCommand.Count` field was added; Android emulator; fog, production and missiles will raise every number above; `Stats.ResimulatedFrames` is always 0 (use the derived depth).
- Exact next action: the user installs the emulator (steps above) and a coordinator runs step (3) to (4); in parallel start the Q-4/Q-5 data cards with the flow-field condition (a) written into Q-7.
