# AI-295: independent review of the Codex wave (9b19881..27d754b)

Reviewer: Game Reviewer. Date: 2026-12-20. Read-only review: no Unity, no builds, no tests run.
Scope: 51 commits, 58 changed files. Read in full: `BuildRules.cs`, `BuildWork.cs`, `BuildProduction.cs`, `FogRules.cs`, `FogExplore.cs`, the diffs of `WorldSim.cs`, `SimCommands.cs`, `CombatRules.cs`, `CombatGrid.cs`, `WorldMove.cs`, `SkirmishNav.cs`, `WorldNav.cs`, `WorldSummary.cs`, `QuantumCapabilities.cs`, `World.qtn`, `FirstMatchComputer.cs`, `AshAndIronPresentation.cs`, `FirstMatchTerrainArt.cs`, `FirstMatchKindArt.cs`, `FirstMatchStructureArt.cs`, `FirstMatchCombatFx.cs`, the replay recorder and the PowerShell tools. I compared against the Oracle code in `unity/Assets/AshAndIron/Simulation/` for the concealment and demolish rules.

Result: no blocker. 0 blocker, 3 important, 8 nit. The important findings are evidence gaps or parity gaps, not observed failures.

## Important

### I-1 Entity destroy loop leaves `a->A[]` pointers in use afterwards (unverified, pre-existing pattern, more exposed now)
- `unity/Assets/QuantumSim/Simulation/World/WorldSim.cs` end of `Step`: `for (...) if (a->A[i]->Hp <= 0) f.Destroy(a->E[i]);`, then `HeadquartersAlive(a, ...)` reads `a->A[i]` again.
- Concern: if Quantum's component storage swaps the last element into a freed slot on `Destroy`, the pointers in `a->A[]` for other entities become stale after the first destroy. The later `->Hp` checks in the same loop and `HeadquartersAlive` could then read moved or cleared data. The pattern predates this wave (combat deaths), but AI-238 adds more same-tick deaths (Demolish, Dismiss, CancelFoundation, wall foundations), so more ticks destroy a mid-array entity.
- I did not verify the Quantum 3.1 `Destroy` semantics, and the 1,056 exact parity checkpoints passing argues the current behaviour is benign (or the removal does not relocate).
- Failure scenario if it is real: a Hall dies on the same tick as a dismissed worker that sits before it in the dense array. `HeadquartersAlive` reads a stale slot, so the outcome is delayed or wrong, and the result differs between a run with and without the extra death.
- Fix: collect entity refs first, destroy after all reads, or compute the outcome before the destroy loop. Add a fixture with a mid-array death plus a Hall death in one tick.

### I-2 Computer strategy deviates from Phaser and only the hero kind is implemented (AI-264)
- `unity/Assets/AshAndIron/Simulation/FirstMatchComputer.cs:57-61` (`StrategyForMap`), `:104-111`.
- Phaser picks the strategy as `computerStrategies[(map.seed) % 5]` (`src/server/computer.ts:19`, `src/client/solo-runtime.ts:50`). Unity substitutes the file-map checksum parsed as hex. The same map can therefore get a different strategy than in the Render reference game. Unity maps `Rush`, `Defensive` and `Expansion` to no behaviour at all, and `computer.ts:208` (`counter = hard || strategy === 'counter'`) is not ported. The codex-outbox mentions the checksum choice but not the missing behaviours or the parity gap.
- If a checksum string is not plain hex (a `0x` prefix, or decimal), `TryParse` silently returns Balanced on every map and the Counter path never runs. I did not check the checksum format of every map. The fixture proves Ironbreak Pass is Counter and Twinmere Basin is Balanced, nothing more.
- The strategy is stored in the Hall's `cargoType`. Nothing I read validates or clears that field on load, and `EnsureStrategy` treats 0 (Balanced) as "unset" and recomputes each Think. That works only because Balanced equals the map default.
- Fix: record the deviation (seed source, unimplemented strategies, hard-counter) in the rules or deviation doc as a decision for the architect. If PvP-first, consider it low priority.

