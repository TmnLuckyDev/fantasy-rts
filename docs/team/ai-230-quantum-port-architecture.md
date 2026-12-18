# AI-230 · Architecture for the real Photon Quantum 3 port

Owner: Game Architect. Docs only: no code edited, nothing committed, no AppId read (nothing under `C:\projects\_sdk\` opened). Read at branch `ai-004-first-unity-match`, HEAD `9cdd8cf`. AI-230 was given by the brief; `grep` of `backlog.md` and `checkpoint.md` finds no `AI-23x`, so AI-231 and up are free (coordinator confirms before writing the backlog). Inputs: [AI-215 plan and checkpoints AI-217..AI-226](ai-215-quantum3-plan.md), `unity/QuantumSpike/` (README, `Slice*.cs`, `Tools/`), [AI-150](ai-150-scale-architecture.md), `unity/Assets/AshAndIron/Simulation/` (`FirstMatchPath.cs`, `FirstMatchComputer.cs`, 424 lines) and the AI-223 queue. AI-159 has no report file; its content is only in AI-150 section 2.2.

## Recommendation

1. **Layout: two stages, one folder move.** The Quantum sim grows inside `unity/QuantumSpike/` (renamed `unity/QuantumSim/` in the first card, before it grows) as a headless sim project, because every sim card is gated by headless parity and must not block the main project's fixture runs. All tracked sim sources live in one self-contained folder, so a later single `git mv` merges them into the shipping `unity/` project at an explicit integration card (AI-250). The shipping game stays on the C# oracle until that card's gate passes.
2. **One rules engine at the end.** Offline single player runs on Quantum **local mode** (to be verified in AI-231, unverified today), online PvP on Photon Cloud. The C# `Simulation/` stays the **reference oracle** through the port and is demoted to a frozen, test-only oracle after cutover. It is never deleted.
3. **Scale fix is rules code, not a Quantum limit.** Shared flow fields keyed by content (not by a counter), cell-bucket target scans with an exact early exit, and no state-dependent budgets inside the deterministic step (section 3).
4. **Computer player is a system on seat 1 inside the sim**, flag-gated, calling the same `SimCommands.Apply` entry as human commands (section 4). This keeps tick-exact parity with the oracle computer.
5. **Two lanes in separate worktrees:** Lane C (Claude agents: Quantum/Unity-heavy cards) and Lane X (Codex: SDK-free dotnet cards first). Start AI-231, AI-232, AI-235 now.

## Verified facts (read in this session) versus unverified

Verified:
- The spike has `.gitignore` entries for `Assets/Photon/`, `Assets/QuantumUser/*` (except the two registration files `CommandSetup.User.cs`, `SystemSetup.User.cs`), `Assets/Resources/`, `**/PhotonServerSettings.asset`, `Builds/`, `Library/`. The sim sources are in `Assets/Spike/Simulation/` with an `asmref` to `Quantum.Simulation`.
- README codegen order on a fresh checkout: import SDK, install user files, codegen of `.qtn` **with the slice sources moved aside** (they do not compile before the generated types exist), move them back, `SpikeSetup.ConfigureSim` (20 Hz, rollback window 20), build. The codegen method does not exit by itself.
- Parity without a session or AppId already works: `Tools/OracleRunner` (dotnet, links `Simulation/*.cs` read-only) and `SliceParity.Run` (FrameEmulator), compared by `Tools/compare-summary.mjs`; 1,200 ticks, 30 units, tolerance 0 (AI-224).
- Rules tables come from `rules-export.json` through `Tools/import-rules.mjs` into the generated `SliceTables.g.cs` (static readonly integers, no Quantum asset database); `--check` detects drift.
- Gate numbers from AI-226: 1,000 units Windows avg 12.7 ms, p95 37.6 ms; browser avg 26.2 ms, p95 65.6 ms, 3.8 fps, 87% of frames roll back. Editor bench at 1,000 units: Move routing 57%, Gather 15%, Attack 14%, all-pairs scans 9%.
- The oracle already routes by goal-keyed cached distance fields (`FirstMatchPath.Fields`, 36x26, BFS, direct diagonal preferred on ties) and marks static caches `det-ok` for the AI-229 lint. The slice nevertheless did a BFS per unit step.
- The AI-223 queue already turns every UI order into a `MatchCommand` (seat, kind, ids, x, y, target, extra) applied at a tick boundary; AI-221 replay and AI-222 two-seat rules exist as fixtures.

Unverified (each is a gate in a card below): Quantum local mode without a server; `Quantum.Simulation` consuming `.qtn` files from a folder other than the asmref folder; main-project asmdef/auto-reference behaviour of `Quantum.Runtime` against `Assembly-CSharp` (the main project has no asmdefs); 128x128 field cost (an estimate only: 16,384 cells x 8 neighbours is about 130 k relaxations per field); command byte limits for 1,000 selected ids; the Gaming Circle seat terms.

## 1. Project layout and git hygiene

### Decision

| Option | Verdict |
|---|---|
| A. Quantum package into main `unity/` now | **Rejected for the sim phase.** Every Quantum SDK import, codegen and compile error would break the oracle fixture runs (420 keys, AI-009 pins) that all roles use, and the main project is open in one Unity instance at a time. The SDK also adds minutes to every batch run. |
| B. QuantumSpike grows into the game forever | **Rejected.** The HUD, art, Web build, `FirstMatchRuntime`, Capacitor path and 54 Runtime files live in `unity/`. Duplicating them is worse than one merge. |
| **C. Sim grows in the sim project, merges into `unity/` at AI-250** | **Chosen.** Sim work is headless and parity-gated, so it does not need the HUD. Presentation cards (AI-249, AI-251) work in `unity/` against a `Frame` reader. |

### Layout

```
unity/QuantumSim/                       renamed from QuantumSpike in AI-231 (git mv, first card, before more files exist)
  Assets/QuantumSim/                    ONE tracked folder = everything that later moves to the main project
    Simulation/                         asmref -> Quantum.Simulation; *.qtn split per area; Systems/, Commands/, Rules/
    Data/                               generated tables and map strings (*.g.cs), never hand-edited
    View/                               empty until AI-249 (reads Frame; may only live in the main project)
    Editor/                             parity, bench, build, setup entry points
  Assets/QuantumUser/Simulation/{CommandSetup,SystemSetup}.User.cs   tracked registration files (append-only lines)
  Tools/{bootstrap.ps1, OracleRunner, compare-summary.mjs, import-rules.mjs, web-spike.mjs, check-hygiene.mjs}
  Parity/                               AI-221-format scripts and expected summaries
```

The slice (`Spike/`) stays as the regression for the 30-unit parity script until the full sim replaces it, then moves under `Assets/QuantumSim/Legacy/` or is deleted by the card that supersedes it.

### Git hygiene (rules)

1. The SDK (`Assets/Photon/`), the installed user folder (`Assets/QuantumUser/*` except the two registration files), `PhotonServerSettings.asset` (holds the AppId), `Builds/`, `Library/` and the unitypackage stay out of git. The Photon licence does not allow redistributing the SDK.
2. The SDK file and AppId live outside the repo: `ASHIRON_SDK_DIR` (default `C:\projects\_sdk\`) with the unitypackage and `quantum-appid.txt`. No tool echoes the AppId; logs print only "AppId present: yes/no".
3. **Fresh checkout in one command**, `Tools/bootstrap.ps1` (AI-231) runs in this order and is idempotent: (a) import the unitypackage (`SpikeSetup.ImportSdk`), (b) `InstallAllUserFiles`, (c) move `Assets/QuantumSim/Simulation/**` into a `~` folder (Unity ignores it) and run `QuantumCodeGenQtn.Run` with a watchdog that stops Unity after the `Quantum.CodeGen.Core.cs` line, (d) move it back, (e) `ConfigureSim` (UpdateFPS 20, RollbackWindow 20, ChecksumInterval 20), (f) run the slice parity as a smoke test. **The AppId is needed only for step "cloud run" and builds; parity, bench and FrameEmulator runs need no AppId**, so a worktree without the AppId file still works for Lane X.
4. `Tools/check-hygiene.mjs` (run before commit by the coordinator): fails if `git ls-files` contains anything under `Assets/Photon`, `PhotonServerSettings`, `*.unitypackage`, or any tracked file matches a GUID-shaped AppId pattern. It checks the pattern only; it never opens the AppId file.
5. Each worktree imports its own SDK copy (several minutes, about 1 GB of Library). Two teams therefore never share a Unity project folder.
6. `.qtn` files are split per area (`Economy.qtn`, `Combat.qtn`, `Fog.qtn`, ...) so two lanes rarely touch the same file. The two registration files are append-only lines and are merged by the coordinator.

### Offline and online

- **Online PvP:** Quantum on Photon Cloud (Lane C session cards).
- **Offline player vs computer:** Quantum **local mode** with the computer system on seat 1. The deterministic step is the same code as online, so every rule is built once. AI-231 must prove local mode runs the slice without an AppId (headless `GameMode.Local`, if the SDK exposes it) before anyone depends on it. If it does not, the fallback is a loopback `FrameEmulator` runner in the player, which is the same code path used by the parity runner today.
- **Transition:** the shipping offline game stays the C# oracle runtime until AI-252's gate passes. The HUD talks to a `IMatchView`/command sink seam (AI-249): today it feeds `FirstMatchCommandQueue`, later a `QuantumCommandSink` that turns the same `MatchCommand` rows into `DeterministicCommand`s.
- **Rule tables and maps:** keep generated static code (`*.g.cs`), not the Quantum asset database. It is diffable against `rules-export.json`, needs no asset load (AI-215 notes Addressables look-up tables on WebGL for 3.0) and matches what the spike proved.
- **Save:** a Quantum frame serialises to 16 KB compressed at 1,000 units (AI-226). Offline save becomes a frame dump stamped with a sim build hash. A save from another sim build is rejected with a message (pre-release only). Replays are command logs plus setup, valid for one sim build. This replaces `MatchSaveStore` JSON only at AI-252.

## 2. Oracle parity strategy for the whole port

The C# `Simulation/` is the reference until every area has passed its parity script. Parity tiers:

| Tier | What | Tolerance | When |
|---|---|---|---|
| P0 | Table equality: generated tables equal `rules-export.json`; the fixture `table_export` pin (count 3158, sha) unchanged | exact | AI-233, AI-234 |
| P1 | **Area scripts** in the AI-221 format on first-land and one five-race map, at most about 60 units, scenario catalog per area, summary every 10 ticks (units per team, bank, per-unit position, hp, order, cargo, buildings, queues, fog counts) | positions 0 cells, hp 0, bank 0. Every deviation is listed in a **deviation register** with owner, reason, fixture; a label-only difference (like the AI-224 Defend/Idle case) needs an explicit compare flag | each rules card |
| P2 | **Whole-match replays**: the AI-221 script (428 commands, 3,000 ticks), the AI-222 two-seat script (329 commands), the AI-223 queue script (420 ticks), and one full computer-vs-computer match per race pair | summary equal at every 100 ticks and at the end; outcome and outcome tick equal | AI-247 and cutover |
| P3 | **Scale invariants** at 200 and 1,000 units (no oracle: it cannot afford them): same bot script on two clients gives equal checksums, economy totals equal the closed form, no unit in a blocked cell, deaths and kills conserve | exact checksums, invariants | AI-235, AI-248, AI-254 |
| P4 | Platform sync: Mono Windows vs IL2CPP wasm checksum lines identical (already true in AI-226 for the slice) | exact | every perf gate |

Rules for the port:
1. A card is Done only when its P1 script is added to `Parity/` with the oracle summary committed, and the whole earlier parity set still passes (one run per card, per the test budget).
2. The summary format is a versioned spec (AI-232). A field added by a later area never changes earlier rows.
3. The oracle is never edited to match Quantum. If Quantum is right and the oracle wrong, the card stops and records a deviation, as AI-219 did for the pin that must not move.
4. **After cutover (AI-257):** the oracle is frozen at a git tag `oracle-final`, moved to `unity/Oracle/` as test-only code excluded from player builds, with its AI-009 pins and 420 fixture keys kept alive for the first-land ruleset. Parity scripts become golden files from Quantum output. New gameplay lands in Quantum only. The oracle is deleted only if the user decides so after two playtested releases (open decision 8).

## 3. Flow fields and target scans for 1,000 units on 128 x 128

Goal: replace the per-unit-step BFS (57 to 70% of the tick at 1,000 units) and the all-pairs scans (9%). Budget: **p95 below 25 ms per verified tick in the browser at 500 units per team (at least 800 alive after the 20 s warm-up), average below 10 ms (the phone share, AI-226 condition d)**. Rollback policy is separate (section 3.4). All values below are design targets, not measurements.

### 3.1 Principles that matter in Quantum (not in AI-150)

1. **No state-dependent budgets in the step.** AI-150's "at most 2 field builds per tick, pending units keep the old field" makes unit behaviour depend on cache contents, which differ between clients and after a rollback, so it would desync. A field is built **synchronously on first need** inside the tick. Cost is bounded by the number of distinct goals per tick, not by units.
2. **The field cache lives outside the frame, but is a pure function of content.** Key = (goal cell, movement class, `NavHash`). `NavHash` is a content hash of the blocker layer (a running hash over blocker changes, order independent), **not a counter**. A counter would reuse numbers across a mispredicted branch and the correct branch. A cache miss only costs time. Gate: flushing the whole cache every tick gives byte-identical checksums.
3. **Frame data stays small.** Blocker grid: 16,384 bytes in a global array. Per-unit data: cell, goal cell, a few ints (about 190 bytes per unit measured). The fields (16 slots x 16 KB direction bytes) never enter the frame copy, so rollback keeps costing re-simulation only.
4. **Everything stays integer.** Fields are `ushort` cost plus `byte` direction, neighbour order fixed, same tie-break as the oracle (diagonal preferred on ties, the AI-036 rule), so P1 parity holds for scripted movement.

### 3.2 Flow fields with group goals

- **Build:** Dial's bucket queue (costs 10 straight, 14 diagonal, no heap, linear in cells), 8-connected, no corner cutting (same `CanStep` rule as the oracle), seeded from the goal footprint. Land and water classes separate. Early exit is **not** used (it would make the field depend on who asked); a full-map build at 16,384 cells is the cost unit.
- **Group goals:** a group order is one command with an id range and one goal cell. All units resolving to the same `(goal, class, NavHash)` share one field. Different goals within a group (formation slots) only apply inside a radius of 6 cells of the goal: units switch to slot seeking (slot = deterministic offset by rank among the ids sorted ascending), the AI-150 FF-to-SLOT rule.
- **Blocker change:** `NavHash` changes, old keys simply miss; an LRU of 16 fields caps memory. A unit never enters a blocked cell (hard check in the move step), so a stale step costs a stall, never an illegal position.
- **Unreachable goal:** nearest reachable cell by a ring scan with fixed tie-break (AI-150 rule), plus a `BlockedDestination` event.
- **Occupancy and passage queue:** kept as in the oracle (cell occupancy, queue with wait 20), applied after the field direction is read, so oracle parity of congestion behaviour is the P1 target on narrow maps like the First Land passage.
- **Cost expectation (estimate, to be measured in AI-235):** a field is about 0.3 to 1 ms native and 1 to 2 ms in wasm. A mass order with one goal costs one field. The bot's worst case in AI-226 is about 20 goals per 5 s phase; AI-235 reports ms per distinct goal in the editor bench and in the browser.

### 3.3 Cell-bucket target scans

- Buckets of 4 x 4 cells (32 x 32 buckets on 128 x 128), rebuilt each tick by counting sort over alive units in id order (O(n), scratch memory outside the frame, a pure function of positions). Per-team counts allow skipping empty enemy buckets.
- A unit scans only when it needs a target (idle, advancing, or its sticky target died, left range plus 2, or a direct order arrived). Sticky target otherwise. This is the oracle's `AutoTarget` semantics, so no behaviour change.
- Scan = ring-by-ring over buckets outward from the unit's bucket, **stopping when the ring's minimum distance exceeds the best found**, using the oracle's exact `CompareSeparation` and id tie-break. This is exact, not capped, so first-land and five-race P1 parity holds. A cap of 48 candidates and the `(tick + id) % 4` stagger (AI-150 D-151-01) are **not** used in the first-land ruleset. They are a documented option of the separate skirmish ruleset (AI-248) if the browser budget needs them, and then need the RTS expert's ruling.
- The same bucket grid serves tower scans, missile hit checks, hero area abilities, retaliation and `CallDefenders`.
- Expected effect (estimate): scan cost goes from O(N^2) to O(N times k), k about 10 to 40 in a dense melee; AI-226 attributes only 9% to scans so the main win is routing. The bucket grid matters most once ranged units, towers and abilities arrive, which the slice did not have.

### 3.4 Reused from AI-150 and what Quantum changes

Reused: integer scale, 1 cell as the nav cell, Dijkstra/Dial field with fixed neighbour order, sort-by-key determinism, counting-sort spatial hash, slot seeking inside 6 cells, 20 Hz, hash every N ticks (Quantum checksum replaces it). **Not reused:** the SoA lab core (Quantum owns storage; AI-215 section 1 reopens "no ECS" and this document accepts that: the lab stays a render and budget reference only), per-tick field build budget, staggered scans by default.

Rollback at scale (AI-226 condition c): if the 1,000-unit gate fails after AI-235, the fallback is **lockstep-only above about 300 alive units** (no prediction, input delay 3 to 4 ticks), decided and measured in AI-254; it is a session setting, not a rules change.

### 3.5 Gate numbers (computed the same way by Playtester and Reviewer)

- Scenario: `ScalePlan` with 500 units per team on a 128 x 128 map, 160 s, two clients, one of them the headless browser through `Tools/web-spike.mjs`; drop the first 20 s; use `SliceMetrics` ms per verified tick.
- Pass: p95 below 25 ms **and** average below 10 ms in the browser, all three runs; 0 checksum errors; every shared checksum frame equal between Mono and wasm. The editor Mono proxy (card AI-235) must show p95 below 12 ms, because the browser ran about 1.5 to 2x slower in AI-226. A phone result stays Blocked on AI-011; the Pixel 3 value is not claimed.

## 4. Computer player and the AI-222 two-seat rules

### Decision: system on seat 1 inside the sim

| Option | Verdict |
|---|---|
| **A. `ComputerSystem` in the sim, gated by `Global.ComputerSeat1`** | **Chosen.** Parity with the oracle is tick-exact because the computer decides in the same tick phase as `ThinkComputer`. It is deterministic, replays need only human commands, and offline local mode has no rollback so its cost is paid once. Online PvP sets the flag false and the system returns at once. |
| B. Command producer outside the sim | Not chosen. A bot command reaches the sim one or more ticks later (input delay), so the P2 outcome tick would differ from the oracle. It also reads the frame from the view thread, which makes timing a hidden input. It remains the **fallback** if AI-247 measures more than 2 ms average per tick at 1,000 units (then the bot throttles to every Nth tick in a separate ruleset only). |

Design rules: the computer calls the same `SimCommands.Apply(frame, seat, command)` entry as human commands; the one place where rules live (AI-221 `FirstMatchCommands.Apply`) becomes one place in Quantum. Difficulty and tuning tables are added to `rules-export.json` first (AI-220 lists them as not covered).

### AI-222 two-seat rules carried into Quantum

1. Everything is seat-agnostic: no literal team 0, no HQ ids 1 and 7; HQ and outcome derive from a living Headquarters per seat. Seat = `PlayerRef` mapped through a global table; the sender's seat is the only seat a command may act for.
2. **Command validation in the sim, on all clients:** every id in a command must belong to the sender's seat (a forged id is rejected, counted in a rejected-commands counter, and logged). This is the AI-222 "seat 1 cannot build" lesson generalised.
3. Fog is per seat (two byte grids of 16,384 in the global). Placement, explore, attack targets, deposits and scout rules read the seat's own fog, as in AI-222 items 2 to 6.
4. `computerSeat1 = false` is the PvP default; the AI-222 replay header `nocomputer` carries over unchanged to the Quantum script player.
5. **Information limit:** every client holds both fog grids and full state, so maphack is possible (AI-215). Policy for v1: PvP is friendly and casual only, no ranked and no prizes (open decision 4). Server-side arbitration is a separate later card, not part of this port.

## 5. Re-cut cards (AI-231 and up)

Lane C = Claude agents (worktree `.tmp/quantum-claude`, branch prefix `q-c/`), Lane X = Codex (worktree `.tmp/quantum-codex`, branch prefix `q-x/`). Each card: one executing agent, one parity run, effort in the last column. "Maps" = Q-4..Q-38 labels from AI-215.

| ID | Card (AI-215 label) | Lane | Depends on | Gate (parity script / fixture key) | Effort |
|---|---|---|---|---|---|
| **AI-231** | **Sim project foundation.** `git mv` QuantumSpike to QuantumSim, one tracked folder layout, `bootstrap.ps1`, `check-hygiene.mjs`, local-mode feasibility check, asmref/`.qtn` folder check, slice parity re-run (AI-226 left it un-re-run) (Q-4 prep) | C | none | Fresh clean worktree reaches slice parity with no manual step and no AppId; `check-hygiene` passes and fails a planted GUID; slice parity equal (16/5 commands, tolerance 0); local-mode result recorded | medium |
| **AI-232** | **Parity harness v2.** Versioned summary spec (units, bank, queues, fog, buildings), scenario catalog per area, OracleRunner with computer on/off, `compare-summary` area flags, deviation register format, script player for AI-221 files (Q-P11) | X | none | The AI-221 428-command and AI-222 329-command scripts produce oracle summaries deterministically twice; compare tool passes on oracle vs oracle and fails a planted change | medium |
| **AI-233** | **Tables for all races to generated code.** Extend `rules-export.json` gaps (difficulty, computer tuning, hero constants, ability rule ids), generate `Data/*.g.cs` for five races (Q-4, Q-5) | X | AI-232 summary spec optional; AI-231 for folder | P0: table equality fixture, `table_export` pin unchanged, `--check` clean | medium |
| **AI-234** | **Maps and terrain.** All five file maps plus first-land, 128 x 128 capable, deposits, bases, terrain class; map checksum equality (Q-6) | X | AI-233 | P0 map equality with oracle for every map; a 128 x 128 synthetic map loads | medium |
| **AI-235** | **Nav core.** Flow fields (Dial), `NavHash` cache, blocker layer, cell-bucket grid, as plain dotnet library with tests, then Quantum wrapper; scale bench at 500 per team on 128 x 128 (Q-7 part, Q-10) | C | none (library); AI-231 (wrapper) | Cache-flush-every-tick checksum equal; field path equals oracle BFS step on First Land and one other map; Mono bench p95 below 12 ms at 800+ alive (browser gate follows in AI-254) | high |
| AI-236 | **Command layer.** All order families as `DeterministicCommand`, `SimCommands.Apply` shared by humans and computer, ownership validation, id-range encoding, `FailedTooBig` budget at 1,000 ids, AI-221 script player (Q-21, Q-22) | C | AI-231, AI-232 | Rejected foreign-id command identical on all clients; slice script re-run through new layer equal; 1,000-id selection sent | medium |
| AI-237 | **World, seats, economy.** Init from setup, seats and `computerSeat1`, ids, bank, population, gather three resources, deposits, drop-off, outcome from living HQ (Q-7, Q-8) | C | AI-233, AI-234, AI-236 | P1 economy script, first-land + one five-race map, both seats | high |
| AI-238 | **Construction and production.** Build placement (seat-agnostic), foundations, repair, dismiss, demolish, train queues, rally, build queue (Q-8, Q-9) | X | AI-237 | P1 build/train scripts incl. seat 1 builds (the AI-222 lift) | high |
| AI-239 | **Movement and orders.** Move, Advance, Defend, Raid, Guard, Explore, Board on fields, passage queue, slots (Q-9, Q-10) | C | AI-235, AI-237 | P1 movement script, passage congestion identical; scale bench with real orders | high |
| AI-240 | **Fog and scouting.** Per-seat fog systems, sight, explore order, placement-on-unexplored (Q-19, Q-20) | X | AI-237 | P1 fog counts equal per seat (oracle 7063/3549 style pin from AI-222) | medium |
| AI-241 | **Combat core.** Bucket targeting, melee, ranged and missiles, retaliation, `CallDefenders`, damage order (Q-11, Q-12) | C | AI-235, AI-239 | P1 combat scripts, exact hp; Defend label difference of AI-224 resolved or registered | high |
| AI-242 | **Structures in combat.** Towers, walls, siege, fortress (Q-13) | X | AI-241, AI-238 | P1 tower and wall scripts | medium |
| AI-243 | **Research, hall upgrades, progression.** (Q-17) | X | AI-238 | P1 research/hall script; AI-221 accepted rows equal | medium |
| AI-244 | **Heroes and XP, corpses.** (Q-14, Q-16) | C | AI-241, AI-243 | P1 hero script per race | high |
| AI-245 | **Abilities and ferries.** (Q-15, Q-18) | X | AI-244, AI-239 | P1 ability and ferry scripts (Board/Unload, AI-221 rows) | medium |
| AI-246 | **Replay and desync tooling.** Command-log replayer in Quantum, checksum diff tool, replay file compatible with AI-221 header (Q-Q) | X | AI-236 | Record in one process, replay in a second: checksums identical; planted tamper detected from its tick | medium |
| AI-247 | **Computer system.** `ComputerSystem` on seat 1, difficulties, hero use (AI-228 casts) (Q-33 part) | C | AI-244, AI-245 | **P2** computer-vs-computer per race pair: outcome and tick equal; AI-221, AI-222 scripts equal | high |
| AI-248 | **Skirmish ruleset.** Separate ruleset for heroes and large armies, population cap up to 500/2,000, optional scan stagger (AI-150 D-151-01 needs RTS expert ruling), 1,000-unit scenario with real rules (Q-30) | C | AI-247 | P3 invariants at 200 and 1,000; AI-009 pins untouched | high |
| AI-249 | **View seam.** `IMatchView`, Frame reader, interpolation of predicted frames, events to FX, `QuantumCommandSink` for the AI-223 queue (Q-23, Q-24; shares AI-214 b0) | C | AI-236, plus a vertical slice from AI-239 | Same scene A/B against the oracle view on the first-land fixture; frame time recorded | high |
| AI-250 | **Integration into `unity/`.** The one `git mv` of `Assets/QuantumSim/`, SDK import into the main project, manifest and asmref checks, oracle fixtures still green, build of the Web build with Quantum present (Q-25) | C | AI-249, AI-247 | Main verifier marker and all AI-009 pins byte-identical; Web build starts; CI untouched | high |
| AI-251 | **HUD and presentation on Quantum.** Selection, fog view, minimap, FX events, hero UI over Frame (Q-26) | C | AI-250 | Visual gate AI-020 and feel gate AI-021 scheduled on the same frozen candidate | high |
| AI-252 | **Offline on Quantum.** Local mode vs computer in the shipping scene, save decision (frame dump, build-hash stamp), first-land AI-009 scenario through Quantum (Q-33, Q-34) | C | AI-250, AI-247 | Offline match equals oracle P2 summary; save and resume equal hash; flag-switch back to oracle works | high |
| AI-253 | **Session and online.** Room, quick match, lobby (AI-167a3 UI), reconnect, result screen, two-client scenario matrix (Q-27..Q-29) | X | AI-250 | Two-client matrix, 0 checksum errors; forged command rejected | high |
| AI-254 | **Performance gate.** Browser 1,000 units with real rules, rollback policy and lockstep switch above about 300 units, thread settings; phone share budget recorded in MAALEPLAN (Q-30..Q-32) | C | AI-248 | Section 3.5 pass/fail; Pixel 3 stays Blocked on AI-011 | high |
| AI-255 | **Platforms.** WebGL release build, Android build, LTO and sharp-zip-lib, `runInBackground`, Android emulator run (user installs emulator) (Q-35..Q-37) | X | AI-253 | Builds join a room; emulator evidence recorded as emulator, not device | medium |
| AI-256 | **Information policy spike.** Cost and design of fog-filtered or server-arbitrated PvP (Photon server plugin, or friendly-only policy text), docs plus a measured prototype if the user wants ranked | C | AI-253 | Decision recorded with cost and work estimate | medium |
| AI-257 | **Oracle retirement.** Tag `oracle-final`, move to `unity/Oracle/`, golden files from Quantum, strip from player builds | X | AI-252 and two playtested releases | Player build size and verifier unchanged; all pins preserved | low |
| AI-258 | **Review gates.** AI-021 gameplay feel and AI-020 visual on one frozen candidate, owner/evidence/retest per blocker (Q-38) | both | AI-251, AI-254 | Blockers with owner and retest | medium |

Notes on the cut: AI-215's Q-4..Q-6 became AI-233/234, Q-7..Q-10 became AI-235/237/239, Q-11..Q-13 AI-241/242, Q-14..Q-18 AI-244/245/243, Q-19/20 AI-240, Q-21/22 AI-236, Q-23..Q-26 AI-249/250/251, Q-27..Q-29 AI-253, Q-30..Q-32 AI-248/254, Q-33/34 AI-247/252, Q-35..Q-37 AI-255, Q-38 AI-258. New: AI-231 foundation, AI-232 harness v2, AI-246 replay tooling, AI-256 information policy, AI-257 oracle retirement.

**Content gate (AI-226 condition a):** no content card AI-243..AI-245 starts before AI-235 is Done and AI-239 uses shared fields. AI-226's "start AI-235 first" is encoded as the dependency above.

### Parallel plan

- **Wave 1 (now):** Lane C AI-231 then AI-235 wrapper; Lane X AI-232, then AI-233, AI-234. The nav library in AI-235 is plain dotnet and can start in parallel with AI-231 by the same agent in a separate folder.
- **Wave 2:** Lane C AI-236, AI-237 then AI-239; Lane X AI-246 and AI-238, AI-240 once AI-237 is merged.
- **Wave 3:** Lane C AI-241, AI-244, AI-247; Lane X AI-242, AI-243, AI-245.
- **Wave 4:** AI-248, AI-249 in Lane C; AI-250 only after both lanes merged (single writer, since it is the folder move).
- **Merge rules:** one integrator (the coordinator) merges lane branches into `ai-004-first-unity-match` at wave ends; `.qtn` per-area files, registration lines append-only; each lane rebases before opening a card; no lane edits `unity/Assets/AshAndIron/Simulation/` (the oracle) or `FirstMatchRuntime.cs` except AI-249/AI-250 (one writer at a time); Lane X never touches files under `unity/Assets/` outside `Data/`.
- **Parallel hazard:** both lanes need a Unity install of the SDK per worktree and cannot open the same project at once.

## 6. Open decisions for the user

1. **Layout (section 1).** Approve rename `QuantumSpike` to `QuantumSim`, one folder, merge into `unity/` at AI-250. Recommend: yes.
2. **Second team.** Approve a Codex lane in its own worktree with the lane rules in section 5. Recommend: yes, start with the SDK-free cards.
3. **Computer in the sim (section 4).** Recommend: yes, system on seat 1; fallback is the command producer only for a skirmish ruleset.
4. **Maphack stance.** Accept friendly and casual PvP only, no ranked, until AI-256 reports. Recommend: accept.
5. **Developer seat.** The Gaming Circle terms were never resolved (AI-215). Needed before AI-253 ships to players, not before AI-231. Recommend: user reads the terms and applies for the trial seat when AI-249 is under way.
6. **Android emulator install** (AI-226 steps). Needed at AI-255. Recommend: install when convenient; Pixel 3 evidence stays Blocked on AI-011.
7. **Save policy.** Frame dump stamped with a sim build hash, old saves rejected until release. Recommend: accept.
8. **Oracle after cutover.** Freeze and keep as test-only, delete only after two playtested releases. Recommend: freeze and keep.
9. **1,000-unit scope.** Only in the skirmish ruleset (AI-248), not first-land. Recommend: yes; also accept the lockstep-above-300 fallback.

## Not verified

No Unity run, no build, no dotnet run, no cloud and no SDK contact in this assignment. All field cost figures in section 3 are estimates. The AI-226 numbers are quoted from its report, not re-measured.

### AI-230 / Game Architect
- Status: Done
- Completed: Layout and git hygiene decision, parity tiers, flow-field and bucket-scan design for 128 x 128 and 1,000 units, computer player and two-seat rules, 28 re-cut cards (AI-231..AI-258) with lanes, dependencies and gates, 9 open decisions.
- Decisions and files changed: only `docs/team/ai-230-quantum-port-architecture.md`.
- Validation and results: docs reading only (AI-215 plan and checkpoints, spike README and file list, AI-150, oracle `FirstMatchPath.cs`); `grep` found no AI-23x IDs in backlog or checkpoint. No AppId or `_sdk` file opened. No commit.
- Remaining work or blockers: coordinator writes AI-231..AI-258 into the backlog; developer seat terms and Android emulator are user actions; local-mode and asmref feasibility are unverified until AI-231.
- Recommended effort for next assignment: medium for AI-231 and AI-232, high for AI-235.
- Exact next action: coordinator adds the cards to `backlog.md`, then dispatches AI-231 (Lane C), AI-232 (Lane X) and AI-235 library part (Lane C, separate folder) in separate worktrees.

## AI-235 library checkpoint (2026-12-17, Lane C, Game Coder)

Status: library part Done; the Quantum wrapper is NOT in this part (waits for AI-231). Branch `q-c/ai-235-nav-core`, worktree `.tmp/quantum-nav-20261217` (from a1f9bea, not pushed). Files only under `unity/QuantumSim/NavCore/`: `NavCore.csproj` (netstandard2.1, no packages), `src/{BlockerLayer,FlowField,FlowFieldCache,TargetGrid}.cs`, `tests/{NavCore.Tests.csproj,Program.cs,ScaleSim.cs}` (net5.0 console runner that links `unity/Assets/AshAndIron/Simulation/*.cs` read-only, like OracleRunner). No float or double, no SDK, no AppId.

SDK used: dotnet 5.0.401 (`dotnet build/run -c Release`); the machine also has 3.1.402. Run: `dotnet run -c Release --project unity/QuantumSim/NavCore/tests/NavCore.Tests.csproj` (about 30 s, prints `NAVCORE_TESTS_SUCCEEDED checks=31`), bench: `... -- bench 500 2400 [octile]`.

API sketch (namespace `AshAndIron.NavCore`):
- `BlockerLayer(w, h)`: byte mask per cell (bit c = class c may stand there); `SetMask/SetPassable/Passable/CanStep`; `NavHash` (ulong) = order-independent sum of a mix of (cell, mask), incremental, restores when content restores, no counter.
- `FlowFieldCache(capacity, NavCosts)`: `Get(layer, goalX, goalY, cls)` returns an immutable `FlowField` keyed by (goal, class, NavHash); `Flush()`, `Builds`, `Hits`. Dial bucket queue builder (no heap, circular buckets, any positive step costs), full-map build, no early exit. Cache lives outside any frame; LRU by access stamp affects time only.
- `FlowField`: `CostAt(x,y)` (-1 unreachable), `NextStep(layer, x, y, filter, out nx, out ny)` with a struct `ICellFilter` for occupancy; oracle rule (goal-sign step first, then N, W, E, S, NW, NE, SW, SE, strict lower wins, stay when no progress).
- `TargetGrid(w, h, teams)`: 4x4 cell buckets, `Rebuild(NavTarget[] items, n)` counting sort, `FindBest(x, y, ownTeam, filter, maxDist2, out index)` ring search with `Separation.Compare` (the oracle's CompareSeparation with radius passed directly) and lowest-id tie-break, exact early exit (ring/bucket lower bound strictly worse than best).

Results (one run, Release, Windows i7-class laptop, dotnet 5.0.401):
- Hash: order independent, restores on revert, dimensions included.
- `Separation.Compare` equals the oracle `CompareSeparation` in 40,000 cases over 10 kinds.
- First Land: 876,096 (goal, start) pairs: field step equals `FirstMatchPath.NextStep`, cost equals `FirstMatchPath.Distance`, and steps with a blocked predicate equal the oracle (0 differ).
- Other maps (all five map files): octile 1000/1414 field cost equals `FirstMatchNav` A* cost on 480 pairs per map (0 differ), walking the field reaches the goal at the optimal cost, and a hop-cost field step equals a test-local copy of the oracle BFS (the copy is first proven equal to `FirstMatchPath` on First Land). The real oracle BFS exists only for First Land, so the "other map" step check uses that validated copy.
- Ring search equals brute force with the oracle ranking (6,000 queries incl. ties, hidden items, ranges, 4 map sizes).
- Flush: 700-tick scripted scale run (120 per team, moves, group goals, blocker changes, scans, fights): cache flushed every tick gives an equal checksum on every tick to a warm cache (builds 284 warm vs 13,253 cold); a capacity-1 cache equals at tick 120.
- Bench (500 per team, 128x128 synthetic map with rocks and moving 4x4 blockers, 869..1000 alive, 2,400 ticks, first 400 dropped, grid rebuild + scans + routing + occupancy, 20 group goals per team per 100 ticks, blocker change every 150 ticks): hop costs avg 0.81 ms, p95 0.37 ms, p99 34.5 ms, worst 69.5 ms; octile 10/14 avg 0.63, p95 0.30, p99 29.3, worst 45.3. Split per tick (hops): grid 0.03, scans 0.08, routing 0.66 of which field builds 0.56. Field build: 1.10 ms per distinct goal (hops), 0.87 ms (10/14), 128x128. Target p95 below 12 ms: PASS. The Quantum wasm factor (about 1.5 to 2x, AI-226) does not change that verdict for p95.

Findings and open issues:
1. **Oracle costs are hop counts, not 10/14.** `FirstMatchPath` BFS counts every step (diagonal too) as 1; `FirstMatchNav` uses 1000/1414. Section 3.2's 10/14 would change First Land steps. `NavCosts.Hops` is the parity setting for the first-land ruleset; `Octile10` is available. The architect should pin which one the skirmish ruleset uses.
2. **Burst ticks.** p95 is tiny but p99 is 29 to 35 ms and the worst tick 45 to 70 ms (50 ms is the whole 20 Hz budget): a new group phase or a blocker change makes about 40 fields stale in the same tick (all units query within three ticks). Cost is bounded by distinct goals, as designed, but one placed building invalidates every field. Options for a later card: finer invalidation (a field only depends on a changed cell if that cell was reachable/used), fewer goals per phase, or field build in an incremental-repair form. Not a budget in the step (that would desync).
3. **Cache capacity must exceed the distinct goals in flight**: with 32 slots and 40 live goals LRU thrashed cyclically (8,119 builds in 1,500 ticks vs 284 with 64). Wrapper should size it at 64 or more.
4. Deviations from section 3.1 text: cost array is `int` not `ushort` (64 KB per field instead of 32 KB; a hop or 10/14 field on 128x128 would fit `ushort` unless a maze exceeds 65,535), and no stored direction byte (the step is read from neighbour costs, exactly as the oracle, so dynamic occupancy filters work). Goal footprint seeding is a single cell for now.
5. Not covered: `TargetGrid` needs the caller to supply eligibility (alive, visible) through the filter and radii through `NavTarget`; no cell-radius query yet for towers or area abilities (same grid, to be added with AI-241).

Exact next action: AI-231 finishes the QuantumSim rename; then the AI-235 wrapper card (Quantum components for per-unit goal cell, global blocker array feeding `BlockerLayer`, a static `FlowFieldCache` outside the frame, and the same flush-every-tick checksum gate on real Quantum frames) merges `unity/QuantumSim/NavCore` into the sim project; coordinator merges branch `q-c/ai-235-nav-core`.

## Ruling note (coordinator, 2026-12-17): diagonal cost

[AI-262 ruling 1](ai-262-gameplay-rulings.md) supersedes the "10/14" assumption in this doc. Every map in the Quantum skirmish ruleset uses **hops**, the same as First Land: each of the 8 steps costs 1, and the corner rule is kept. This matches the oracle BFS and `Walk`, which moves one cell per Pace in any direction.

The nav wrapper (AI-235 part 2) uses `NavCosts.Hops`. Octile costs would also need a change to `Walk` timing, so they remain a future flagged ruleset.

## AI-231 checkpoint (2026-12-17) / Game Coder (Lane C)

- Status: Done (branch `q-c/ai-231-foundation`, commit `29d9177`, rebased onto `origin/ai-004-first-unity-match` 03d2896, not pushed).
- Done: `git mv QuantumSpike -> QuantumSim`. `Assets/QuantumSim/{Simulation,Data,Editor,Harness,View}`: the 30-unit slice stays under `Simulation/Slice/` (regression for `Parity/ai-224.replay`), generated tables in `Data/` (own asmref), spike client and scale plan in `Harness/`, `View/` empty. `Assets/QuantumBootstrap/Editor/SdkImport.cs` (no asmdef, compiles before the SDK exists). New: `Tools/bootstrap.ps1`, `Tools/parity.ps1`, `Tools/check-hygiene.mjs`, local-mode probe (`Harness/LocalModeProbe.cs`, `Editor/LocalModeProbeEntry.cs`). The spike `OracleRunner` and `compare-summary.mjs` were dropped; parity uses Codex's AI-232 `OracleRunner` three-path legacy mode and `compare-slice-legacy.mjs`; `import-rules.mjs` reads `Parity/ai-224.extras`. `.gitignore`: `/*.csproj`, `/*.sln` (so tool csprojs are no longer ignored), `.utmp/`, `build/`.
- Fresh-checkout gate: a fresh `git worktree` of the branch with only `bootstrap.ps1 -SkipParity` then `parity.ps1`, no manual step, no AppId file: import 286 s, user files 103 s, codegen 26 s, ConfigureSim 48 s, total 467 s, then parity `PARITY_EQUAL` (120 blocks, 0 diffs, tolerance 0, 16 accepted / 5 rejected, final tick 1200 team0 16/1/1/3605/20/15 team1 13/0/0/580/110/60). Worktree removed afterwards.
- Hygiene: `check-hygiene.mjs` passes (1322 tracked files) and fails on a planted dashed-GUID file (`HYGIENE_FAILED`, file and line only); grep of the commit for the AppId value: 0 hits (pattern file passed to `git grep -f`, never printed).
- Local mode (no AppId, no Photon connection): `DeterministicGameMode.Local` runs the slice: `LOCAL_MODE_OK mode=Local tick=100 units=11 network=False` (editor play mode on the SDK scene, `QuantumRunnerLocalDebug`, two spawn commands via `SendCommand`). The FrameEmulator fallback is not needed. Not measured: local mode in a Windows/WebGL player build.
- `.qtn` outside the asmref folder: a probe `.qtn` in `Assets/QuantumBootstrap/Probe/` (no asmref) was picked up by `QuantumCodeGenQtn` and generated into `Assets/QuantumUser/Simulation/Generated/Quantum.CodeGen.Core.cs`. The codegen finds `.qtn` anywhere under `Assets/`; per-area `.qtn` files need no asmref folder. Probe removed.
- asmdef/asmref: two asmrefs to `Quantum.Simulation` (`Simulation/` and `Data/`) compile; Editor and Harness asmdefs reference `Quantum.Simulation` and `Quantum.Unity` fine. The main-project case (no asmdefs, `Assembly-CSharp`) is still unverified: AI-250.
- SDK facts found during bootstrap (all handled in the scripts): (1) our two tracked registration files must be hidden during the SDK import and the codegen, they do not compile without `Quantum.Simulation`; (2) the SDK Hub popup loops forever under `-nographics` on a fresh import: `QUANTUM_DISABLE_HUB_POPUP` is now in `ProjectSettings.asset` (Standalone, Android, WebGL); (3) importing the SDK reloads the domain so `importPackageCompleted` handlers are lost: `SdkImport` polls via `SessionState`; (4) `InstallAllUserFiles` does not exit on a fresh project, the watchdog stops Unity after its output files exist; (5) the codegen log marker is `Finished Qtn CodeGen` (LogVerbose is off).
- Open: `PHOTON_REALTIME_5_OR_NEWER` and `QUANTUM_DISABLE_HUB_POPUP` define changes are committed in `ProjectSettings.asset`; Unity touches `ProjectAuditorSettings.asset` on first open (cosmetic, not committed). SDK package lookup: `-SdkPackage`, `ASHIRON_SDK_DIR`, `C:\projects\_sdk\`, then `<repo>\.tmp\quantum sdk\`.
- Exact next action: coordinator merges `q-c/ai-231-foundation` into `ai-004-first-unity-match`; Lane C then starts the AI-235 Quantum wrapper (NavCore library is already in `unity/QuantumSim/NavCore/`) and AI-236 in a worktree that runs `bootstrap.ps1` first.

## AI-236 checkpoint (2026-12-17) / Game Coder (Lane C)

- Status: Done (branch `q-c/ai-236-command-layer`, commit `3527237` on `dfb899c`, worktree `.tmp/quantum-spike-20261215`, not pushed).
- Files (all under `unity/QuantumSim/Assets/`): `QuantumSim/Simulation/Commands/{Commands.qtn, SimOrder.cs, SimCommands.cs, SimCommandSender.cs, SimScript.cs}`, `QuantumSim/Editor/CommandLayerTest.cs`, edits to `Simulation/Slice/SliceSystem.cs` (routes `OrderCommand`), `Editor/SliceParity.cs` (parity script now played through the layer), `Harness/SpikeClient.cs` (`-spikeLayer 1` scenario), one line plus comment in `QuantumUser/Simulation/CommandSetup.User.cs`. `SystemSetup.User.cs` untouched (the slice system hosts the dispatch until AI-237 splits it).
- Families covered: all 20 oracle `MatchCommandKind`s exist in `SimKind` (same names and order, so AI-221 scripts read unchanged) as one `OrderCommand : DeterministicCommand` (several per tick, applied in send order). Rule bodies exist only for the slice: Issue/IssueGroup Move, Attack, Gather, Stop and Build Barracks. Every other kind or extra passes validation and is rejected with `not_yet` (counted in `NotYetRejected`, hashed). AI-237+ replace the `not_yet` branches one family at a time.
- `SimCommands.Apply(frame, seat, SimOrder)` is the single entry (an overload takes an actor view); the computer system calls it unchanged. Checks in order: seat 0/1, kind range, id count (max 1,200), ids present when the kind needs them, ownership, then the rule. Ownership: a live id of another seat rejects the whole command (`foreign_id`, `ForeignRejected`). Ids that do not exist (dead or never created) are not foreign: a single order rejects as `no_unit`, a group skips them, as the oracle does. A command that fails to decode becomes a `bad_kind` rejection. Every layer rejection updates `RejectHash` (rolling hash over tick, seat, kind, reason code, first offending id) and the last-event fields in the frame global, so a rejection that differs between clients changes the checksum.
- Encoding: flags byte, kind byte, present fields as zigzag varints, extra text, ids as runs of consecutive ascending ids (order kept). Measured: 1,000 consecutive ids = 15 bytes, 1,000 descending ids = 2,012 bytes; the SDK 3.1 command stream capacity is 8,192 bytes (usable 8,190). `SimCommandSender.Send` splits IssueGroup/Dismiss id lists in halves (same tick) if a command exceeds the budget or `AddCommand` returns `FailedTooBig`; checked with a 500-byte budget (1,000 descending ids go out as parts, all applied). A split group forms its slots per part.
- `SimScript` parses AI-221 `AIREPLAY 1` files and feeds the rows of a tick to a sink (`SliceParity` uses it with `emulator.AddCommand`).
- Validation:
  - `CommandLayerTest.Run` (two FrameEmulators, commands go through the real `DeterministicCommandSerializer`, checksum compared every tick): `AI236_COMMAND_LAYER_OK checks=120`, exit 0. Covers 3 accepted, 6 rejected (3 foreign: forged group, mixed own+foreign group, forged build; 1 not_yet; 1 invalid kind; 1 nonexistent ids), 1,000 units of seat 0 moved by the 1,000-id selection and not stopped by the forged Stop, equal reject record on both instances.
  - Slice parity through the new layer: `Tools/parity.ps1` -> `PARITY_EQUAL`, 120 blocks, 0 diffs, tolerance 0, final tick 1200 team0 16/1/1/3605/20/15 team1 13/0/0/580/110/60 (same as AI-231).
  - Photon Cloud EU, two Windows clients (Mono dev build, 1 Unity batch build ~ 170 MB, room `ai236-layer-*`, 75 s, AppId read only by `SpikeBuild`, never printed): seat 0 sent two 1,000-id selections (15 and 2,012 bytes, one command each, `parts=1`), seat 1 sent a forged group, a mixed group, a forged build and a valid group. Both clients log `LAYER_STATE ... accepted=3 rejected=4 foreign=3 notYet=1 invalid=0 rejectHash=A2D83984 last=tick62/seat1/kind2/id4`, `CHECKSUM_ERROR` 0 (76 and 77 checksums), exit 0 on both. Rejection record identical on all clients.
  - `check-hygiene.mjs`: `HYGIENE_OK files=1328`; `git show --stat HEAD` lists no SDK, Builds or PhotonServerSettings.
- Notes and open issues:
  1. New `.qtn` file needs a codegen on an existing worktree: `bootstrap.ps1 -SkipParity -ForceCodegen` (done here; a fresh bootstrap does it automatically). The `.qtn` uses a second `global { }` block, which Quantum merges.
  2. The parallel nav wrapper (AI-235) will also add `global` fields and `SystemSetup.User.cs` lines; no conflict in this commit (only `CommandSetup.User.cs` lines appended).
  3. `Reject()` is called with the counter increment as an argument expression (`f.Global->X++`); it works but is a style smell, fine to tidy in AI-237.
  4. The oracle's `MatchCommand` has no per-kind result for `IssueGroup` skipping dead ids in the slice; slice IssueGroup accepts if any id accepted, `no_unit` otherwise.
  5. `ProjectSettings.asset` and `UnityConnectSettings.asset` in the worktree are modified by the build (not committed).
- Exact next action: coordinator merges `q-c/ai-236-command-layer`; then AI-237 (world, seats, economy) replaces the `not_yet` branches for gather/economy kinds in `SimCommands.Apply` and splits the order dispatch out of `SliceSystem` into a `CommandSystem` registered in `SystemSetup.User.cs`.

## AI-235b wrapper checkpoint (2026-12-17, Lane C, Game Coder)

Status: Done. Branch `q-c/ai-235b-nav-wrapper`, commit 3f2ce09 (worktree `.tmp/quantum-nav-20261217`, from dfb899c, not pushed). Costs are hops (`NavCosts.Hops`, AI-262 ruling 1).

- **Integration (no copies):** the six NavCore sources moved with `git mv` from `NavCore/src` to `Assets/QuantumSim/Simulation/Nav/Core/`. The existing asmref there compiles them into `Quantum.Simulation` (namespace `AshAndIron.NavCore`, no changes needed); `NavCore.csproj` now links them (`..\Assets\QuantumSim\Simulation\Nav\Core\*.cs`), so the dotnet tests (37 checks, `NAVCORE_TESTS_SUCCEEDED`) and Quantum build the same files. Anyone editing NavCore sources must edit them at the new path.
- **Quantum side** (`Simulation/Nav/`): `Nav.qtn` = component `NavAgent {GoalX, GoalY, Class}` (added to every walker, set by the routing step) and `global NavMask[16384]` bytes (bit c = class c passable; filled from the map in `InitWorld`; 16 KB frame state as sized in section 3.1). `NavWorld` = static glue: `Begin(f, w, h)` mirrors the frame bytes into a `[ThreadStatic]` `BlockerLayer` at the start of every Update (NavHash derives from content, so a rollback needs nothing); `SetMask` is the one writer of blockers (frame first, layer follows); `Field(goalX, goalY, cls)` goes through one static `FlowFieldCache` (capacity 128, lock-guarded, outside the frame). No change to the two registration files (the slice system already registered).
- **Slice:** `SliceSim.NextStep` and `Distance` (TryBuild) use field steps with the oracle occupancy filter (`WalkFilter : ICellFilter`); per-unit BFS removed from routing. `ApproachCell` still runs its own BFS from the unit (distance from the unit, not to a shared goal; not a field use case, shows as the remaining `attack` cost).
- **Gates:** slice parity `PARITY_EQUAL`, 120 blocks, 0 diffs, tolerance 0, final tick 1200 equal. Flush gate `NavFlushGate` (`AshAndIron.QuantumSpike.Editor.NavFlushGate.Run`): AI-226 bot at 100 per team, 1200 ticks, plus a 2x2 blocker toggled in the frame every 60 ticks; two runs on `FrameEmulator` real frames (warm cache vs cache flushed at the start of every tick), `Frame.CalculateChecksum()` compared every tick: `NAV_FLUSH_GATE_OK ticks=1200 checksums=1200 differing=0 warmBuilds=504 coldBuilds=2969`.
- **Scale** (editor Mono, FrameEmulator, Windows, `SliceScaleBench`, 500 per team, up to 1,011 alive, 1200 ticks, first 20 dropped; same machine, before = commit dfb899c): before avg 9.90 / p95 29.7 / p99 66.8 / max 85.6 ms; after avg 4.11 / p95 10.8 / p99 19.0 / max 31.7 ms (AI-226 recorded 12.7 / 37.6). Per-tick split after: move 1.76, attack 0.75, gather 0.34, idle 0.75. 100 per team: avg 0.31 / p95 0.98. State bytes at 500: 15,441 (was 12,682). Single run each; the map is the 36x26 slice map, so 128x128 behaviour is still the NavCore bench's (AI-235 library checkpoint). Not run on Photon EU or wasm.
- **Open:** (1) `idle`/Move `StrikeInReach` and `AutoTarget` are still O(n) per unit (TargetGrid not wired; AI-241). (2) `ApproachCell` BFS per pursuing unit. (3) Rules use the static `Passable` for orders and placement; only routing reads `NavMask`, so a dynamic blocker does not yet reject a Move order into a blocked cell (needs the AI-239 order rules). (4) `NavFlushGate` writes blockers from outside the sim between steps; a command-driven blocker change comes with the building cards. (5) New `.qtn` needs `bootstrap.ps1 -ForceCodegen` in each worktree.
- Exact next action: coordinator merges `q-c/ai-235b-nav-wrapper` (after `q-c/ai-236...` if it touches the same setup files, both append-only); AI-239 then uses `NavWorld.Field` for Move/Advance/Defend and wires `TargetGrid`.

## AI-237 checkpoint (2026-12-17) / Game Coder (Lane C)

- Status: Done (branch `q-c/ai-237-world-economy`, commit `8cb831f`, rebased onto `origin/ai-004-first-unity-match` dae09e7, worktree `.tmp/quantum-spike-20261215`, not pushed).
- Real now: world init from `RuntimeConfig` (second partial `Simulation/World/RuntimeConfig.World.cs`; the SDK's `RuntimeConfig.User.cs` is untracked): First Land (`NewMatchCore` roster, ids 1..11, population 5/4, next id 12) and the five file maps (`NewSkirmish`: 9 units per seat, ids 1..20, spawn search, population 9/9, next id 21), seats and races (all five), `computerSeat1` flag (stored, no computer yet), bank, population counters, settings (cap, starting, stock, workers). Gather of gold, wood and stone: work ticks 42/48/60, loads 25 with the race hooks (Dwarf stone 29, Undead 23), finite stock per deposit (`WTaken` frame dictionary), exhausted deposits and the next-candidate choice, worker limits (Rank), tapped deposits (Cooldown key), group standing cells, drop-off at the Hall, Return, Stop, single Move, the walk with the passage queue, outcome from the living Hall per seat (Victory/Defeat/Draw, tick stops, orders refused). Commands: `SimCommands.Apply` now takes a world or slice actor view; `CommandSystem` (new, registered first in `SystemSetup.User.cs`, `// AI-237`) dispatches OrderCommand and the legacy SliceCommand; `WorldSystem` steps; `SliceSystem` only steps and skips world matches. World rules follow the oracle for groups: any missing, dead, foreign or Hall id refuses the whole command (the slice convention "skip dead ids" is slice-only).
- Routing: shared hop flow fields through `NavWorld.Field` (AI-235b), NavMask initialised per map in `InitWorld`; no per-unit BFS. A private terrain-only flood (`WorldNav.Field`) runs once per map to order deposit lists, never for movement.
- Finding (affects AI-239 and ruling 1): on the five file maps the oracle's `MapTerrain.NextStep` takes the AI-137 A* route (`FirstMatchNav.FindPath`, costs 1000/1414) as the step when that cell is free, and only then the hop BFS rule. AI-262 ruling 1 says `FirstMatchNav` is not wired into movement; it is (MapTerrain.RouteStep). `WorldNav` ports the route step exactly (A* with the oracle's heap order and NearestOpen) and the file-map scripts are equal at tolerance 0 with it. First Land uses the hop field alone. A future ruleset that drops the route step would diverge from the oracle on file maps.
- Data moved: `RulesTables.g.cs`, `MapTables.g.cs`, `TerrainMap.cs` are now in `Assets/QuantumSim/Data/` (git mv; MapCheck/RuleTableCheck csprojs and `generate-rule-tables.mjs` paths follow; both checks re-run clean).
- Still `not_yet` (rejected and counted): Build and every construction family, Train and queues, Repair, Demolish, Dismiss, upgrades, research, rally, hero and ability casts, wall lines (AI-238, 243..245); group Move, Advance, Retreat and slots, Explore (AI-239, 240); Attack and any combat (units never strike; scripts keep armies apart) (AI-241). Fog is a stub: `WorldFog.Unexplored` is false, which only matters with `settings.workers > 0` and a second deposit candidate (AI-240). Drop-off is the Hall only (Settlement with AI-238). Quantum summary emits empty `queues` and `fog`; compare only match, units, bank, buildings.
- P1 parity (`Tools/world-parity.ps1`, oracle `--computer=off`, areas match,units,bank,buildings, tolerance 0): `p1-economy-first-land` 151 blocks 0 diffs (20 accepted, 7 rejected, passage crossing, all three resources, both seats); `p1-economy-ashford` (Dwarf vs Undead, two human seats, stock 60/0/60, tapped and exhausted deposits) 241 blocks 0 diffs (13/4); `p1-economy-pinewatch` (Elf vs Orc) 151 blocks 0 diffs (11/0). Deviation register: no new deviation (row "AI-237 none" in `Parity/README.md`).
- Other results: `WorldEconomyTest` `AI237_WORLD_ECONOMY_OK checks=728` (starts of six maps and race pairs, load hooks, forged id, outcomes Victory/Defeat/Draw, two clients equal checksums for 600 ticks with the cache flushed every tick on one of them); slice `Tools/parity.ps1` on the rebased tip: `blocks=120 diffs=0 ... PARITY_EQUAL` / `PARITY_OK`, final tick 1200 team0 16/1/1/3605/20/15 team1 13/0/0/580/110/60; `CommandLayerTest` and `NavFlushGate` exit 0; `check-hygiene.mjs` `HYGIENE_OK files=1387`; commit has no SDK, Builds or PhotonServerSettings files. Environment: Unity 6000.6.5f1 batch, FrameEmulator, dotnet 5.0.401 OracleRunner, no AppId, no cloud.
- Open: the oracle's hop-versus-octile ruling needs the route-step finding above; `SimCommands` `Reject(.., counted)` style smell kept; `NavAgent` is not attached to world units yet (AI-239 wires it when group goals arrive).
- Exact next action: coordinator merges `q-c/ai-237-world-economy`; Lane X starts AI-238 (construction and production) and AI-240 (fog, replaces `WorldFog`) on this world; AI-239 reads the route-step finding.

## Ruling note addendum (coordinator, 2026-12-17, after AI-237): route step on file maps

AI-237 found that the oracle does wire `FirstMatchNav` into movement. On the five file maps, `MapTerrain.NextStep` takes the A* route step (costs 1000/1414) when that cell is free, and only falls back to the hop rule otherwise. First Land uses hops alone. The Quantum port follows the oracle, because parity is the gate: `WorldNav` ports the route step exactly, and AI-239 keeps it. Shared hop fields serve group goals and the fallback. Whether the skirmish ruleset should later drop the route step (it would match the TS reference more closely, but would diverge from the oracle) is a future flagged ruleset and is not decided now.

## AI-239 checkpoint (2026-12-17) / Game Coder (Lane C)

- Status: Done (branch `q-c/ai-239-movement-orders`, commit `3d4f5e6` on `d8fa3bc`, worktree `.tmp/quantum-spike-20261215`, not pushed).
- Real now: single and group Move, Advance and Retreat with the oracle formation slots (free open cells within 4 path steps of the destination, ranked by path, squared distance, y, x; nearest unit by path takes the nearest slot; a group larger than the free slots is refused `no_room`, so at most 81 units per order), slot sharing between groups (a friendly Move or Advance target blocks a slot), group refusal as a whole (duplicate, foreign, Hall, building, `blocked_destination`, `no_headquarters`), passage queue for Advance as well as Move, Advance ends Idle at its cell, Raid route walk (First Land y 13 through x 24, 19, 14, 9; file map: to the enemy Hall base within 3 cells, then holds), `NavAgent` on every world walker (set by Spawn, goal and land class written by the routing step). Routing is the shared `NavWorld.Field` hop field plus the oracle A* route step on the five file maps (WorldNav, unchanged). `OpenCell` (static map and the frame's `NavMask` land bit) rejects Move and Advance orders and excludes slots; the oracle has only the static rule, so today both agree (a blocker written by AI-238 into a building cell would also refuse orders onto it, which the oracle does not: decide then).
- Files: new `Simulation/World/WorldMove.cs` (partial `WorldSim`), `Editor/WorldMoveTest.cs`, `Editor/WorldScaleBench.cs`, `Parity/gen-p1-movement.mjs` + three `p1-movement-*.replay` and `.expected.jsonl`. Edits, each marked `// AI-239`: `WorldSim.cs` (class `partial`, `Actors.Agent`, Spawn adds NavAgent, Issue/IssueGroup dispatch, Walk Idle rule and Advance queue, Step loop), `WorldNav.cs` (bench diagnostics counters and a bench-only `SkipRouteStep`), `NavWorld.cs` (`CacheCapacity` 128 to 1280), `SimScript.cs` and `WorldParity.cs` and `Tools/OracleRunner/Program.cs` (test-only `spawn <seat> <Role> <x> <y>` header rows: extra units at tick 0 on both sides), `world-parity.ps1` (`p1-*.replay`), `Parity/README.md`. `Defend` and `Guard` need no rule body: Defend is set only by retaliation (AI-241), Guard only by the computer (AI-247).
- Gates (one final run on the committed code; Unity 6000.6.5f1 batch, FrameEmulator, dotnet 5.0.401 oracle, no AppId):
  - `world-parity.ps1`: `p1-economy-first-land/ashford/pinewatch` 151/241/151 blocks 0 diffs; `p1-movement-first-land` 181 blocks, `p1-movement-ashford` 261, `p1-movement-pinewatch` 241, all `diffs=0 PARITY_EQUAL`; `WORLD_PARITY_OK scripts=6`. First Land script: groups of 12 and 10 cross the passage, up to 13 units inside it and held strides recorded in the oracle summary (queue identical). Ashford and Pinewatch exercise the A* route step with 17 to 60 unit groups.
  - `parity.ps1`: `blocks=120 diffs=0 ... PARITY_EQUAL`, final tick 1200 equal. `WorldEconomyTest` `AI237_WORLD_ECONOMY_OK checks=728`, `CommandLayerTest` `AI236_COMMAND_LAYER_OK checks=120`, `NavFlushGate` `NAV_FLUSH_GATE_OK ticks=1200 checksums=1200 differing=0`, new `WorldMoveTest` `AI239_WORLD_MOVE_OK checks=2112` (NavAgent goal, blocked cell refuses Move/group Move/Advance and is no slot, not_yet counts, Raid routes, two clients with the cache flushed every tick equal checksums for 700 ticks of each movement script). `check-hygiene.mjs` `HYGIENE_OK files=1387`; commit has no SDK, Builds, PhotonServerSettings, ProjectAuditorSettings or `.logs`.
- Bench (editor Mono, Windows, FrameEmulator, Twinmere Basin, 500 Blades per team, 1,020 alive, groups of 64 re-ordered every 100 ticks by real IssueGroup Move/Advance, 1,200 ticks, first 20 dropped, one run each): oracle-exact (A* route step on): avg 25.8, p50 0.97, p95 119.6, p99 180.3, worst 274.5 ms; field builds 6,027, 235,998 route-step calls costing 27.4 s of the 31 s run. Bench-only hop-field-only (`-benchNoRoute 1`, NOT oracle parity on file maps): avg 5.12, p50 1.10, p95 16.9, p99 80.7, worst 117.4 ms. First run with cache capacity 128: 117,407 builds, avg 53.1 ms. The 12 ms p95 target is NOT met with oracle parity.
- Findings and deviations: (1) The oracle's per-step A* route step on file maps is 88% of the cost at 1,000 walkers; it cannot be memoised across steps without risking tie differences. Dropping it (hop field only, the AI-262 ruling 1 reading) gives avg 5.1 ms but diverges from the oracle on file maps: a flagged skirmish ruleset decision for the architect. (2) Oracle slots give every unit its own goal cell, so 1,000 walkers need about 1,000 fields: cache capacity 1280 (about 28 KB per field on a 112 x 64 map, 64 KB on 128 x 128, so up to 80 MB; too much for wasm: needs the FF-to-SLOT rule of section 3.2, a ruleset change). (3) Burst ticks after an order wave remain (p99 80 ms even without the route step). (4) Stubs: target acquisition for Advance/Raid/Defend (needs sight and combat), `SeatSeesCell` is always true (a hostile on a slot cell blocks it even in fog; AI-240 replaces it), no Elf ambush, no Troop Speed (AI-243). A hostile combat unit within 3 cells of an Advance diverges until AI-241; the scripts avoid contact. (5) No `TargetGrid` wiring (not needed for movement; AI-241). (6) Groups above 81 units refused as in the oracle: the skirmish ruleset needs a larger slot radius (AI-248). (7) Raid and Guard have no command, so Raid is checked by `WorldMoveTest`, not by oracle parity.
- Still `not_yet`: Explore (fog, AI-240), Board and Unload and ships/Transport/Warship orders (AI-245), Attack and combat (AI-241), Build, Train, Repair and the construction families (AI-238), research, heroes, abilities.
- Merge note: Codex AI-238 edits the same world files; my `WorldSim.cs` edits are small marked lines (class `partial`, `Actors.Agent`, Spawn, Issue, IssueGroup, Walk, Step). AI-238's trained units must go through `WorldSim.Spawn` to get a NavAgent.
- Exact next action: coordinator merges `q-c/ai-239-movement-orders` (after or with AI-238, resolving the `WorldSim.cs` hunks), then decides between the oracle-exact route step and a flagged hop-only skirmish ruleset before the AI-254 performance gate; AI-241 (combat) starts next in Lane C.

## AI-278 nav ruleset decision (2026-12-18)

Game Architect, docs only. No code, no measurement run in this session: every number marked "estimate" is derived from the AI-235 and AI-239 measurements above and must be measured by the card that implements it.

### Recommendation

**Option (b), with one refinement.** Add a flagged `NavRuleset` to the match setup: `Oracle` (First Land, AI-009 and every oracle-parity script, exactly as today) and `Skirmish` (all PvP and all large-army matches). `Skirmish` drops the A* route step, uses only shared hop fields (AI-262 ruling 1), and applies the section 3.2 FF-to-SLOT rule: one field per group goal, units sorted by that field's cost, a short local step into the slot. Parity for `Skirmish` is gated by P3 invariants, a bounded-divergence gate against the oracle, and Quantum-vs-Quantum golden files. The route-step code stays in the build behind the `Oracle` flag. The flag is part of the checksummed frame and of the room properties, so two clients cannot disagree on it.

### 1. Options

- **(a) Oracle exact everywhere.** The A* route step with per-unit slots, as AI-239 ported it.
- **(b) Flagged `Skirmish` ruleset.** Hop fields only, FF-to-SLOT, oracle kept for First Land.
- **(c) Other deterministic options considered:**
  - (c1) An octile (1000/1414) shared field instead of A*. The AI-235 library already proved the field cost equals the A* cost on 480 pairs per map, so the path shape stays closest to the oracle. It is the same cost as a hop field. It is kept as a **parameter of (b)** (`NavCosts.Octile`), not a separate ruleset. `Walk` still moves one cell per Pace, so octile costs change only which route is picked, not speed.
  - (c2) Memoising the route step per (unit, goal). Rejected: AI-239 finding 1 says it cannot be memoised across steps without tie risk, and per-unit goals still need about 1,000 entries.
  - (c3) Capping A* work per tick or building fields lazily with a budget. Rejected by section 3.1 point 1: state-dependent budgets desync after rollback.
  - (c4) Hierarchical pathfinding (HPA*). Rejected as over-scoped: a new algorithm, a new parity story, and no evidence it beats shared fields at 16,384 cells.

### 2. Comparison

| | (a) Oracle exact | (b) Skirmish ruleset (recommended) | (c1) as parameter of (b) |
|---|---|---|---|
| Paths | A* octile route per step, per-unit slot goals | Shortest in hops, diagonal preferred on ties, around obstacles may hug walls differently. Open ground: same as the oracle | Octile-shortest, closest to the oracle shape. Ties can still differ |
| Congestion | Units of a group fan out to different cells early | A group shares one field, so it streams down the same lane and queues harder at a choke. The passage queue (wait 20) and occupancy are unchanged. Arrival blob is then spread by slot seeking inside the radius | As (b) |
| Fairness | Equal for both seats | Equal for both seats: same field, same tie-break, no per-seat input. Nothing reads fog, so no information leak (AI-256 unaffected) | As (b) |
| Group size | Refused above 81 units (`no_room`) | Slot radius grows until free slots at least equal group size, so 1,000 is possible (RTS expert sets the limit) | As (b) |
| Parity | P1 and P2 equal everywhere | `Oracle` scripts equal as today. `Skirmish` movement and combat lose oracle equality (below) | As (b) |
| Cost against 3.5 | avg 25.8, p95 119.6, p99 180, worst 274 ms (measured, AI-239). Misses the 12 ms editor proxy by 10x | Estimate: avg 1.5 to 2.5, p95 3 to 6, p99 bounded by goals per tick times 0.5 ms (7,168-cell map) to 1.1 ms (16,384 cells). Basis: hop-only measured avg 5.1 / p95 16.9 with 6,027 builds; shared goals cut builds to about one per group order (about 200 for that scenario) | As (b), the same |
| Memory | About 1,000 fields: 28 KB (112 x 64) to 64 KB (128 x 128) each, up to 80 MB | 256 fields in `ushort` = 8 MB on 128 x 128 (the 64 KB `int` field halves to 32 KB: hop cost at most 16,384 fits `ushort`). With `int` it is 16 MB, still acceptable | Octile cost up to about 23,000 per path still fits `ushort`, check in the card |

Why (a) is out for scale: the oracle route step is 88% of the tick, the slot rule needs about 80 MB, and groups above 81 are refused. It fails section 3.5 by an order of magnitude, not a margin. Why the hop-only measurement alone is not enough: it still used per-unit slots (1,280 fields) and its p95 16.9 ms is above the 12 ms proxy, so (b) is only valid together with FF-to-SLOT.

**FF-to-SLOT definition (for the card, deterministic, no state-dependent budget):**
1. A group order has one goal cell. All units use the shared field `(goal, class, NavHash)` until their cell is within the slot radius `r` (start 6, grown ring by ring until free slots at least equal group size).
2. At command time (one time, not per tick): collect free reachable open cells inside `r` from the shared field, order them by (field cost, y, x). Order the units by (field cost at the unit's cell, id). The k-th unit takes the k-th slot. This replaces the oracle's per-unit path-distance matching and costs O(n log n) once per order.
3. Inside `r` the unit takes a greedy local step toward its slot (same neighbour order as the oracle, occupancy filter, passage queue kept). If it makes no progress for 20 ticks or the slot is occupied by a friendly unit that is idle, it settles at the nearest free cell and goes Idle. No local BFS per tick.
4. Slot goals are written into `NavAgent` (goal cell stays the group goal, slot is a second pair of ints), so frame size grows by 8 bytes per unit (about 8 KB at 1,000).
5. Burst ticks stay (AI-235 finding 2): N group orders in one tick cost N field builds. The gate below measures the worst tick, and the card may stagger orders at the command layer only if the stagger is a rule of the ruleset (identical on all clients), never a cache-dependent budget.

### 3. Parity consequences

- **P0, P4:** unaffected.
- **P1 areas that do not read routing** (economy, construction, production, fog, research): unchanged. Their scripts run under `Oracle`, so they stay equal to the oracle at tolerance 0.
- **P1 movement and combat on the five file maps:** under `Skirmish` they lose oracle equality (the route step and the slot rule differ). The existing `p1-movement-ashford/pinewatch` scripts keep running under `Oracle` and stay equal, which keeps the route-step code honest while it exists. New `Skirmish` movement and combat scripts are Quantum-vs-Quantum golden files with committed checksum lines.
- **First Land under `Skirmish`:** also not oracle-equal (slot rule). First Land and AI-009 stay `Oracle`. The ruleset is chosen by the match setup, never by map name inside the rules.
- **P2:** whole-match oracle equality stays for first-land and file-map matches under `Oracle` (AI-247, AI-257). `Skirmish` P2 is a Quantum golden per race pair.
- **P3 (the gate for `Skirmish`):** the existing invariants plus: no unit ever stands on a blocked cell, no two units share a cell, every step passes `CanStep`, flush-every-tick checksum equal, every unit of a group order ends within `r` of the goal or Idle at a legal cell within a tick bound, kill and death conservation.
- **Bounded-divergence gate (new, so "different" cannot become "worse" unseen):** on 200 orders sampled per file map (seeded, group sizes 1, 10, 60), run the same order under `Oracle` and `Skirmish`. Report per order the arrival tick of the last unit and the walked cells per unit. Proposed pass: median arrival-tick difference within 10%, p95 within 25%, no order that arrives under `Oracle` and fails under `Skirmish`. The thresholds are proposals for the RTS expert to confirm or change.
- After AI-257 retirement, `Oracle` keeps only First Land and the AI-009 pins (already the plan); the route-step branch is deleted from the shipping sim with the oracle only if the user decides under open decision 8.

### 4. Card changes

1. **AI-248 owns the ruleset, but it is split.** The nav part moves out as **AI-248a "Skirmish nav ruleset"** (the coordinator allocates a real ID if the `a` suffix is not accepted): `NavRuleset` flag in `RuntimeConfig` and a checksummed frame field, `Skirmish` hop-only routing, FF-to-SLOT, slot radius growth, `ushort` fields and a capacity of 256, the bounded-divergence gate, the Skirmish goldens. Lane C, effort high.
2. **AI-248a depends on AI-239 only and moves before AI-241**, so combat is built and benched on the final routing, and before AI-254. It does not wait for AI-247. Lane C is one writer on `WorldSim.cs` and `WorldNav.cs`, so order it AI-248a then AI-241.
3. **AI-248b** keeps the rest of the old AI-248: population cap up to 500/2,000, heroes, optional scan stagger (RTS expert ruling), the 1,000-unit scenario with real rules. It still depends on AI-247 and AI-248a. AI-254 depends on AI-248a and AI-248b.
4. **AI-253 (session):** `NavRuleset` is a room property, part of the version handshake and the checksum. A client with a different value is rejected at join. PvP rooms always use `Skirmish`.
5. **AI-249 and AI-252:** offline First Land (AI-009) uses `Oracle`. Offline skirmish uses `Skirmish`. The flag-switch-back-to-oracle gate in AI-252 stays for First Land only.
6. **AI-239 stays Done.** Its `CacheCapacity` of 1,280 is lowered to 256 only under `Skirmish`. Its `SkipRouteStep` bench switch is replaced by the real flag.

### 5. New gate lines (proposed, computed the same way by Playtester and Reviewer)

- **G-N1 (cost, editor Mono proxy):** `WorldScaleBench` on Twinmere Basin, 500 per team, about 1,020 alive, groups of 64 re-ordered every 100 ticks by real `IssueGroup`, 1,200 ticks, first 20 dropped, three runs: p95 below 12 ms and average below 5 ms in every run. Worst tick is reported, not gated, until measured. The same scenario on a synthetic 128 x 128 map must also pass.
- **G-N2 (memory):** field cache at most 256 entries, at most 8 MB of field data on 128 x 128 (reported as bytes), and a count of builds no greater than 1.5 times the distinct (goal, class, NavHash) keys used.
- **G-N3 (determinism):** flush-every-tick checksum equal, two clients equal, Mono vs wasm shared checksum frames equal (P4).
- **G-N4 (oracle unchanged):** all `Oracle` P1 and P2 scripts still `diffs=0`, AI-009 pins and 420 fixture keys unchanged.
- **G-N5 (bounded divergence):** the section 3 divergence gate above.
- **G-N6 (browser):** AI-254 keeps the section 3.5 numbers unchanged (p95 below 25 ms, average below 10 ms, 0 checksum errors). Pixel 3 stays Blocked on AI-011.

### 6. Who decides

- **The user does not need to decide.** This is an internal ruleset flag with no effect on purchases, information or progression, and the flagged `Oracle` ruleset preserves the first-proof match exactly. The only user-level item is the existing open decision 8, which is unchanged.
- **RTS expert (game-rts-gameplay-expert) rules on, inside AI-248a before the gate is called Done:** (1) hop versus octile paths on the five file maps (visual hugging of walls, `NavCosts` parameter); (2) arrival shape: slot ordering by field cost, start radius 6 and growth rule, the arrival blob's look at 100 and 1,000 units; (3) the divergence thresholds in G-N5; (4) the upper group size per order; (5) whether the optional scan stagger is allowed (unchanged from AI-248). Evidence the expert needs: golden-file replays of two to three orders per map rendered through the Unity view, not numbers alone.
- **Risks to watch:** a group sharing one field can funnel harder at the First Land-style passage on a large map (the passage queue and wait 20 apply unchanged), and a changed `NavHash` still invalidates every field in one tick (AI-235 finding 2, unresolved; finer invalidation is a later card, not in AI-248a).

### Not verified

All Skirmish cost numbers are estimates. No code was changed and no test was run in AI-278.

### AI-278 / Game Architect
- Status: Done
- Completed: Decided the nav ruleset for Quantum skirmish and PvP; appended this section.
- Decisions and files changed: option (b) with octile as a parameter; AI-248 split into AI-248a (nav, before AI-241 and AI-254) and AI-248b; this file only, uncommitted.
- Validation and results: docs only, no check run; numbers are derived from the AI-235 and AI-239 checkpoints.
- Remaining work or blockers: coordinator updates backlog and checkpoint, allocates an ID for AI-248a if needed; RTS expert rulings listed in section 6.
- Recommended effort for next assignment: high (AI-248a: coupled sim, parity and performance).
- Exact next action: coordinator records AI-248a, then Lane C starts it after merging AI-239 and before AI-241.

## AI-241 checkpoint (2026-12-18) / Game Coder (Lane C)

- Status: Done (branch `q-c/ai-241-combat-core`, commit `d9079c5` on `origin/ai-004-first-unity-match` abc954c, worktree `.tmp/quantum-spike-20261215`, not pushed).
- Real now: automatic targets (the oracle's `AutoTarget`: smallest edge separation in reach, ties by lower id) for Idle, Guard, Move, Advance and Raid units; the Attack order on one hostile unit or structure (chase, strike, last-seen walk; a group Attack is `unknown_order` as in the oracle); Advance and Raid acquisition (nearest hostile combat unit within 3 cells, the enemy Hall once the Raid route is done and it is seen); melee strikes; ranged shots and arrows in flight (list `WMissiles` in the frame, flight `max(2, ceil(d/24))`, landing in launch order before units act, wasted arrows); worker and scout retaliation (damage 4, `Queued` cooldown); `CallDefenders` and the Defend order (anchor in `Cargo`, attacker in `Work`, expiry in `Queued`, leash 11, 80 ticks, a flagged computer seat answers with Blades only); the pursuit step (`ApproachCell`, hostile cells blocked while pursuing); the damage formula with the Ghoul and siege adjustments; population release on death; death, removal and the outcome from a killed Hall. Stub fog still answers true (see below).
- Wiring: the NavCore `TargetGrid` is rebuilt each step from the frame (scratch, `Simulation/World/CombatGrid.cs`): `All` (every actor, table radius, separation ranking) and `Fight` (combat units, radius 0, plain distance ranking, also the CallDefenders responders). Item ids are actor indices (actors are id-sorted, so ties by lower index = lower id), item positions are kept live when a unit steps and every query passes slack 1; the library gained an optional `slack` parameter on `FindBest` and a `Gather` window query (defaults keep NavCore behaviour). A per-cell occupancy count (all and structures, by seat) replaces the per-step scans of "hostile at", "taken" and the step filter; `Walk` and `Damage` keep it live. Nothing of it is in the frame. The oracle's `ApproachCell` asks one field per candidate cell; here one breadth-first search from the unit stops at the first level holding a candidate (same hop distances, same scan-order tie rule).
- Files: new `Simulation/World/CombatRules.cs`, `CombatGrid.cs`, `Editor/WorldCombatTest.cs`, `Parity/gen-p1-combat.mjs`, `p1-combat-{first-land,ashford,pinewatch}.replay` and `.expected.jsonl`. Edits (each marked `// AI-241`): `World.qtn` (own `WorldMissile` struct and a second `global` block, so Codex's appends do not collide), `WorldSim.cs` (InitWorld list, Issue/IssueGroup Attack, Stop and GroupReturn `ClearDefend`, `StepBlock`, `Next`, `Walk`, `Step`), `WorldMove.cs` (RaidTick target branch, AdvanceTick moved), `TargetGrid.cs`, `WorldMoveTest.cs` (Raid check follows the new rule), `WorldScaleBench.cs` (mixed army, combat counters), `Parity/README.md`.
- P1 combat scripts (`Tools/world-parity.ps1`, areas match,units,bank,buildings, oracle `--computer=off`, tolerance 0, exact hp): `p1-combat-first-land` 151 blocks, `p1-combat-ashford` 161, `p1-combat-pinewatch` 141, all `diffs=0 PARITY_EQUAL` (also equal at every tick in a one-off every-1 run of the two file-map scripts). Content: melee 6 v 6 with an Advance that meets them, ranged 4 v 4 at 4 cells, a Grunt beside a Peasant (retaliation, Defend of two Footmen, single Attacks), mixed 20 v 20 on Ashford (Dwarf v Undead, two human seats, Ghouls against Delvers) and on Pinewatch (Human v Orc, flagged computer), refused Attacks, a 12-Footman Hall assault ending Victory at tick 1074 (death, removal, population, outcome). Final line `WORLD_PARITY_OK scripts=9`; the six earlier scripts (economy and movement) stay 0 diffs.
- Other gates (one run each on the final logic, Unity 6000.6.5f1 batch, FrameEmulator, dotnet 5.0.401 oracle, no AppId): slice `parity.ps1` `blocks=120 diffs=0 ... PARITY_EQUAL`, final tick 1200 equal; `WorldEconomyTest` `AI237_WORLD_ECONOMY_OK checks=728`; `WorldMoveTest` `AI239_WORLD_MOVE_OK checks=4512`; `CommandLayerTest` `AI236_COMMAND_LAYER_OK checks=120`; `NavFlushGate` `NAV_FLUSH_GATE_OK ticks=1200 checksums=1200 differing=0`; new `WorldCombatTest` `AI241_WORLD_COMBAT_OK checks=2118` (Attack validation, arrow launch/flight/landing numbers, Defend anchor and expiry, population release and removal, Hall kill outcome, two clients with the cache flushed every tick on one equal checksums for 700 ticks of each combat script); `check-hygiene.mjs` `HYGIENE_OK files=1402`; the commit has no SDK, Builds, PhotonServerSettings, ProjectAuditorSettings or `.logs` files.
- Bench (editor Mono, Windows, FrameEmulator, `WorldScaleBench`, Twinmere Basin, 500 per team, 3 Blades + 1 Polearm + 1 Ranged in five, 1,020 alive at the start, groups of 64 re-ordered every 100 ticks, 1,200 ticks, first 20 dropped, one run each): oracle-exact route step on: avg 22.8, p50 1.29, p95 108.7, p99 158.2, max 273.7 ms (AI-239 without combat: 25.8 / 0.97 / 119.6 / 180.3 / 274.5); 1.83 M grid queries, 962 alive at the end (38 fell); the A* route step is still 24.2 s of the 27 s run. Hop-field only (`-benchNoRoute 1`, NOT oracle parity on file maps): avg 2.67, p50 0.81, p95 3.1, p99 65.9, max 110.3 ms, 1.89 M queries. So combat itself costs little at this contact density; the 12 ms p95 target is still decided by the route-step question of AI-239, not by combat. Armies in this bench mostly walk past each other; a dense mass fight is not measured.
- Deviations: none registered against the oracle (`Parity/README.md` row "AI-241 none"). Registered stubs: (1) every combat visibility check answers through `SeatSeesCell` (true) until AI-240 replaces it with the persisted seat fog (human seat, `fog == 2`) and the computer seat's live sight; no per-seat check was needed in this card because a strike lies inside the striker's own sight. Divergences remain for a target that left the fog within the tick and for a Siege Engine against a far structure (AI-242). (2) The oracle's fog is stale for units spawned at tick 0 by the test-only `spawn` rows (they see nothing until the first step ends): the scripts start orders at tick 3, start no group within reach of an enemy and keep group destinations beyond the enemy group, so a slot never lies on an unseen hostile cell. The first parity run showed exactly these two artefacts (an archer shot at tick 1, a slot on an unseen cell); both are stub or test artefacts, not rule differences. (3) The AI-224 Defend label difference: the world path now emits the oracle's Defend and anchor exactly; the slice keeps `--defend-as-idle` (legacy only). Resolved for the world, registered for the slice.
- Still `not_yet` or absent: towers, walls, siege and fortress effects (AI-242: no `TowerTick`, no tower damage bonus, siege has only the base formula), research and hero/ability bonuses (AI-243..245), Elf ambush concealment (AI-245), the Hard raider's worker preference (computer, AI-247), ships and Warship attacks (AI-245), stats, corpses and kill XP (AI-244), Explore, Board and the construction/production families (AI-238, 245) as before. Raid and Guard still have no command; Raid acquisition is covered by `WorldMoveTest`, not by an oracle script.
- Open: (1) Anything that moves or kills an actor inside a step must call `NoteMoved` / `NoteDead` (Walk and Damage do); AI-244/245 `SkillHit`, corpses and ferries must use the same hooks or the occupancy count desyncs inside the tick. (2) Codex AI-238 production spawn must happen outside the unit loop (the oracle's does) or add the unit to the scratch. (3) The oracle's `ApproachCell` treats a far Attack target as a full-map BFS here; it is exact but O(cells) for a target 60 cells away (player Attack orders only). (4) `WorldMissile` is a new struct and a list in the frame: first codegen needs `bootstrap.ps1 -ForceCodegen` in every worktree (done here). (5) Quantum summary still emits empty `queues` and `fog`.
- Exact next action: coordinator merges `q-c/ai-241-combat-core` (resolve `WorldSim.cs` hunks with AI-238 and the AI-240 `SeatSeesCell` replacement); then AI-242 (towers, walls, siege) and AI-244 (heroes) start on this combat core, and the route-step decision for the AI-254 performance gate is still open.
