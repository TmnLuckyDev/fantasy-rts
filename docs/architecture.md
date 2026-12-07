# Engine and architecture

## Decision

Ash & Iron uses Phaser 3.90, TypeScript, Vite, Node 22 and the `ws` WebSocket library.

[Unity 6 documents](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/intro/browsercompatibility) support for iOS Safari 15+ and Android Chrome 58+. Desktop Web support requires WebGL 2 and WebAssembly. Older mobile browser versions can have performance or startup issues. Unity's [web networking documentation](https://docs.unity.com/en-us/engine/6000.0/manual/platform-specific/webgl/develop/networking) also describes browser limitations on .NET IP socket APIs. A Unity implementation is viable with adequate device testing and a browser-compatible transport.

[Phaser targets desktop and mobile browsers](https://phaser.io/oss/docs/phaser/getting-started/what-is-phaser), supports Canvas and WebGL, and lets this game use browser Pointer Events for touch and DOM elements for the HUD. Phaser lets us share map, unit and message types between the browser and server. These advantages fit the mobile 2D prototype and preserve the engine choice in the repository's initial README. The initial README proposed Colyseus. For a two-seat, single-process prototype, the implementation uses a small `ws` room layer.

## Client and server

- `src/shared/` defines the map, faction and unit data, and wire message shapes. The map stores tiles and base positions in a map definition that the simulation consumes.
- `src/server/match.ts` owns unit positions, hit points, cooldowns, projectiles, path requests and the outcome. It advances in fixed 50 ms steps. Orders are applied by the server to the owning faction's units. Damage events can call nearby allied troops to defend, with limits on pursuit and sight.
- `src/server/computer.ts` controls the opposing faction in solo rooms. It uses the faction view and the same validated orders for gathering, construction, recruitment and attack-move as a human player.
- `src/server/navigation.ts` calculates A* routes and checks terrain and headquarters footprints. Units use local steering to avoid one another when following those routes.
- `src/server/rooms.ts` manages seats, lobby readiness, match lifetimes and reconnection tokens. It sends faction-specific snapshots at 10 Hz. Each match is separate from its network sessions, so later spectator support can subscribe without granting command rights. A larger roster of players would also need team ownership and room-capacity changes.
- `src/server/index.ts` serves the Vite build and handles WebSocket upgrades, message limits and liveness checks. `validate.ts` parses inbound messages before gameplay ownership and bounds checks.
- `src/client/` handles input, connection state, sprite rendering and the interface. Sprite positions blend toward the latest snapshot. The client issues orders and displays server results.
- `tests/` covers the rules, real WebSocket exchange and browser match flow. CI runs checks on GitHub-hosted runners.

### UI and scoring modules

- `src/client/main.ts` connects the lobby, match state, dialogs and the battle scene.
- `src/client/race-picker.ts` renders the lobby's race choices from the shared race list. `portraits.ts` draws the same unit and building portraits for the lobby and HUD.
- `src/client/troop-bar.ts` owns the troop buttons, including custom groups and their order. `troop-groups.ts` indexes the live army, while `army-group-details.ts` calculates group composition, queue availability and reads or writes saved blueprints.
- `src/client/hud-format.ts` formats costs and construction or recruitment progress. Shared economy rules remain in `src/shared/economy.ts`.
- `src/server/match-scoring.ts` calculates match reports and control site locations. `Match` still owns live simulation state and control point updates.

The TypeScript check also rejects unused local declarations and parameters. Browser event handlers, Phaser lifecycle hooks, shared wire/save types and historical benchmark files should be retained when their consumers require them.

The server tracks unexplored, explored and currently visible tiles for each faction. Snapshots include its sight mask, its own stockpile and population, and entities and effects it can see. The client uses the same mask on the battlefield and minimap. Static terrain is defined in the shared map, and the server validates attack targets, construction sites and gathering orders against faction sight. Rooms require one live process. A future multi-process deployment will need room routing and a single owner for each simulation.

## Unity scale architecture (1,000 units)

The [master plan](team/unity-parity-prompt.md) sets a target of 1,000 live, active and simultaneously visible units on modern mid-range phones. The full decision record is [AI-150](team/ai-150-scale-architecture.md). This section summarizes it.

- **Two tracks.** Track A is the existing Unity first match and its smaller battles on the built-in pipeline. It uses the AI-024 Pixel 3 budget and goes up to 100 v 100 (AI-031, AI-063, AI-011). Track B is the 1,000-unit target, using the ladder 64/200/500/1000 units in total. It is proven first in a separate scale lab before content production.
- **Scale lab.** The lab is a separate Unity project at `unity/ScaleLab/` on URP. Its core is an embedded package, `com.ashandiron.scale`, with its own asmdefs. It is built as a Unity Web (WebGL2) build and served on the LAN, so the user can test it in a phone browser. Native Android is optional and comes later. The main `unity/` project, its fixtures and its built-in pipeline are untouched until integration (AI-158). One reason is that `FirstMatchRuntime` starts itself in every loaded scene.
- **Simulation.** The lab simulation is a single-threaded, data-oriented C# core: structure-of-arrays in unmanaged `NativeArray`s and integer fixed-point at 1,000 sub-units per cell. It runs the 20 Hz tick, the same rate as AI-009, and a state hash makes runs comparable across editor, desktop browser and phone browser. It does not use ECS. Jobs+Burst is an optional native accelerator around the same kernels, and the Web path never depends on it.
- **Navigation.** Flow fields on the 2D nav grid are shared by battalions with the same goal, movement class and terrain revision. Field builds have a budget per tick. A field is invalidated only when a blocker changes inside the area it reached. A counting-sort spatial hash, with a cap on the candidates each query visits, serves separation, target scans, area abilities and touch picking.
- **Rendering.** Standard soldiers use VAT on the GPU and are drawn with `Graphics.RenderMeshInstanced`. Each instance has a 64-byte matrix plus an instance-data texture read through vertex texture fetch. Draws are batched by mesh, LOD and spatial chunk, with bounds that cover the animated mesh. A self-test on the device sets the batch size. No standard soldier has a GameObject, SkinnedMeshRenderer, NavMeshAgent or collider. Rings, HP bars, swings and flashes are instanced quads, one draw per sorting band. Heroes are the detailed, separately budgeted exception.
- **Presentation.** Positions and headings are interpolated between ticks into one display buffer. Overlays, picking and the camera all read that buffer.
- **Integration path.** AI-158 adds URP to the main project, migrates first-land materials and keeps its fixtures byte-identical. AI-159 then runs the skirmish ruleset on the scale core through an adapter. The first-land match keeps its existing integer simulation.