### I-3 Fog, ambush and acquisition cost has no performance evidence for the 1,000-unit target
- `FogRules.cs:299-328` (`Recompute`), `:336-347` (`Sees` for the computer seat), `:384-396` (`PassesAmbush`), `CombatGrid.cs` `SeesHostileAt`, `StepBlock.Blocked`.
- `Recompute` runs every tick: units times sight-radius squared, plus a full clear of the visible bitset. `Sees` for the computer seat scans every unit through `f.Filter` on each call, so computer target acquisition is O(N^2). `PassesAmbush` runs an O(N) filter inside per-cell loops (`SlotFree`, `StepBlock`, `SkirmishNav`), but only when an Elf ambusher is concealed (`Concealed` short-circuits). Worst case is an Elf mirror with many ambushers in a group order.
- No Pixel 3 or Quantum tick-cost number appears in the outbox for this wave. By the AI-006 G-05 rule, a browser or editor figure cannot stand in.
- Fix: measure tick time at 1,000 units with fog on (Elf vs Elf group Advance) in the editor first, then on device. Cache per-tick detector positions or check sight with a distance test before the filter scan.

## Nit

### N-1 `ProduceOne`, `CancelNewest`, `DropReservations` dereference a null `WorldBuildState`
- `BuildProduction.cs:283`, `:308-311`, `:370-379`. `State(...)` without `create` returns null. These paths only reach it with `Queued > 0`, and only `Enqueue` raises `Queued` (it creates the state). So there is no current failure. A snapshot or restored frame with `Queued` set and no state (for example a replay setup or a future spawn path) would crash with a null dereference inside the simulation, which is a desync risk. Fix: treat a null state as `Scout`-free zero roles or assert in a fixture.

### N-2 `InOtherQueue` and `OtherOrdersSite` count workers that died this tick
- `BuildWork.cs:37-49`. `InOtherQueue` does not check `Hp > 0` for the other worker (`OtherOrdersSite` does, through `Owned`). A worker dismissed in the same tick still blocks a queue claim until the end-of-tick sweep. Oracle behaviour for this tick is not documented. Cosmetic.

### N-3 `WFogExplored` is never cleared by `NewMatch`
- `WorldSim.cs:135` calls `Recompute`, which clears only `WFogVisible`. `Explored` accumulates. On a fresh Quantum session the Global is zero-initialised, so this is safe, but any code path or test that calls `NewMatch` twice on one `Frame` would carry stale exploration into the second match. Fix: zero both bitsets at the start of the fog init.

### N-4 `ExploreDistances` allocates a full-map BFS on every pick, with a shared cache that is cleared at 256 entries
- `WorldNav.cs:77-80`, `Field` (`:83-108`). Correct and thread-safe (every caller holds `lock (this)`), but a scout re-picking while others do the same thrashes the 256-entry dictionary and allocates a 16,384-int array per miss. GC pressure only; mention it in the performance pass (I-3).

### N-5 First Land art paints forest at x 1..3 and 32..34 on y=17, the sim concealment uses only x=2 and x=33
- `FirstMatchTerrainArt.cs` `FirstLand()` vs `FogRules.cs:380-382` (matches the Oracle, `FirstMatchTerrain.IsForest`). Art only, but an Elf ambusher next to a painted forest tile at x=1 or x=3 will not conceal. This is a readability and fairness question: players see a forest where the rule says none. Decide whether the art should follow the rule.

### N-6 `UpdateFog` enables the fog renderer, then returns on a length mismatch
- `AshAndIronPresentation.cs:499-500`. If `visibility.Length != fogW * fogH` (view and map out of step during a map change) the fog stays at the initial all-hidden texture with the renderer on, instead of staying off. Short-lived; move the length check before `fogRenderer.enabled = true`.

### N-7 Terrain paint and fog repaint cost have no device measurement
- `FirstMatchTerrainArt.Paint` runs two Perlin calls per pixel at up to 1024 px per side on the main thread at `BuildWorld`, with a trilinear mipmapped texture. `FirstMatchFogArt.Paint` repaints the whole 3x texture on every visibility change. Both are fine on the First Land size and probably on the file maps, but the outbox gives only WebGL/mobile screenshots, not frame or load time on Pixel 3. Per AI-006 G-05 this stays an evidence gap.

### N-8 Capability table is coarser than the rules
- `QuantumCapabilities.cs`: `SingleOrders` now lists `Explore` for every unit kind, while `IssueExplore` rejects non-scouts with `not_scout`. `Supports` returns true for the whole `Build`, `Demolish` and `Dismiss` families regardless of the `extra` value. The simulation still validates, so this only affects greyed-out buttons. The `WorldMoveTest` expectation was changed from `NotYetRejected == 2` to `1` with a comment that explains it, which is consistent with the new dispatch.

## Verified OK (read against the code, not run)

- No float, `double`, `DateTime`, `Random`, `Dictionary` or `HashSet` iteration, or unchecked arithmetic in the new Quantum simulation code. `RulesTables.Kinds` is only used for `TryGetValue`. Fog, build and production loops iterate arrays or `f.Filter`, which is entity-ordered.
- Ordering: `a->A[]` is sorted by id and new actors get `NextId++`, so the binary search in `BuildRules.State` and `WorldSim.Find` stays valid after `AddActor`.
- `WorldBuildState` array sizes fit the code: `TrainRoles[30]` vs `TrainLimit`, `Sites[7]` vs `MaxSites - 1`, `QueueBuild` caps the id list at `MaxSites + 1`. The ring shift in `ProduceOne` stays within index 29. The ScoutTrain overflow encoding (slots at or above 30 are always Scout) is consistent across `Enqueue`, `QueuedRole`, `CancelNewest`, `DropReservations`, `ProduceOne` and `WorldSummary`.
- `WFogVisible` and `WFogExplored` are `array<UInt64>[512]`, matching 2 seats times `NavWorld.MaxCells / 64` = 256 words.
- Command safety: every `o.Ids[0]` in `ApplyWorld` is guarded by `SimKind.NeedsIds` (`SimCommands.cs:42`), so an empty id array is rejected before dispatch. Foreign-owner ids are rejected before the rule bodies. `OwnerOf` now ignores `Hp <= 0`, which blocks a dismissed or cancelled unit from being commanded again in the same tick.
- Build completion keeps `worker->Work` equal to the site id when it switches to Gather. This matches the Oracle (`FirstMatchSimulation.cs:755`, same quirk), so it is parity, not a bug. Hit-point growth formula and `row.Ticks` handling match the Oracle.
- Demolish gives no refund and `Hall` is protected, matching the Oracle (`FirstMatchSimulation.cs:479-482`). Cancel refund uses floor of cost times remaining over ticks.
- Elf concealment rules (`Concealed`, `PassesAmbush`, detection range 36 and 112 world units, forest adjacency incl. First Land x=2/x=33 at y=17, observer `Building` skip) match `FirstMatchVisibility.cs`.
- `AdvanceQueues` handles dead, replaced and finished sites without stale `ActiveSite`: it clears the queue when the worker took a different order and advances to the next open, unclaimed site otherwise.
- Presentation does not write logical cells: the new terrain, fog, glyph, contact-shadow and HP-bar code only reads `MatchState`/`MatchView.Visibility`. The static glyph and contact sprite caches use Unity null checks and rebuild after destruction. `BuildWorld` destroys the previous fog texture, fog material and terrain texture, so reloads do not leak those.
- `FirstMatchVisibility.At(int[], w, h, ...)` is null-safe, so `FirstMatchFogArt.Paint(fogPixels, null, ...)` is valid for the initial all-hidden fog.
- Replay tooling: editor-only (`Assets/QuantumSim/Editor/Replay`), the recorder rejects unsupported commands and out-of-order frames. `replay-gate.ps1` fails unless the tampered Move diverges first in `WorldUnit` at tick 301. The bootstrap script restores the stashed game editor folder in `finally`.
- Hygiene: the diff adds only `.cs`, `.cs.meta`, `.meta` for new folders, `.replay`, `.mjs`, `.ps1` and docs. I found no Photon SDK, `PhotonServerSettings`, AppId-like string, Builds output, `png.meta` or `ProjectSettings` change. The outbox mentions the Photon Quantum 3.1.0 version only as build evidence text.
- Out-of-scope file in the working tree: untracked `debug.log` and `two-clients-253a.mjs` at the repo root are not part of the range. Do not add them to a commit.

## Not verified

- Anything that needs a Unity run: the quoted 572 pins, `AI238_BUILD_PARITY_OK scripts=6` and the replay gate are Codex's claims from `docs/team/codex-outbox.md`. I did not open the log files.
- Quantum `Destroy` pointer semantics (I-1).
- Checksum string format per map (I-2).
- Pixel 3 or WebGL timing for any presentation or fog change (N-7).
- Oracle parity of the unchanged order of checks in `Place` and `PlaceError` beyond what the 1,056 checkpoints cover.

## Exact next action

Architect: decide I-2 (record the strategy deviation or port the other strategies). Coder: add the mid-array double-death fixture for I-1, then take a 1,000-unit fog tick-cost measurement for I-3. Fix N-3 and N-6 in the next touch of those files.
