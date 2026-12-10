# AI-117b: map integration into the Simulation

Status: see the checkpoint at the end. Scope: `Simulation/*`, the verifier and `Maps/` data. Runtime and presentation are untouched (AI-106 holds the Runtime lock; the 36x26 removal there is AI-144).

## What changed

- **`Simulation/FirstMatchTerrain.cs`** (new) has three parts.
  - `FirstMatchTerrain`: the per-match terrain switch. `Of(s)` returns null when `settings.map` is `first-land`, the block is missing (version 0) or the map does not load. Every query then goes to the unchanged AI-036 `FirstMatchPath` and the 36x26 fog. Otherwise it returns the loaded map's `MapTerrain`.
  - `FirstMatchMaps`: loads a map by id with `Resources.Load<TextAsset>("AshAndIronMaps/<file>")`. This is the WebGL path: Simulation reads no files. The text is parsed once per session through the AI-117a `FirstMatchMapData.Parse`. It fails closed: an unknown id, a missing file, a bad checksum or an id mismatch gives null and sets `LastError`.
  - `MapTerrain` holds one map's static grid (`NavGrid.FromMap`), the AI-137 `FirstMatchNav`, and caches. Every answer is a pure function of the map, so the caches never change a result.
- **Walk on a map.** `NextStep` takes the first cell of the AI-137 A* route, memoised per (start, goal), when that cell is free.
  - If that cell is dynamically blocked (a hostile structure, a seen hostile unit while pursuing), it falls back to the AI-036 rule on the map grid: the free neighbour with the lowest breadth-first distance, which must be lower than the current one.
  - `Distance` (group slots, gather rings, builder choice, Scout targets, reachability) is the same AI-036 breadth-first step count on the map grid. Its semantics are the same on both rulesets.
  - A goal that is not passable (a mine, quarry or forest cell) routes to the open cell beside it that `FirstMatchNav.NearestOpen` ranks first. A unit already beside it stays, as on first-land.
- **Fog.** `FirstMatchVisibility` gained `Ensure`, `Recompute` and `At` overloads that take the width and height. The old first-land signatures are unchanged and delegate. `humanVisibility` is `Width*Height` long on a map: 3520 on Classic.
- **`FirstMatchSimulation`.** Every `FirstMatchPath`, fog and bounds call now goes through `FirstMatchTerrain`.
  - **Deposits.** On a map, each seat's gold, wood and stone deposit is the map deposit nearest its base: a mine, a quarry, or a forest tile for wood. Ties go to the lower y, then the lower x, and the deposit must be reachable. This follows Phaser `gatherSites`, which are sorted by distance to home. Classic gives seat 0 gold 5,18, wood 6,7 and stone 4,15, and seat 1 their point mirrors 82,21, 81,32 and 83,24.
  - **Computer Barracks site.** On a map it is relative to its Hall, following Phaser `computer.ts:21-28` and `:103-106`. The candidates are passable cells 3 to 9 cells from the base, nearest to base + (6,2) × direction. The direction is +1 for the west seat and -1 for the east seat. The first unoccupied candidate is used; if none is free, the computer retries at the next think without paying. On Classic the site is 75,26. First-land keeps (26,9).
  - **Raid (AI-130h, D-130-02).** On a map the route is the start cell of the enemy seat's Hall, which is public map data. The route ends (work 4) within `RaidAcquireCells` of that cell, and `RaidTarget` then takes the Hall once it is seen. There is no Phaser corner probe. First-land keeps the 24/19/14/9 route.
  - **Defend anchor stride.** The stride is 1024 on a map, because x can be 64 or more on Classic. It stays 64 on first-land.
  - **First-land passage.** The 17/18 passage queue applies to first-land only.
  - **`NewMatchOnMap(setup, settings)`** is the AI-117b test start. It places the AI-009 seat roster (same ids, roles and offsets) at the map's fixed bases, with seat 0 at the west base for either race (D-093-01). Other settings resolve as `NewMatch` resolves them. The bank is `settings.starting` for both seats, with no first-land head start (D-133-04).
  - A first-land or unknown map falls back to `NewMatch(setup, settings)`. `Resolve` and `Validate` are unchanged: the menu still cannot start a map. AI-143 owns the skirmish start, `SkirmishDefaults` and the `Validate` change.
- **`FirstMatchScout`.** Explore picks from the match's grid and fog.
- **Map data.** `ashford-classic.map.txt` (and its `.meta`, with the same GUID) moved to `Maps/Resources/AshAndIronMaps/` so a player build includes it. The AI-117a verifier path and the `export-map.mjs` default output path follow the move. The content and checksum are unchanged (63f5d22d).
- **Save.** No new field. The save stores `settings.map`. The terrain, grid, nav and caches are rebuilt from the map data when `Of(s)` is first called after a load.

## Decisions taken inside the brief

- **No change to `Resolve`, `Validate` or `SkirmishDefaults`.** `SkirmishDefaults` keeps failing `Validate` on `map` until AI-143, as briefed. The map path is reachable only through `NewMatchOnMap` (fixtures and tools), so AI-143 stays a separate card.
- **A* step per movement step, not a stored route.** A stored route would be hidden state that a save cannot carry, so a resumed match could diverge. The step is recomputed from (cell, goal) each time Walk moves, and memoised. It is a pure function, so save and restore are exact; `map_save_restore` proves it.
- **Breadth-first `Distance` on maps.** It keeps the AI-036 meaning (steps), so `GroupSlotSteps`, gather rings and builder ties read the same on both rulesets. Only the walked route uses A* costs (the Phaser parity contract).
- **Known limit.** A unit blocked for a long time by a seen hostile on its A* cell takes the breadth-first fallback step. In theory it can alternate between two cells while the blocker stays. Pursuers already target approach cells, so this was not observed in any fixture run.

## Fixtures (8 new keys)

| Key | Proof |
|---|---|
| `map_load_resources` | Classic loads from Resources and is parsed once. Its checksum is 63f5d22d, equal to the exported file. Its grid equals `NavGrid.FromMap`. Seat bases are 6,11 and 81,28. An unknown map, or no id, gives null with the reason. The loader source has no file I/O |
| `map_match_start` | `AI117B_START`: the roster is pinned cell by cell, and every unit stands on open ground. The fog is 3520 long. The ruleset is Skirmish, and the bank is 45/55/20 for both seats. Validate still rejects `map` and Resolve still gives first-land. A river Move is rejected and a cross-river Move is accepted. Placement outside the map and on unexplored ground is rejected. An Orc player holds the west seat |
| `map_walk_path_parity` | Walking (30,20)→(57,20) costs 41 726, the same as Phaser `findPath`, over the south bridge. The 200 AI-137 seeded pairs, walked with `NextStep`, total 7 547 740, the Phaser figure. A real Move order through `Step` walks the same 38 cells at one per 9 ticks (arrival at tick 342), and `Distance` is 38 |
| `map_gather_deposits` | `AI117B_DEPOSITS 5,18 6,7 4,15 82,21 81,32 83,24` is the point mirror. A single Gather on gold delivers first at tick 132, and a group Gather on stone at tick 40 |
| `map_defend_anchor_wide` | A Footman hits the Great Hall at 81,28. Grunt #11 takes Defend with anchor 28*1024+81 and keeps it, so the anchor decodes inside the leash. First-land's stride stays 64 |
| `computer_reaches_base_every_site` | AI-130h. Classic has fixed starts, one site per seat (D-133-02). Each run covers both player races × Easy/Normal/Hard with a passive player and is checked every tick: a routing raider heads for the player Hall's start cell, unless it is chasing a player unit. Pinned: site 75,26; first raid 2241/1601/1241; first Hall hit 3005/2365/2015. The deadline is 12 000 |
| `map_save_restore` | A Hard Classic run to tick 2400 replays to identical JSON. A save and restore through `MatchSaveStore` at ticks 1, 400, 1600 and 2000 equals the uninterrupted run. The JSON names `ashford-original` and holds no grid |
| `map_first_land_unchanged` | `NewMatchOnMap` with null settings, first-land settings, or an unloadable map equals `NewMatch()` byte for byte. `Of` is null for first-land and for a pre-AI-105 save. The first-land fog is 936 long. A passive 4500-tick run through both starts gives identical JSON (Defeat at 3742) |

## AI-144 sites (Runtime and presentation, not edited here)

At `4df791a`:

- `Runtime/FirstMatchRuntime.cs:11`: `const int W=36, H=26`. The minimap and camera dot use it at `:1002`, `:1006-1007` and `:1016`.
- `Runtime/FirstMatchRuntime.cs:83-84` and `:643-644`: `FirstMatchVisibility.Ensure/Recompute` (the first-land overloads). On a map save these would reset the 3520 fog to 936. Use `FirstMatchTerrain.EnsureFog/RecomputeFog(state)`.
- The fog reads `FirstMatchVisibility.At(vis, x, y)` (first-land size) in these places. Use `FirstMatchTerrain.Fog(state, x, y)`.
  - `Runtime/FirstMatchRuntime.cs:220, 259, 661, 662, 1014`
  - `Runtime/FirstMatchPointer.cs:52`
  - `Runtime/FirstMatchCombatFx.cs:311`
  - `Runtime/MeasurementTelemetry.cs:142`
  - `Runtime/AshAndIronPresentation.cs:269`
- `Runtime/AshAndIronPresentation.cs` has these first-land assumptions:
  - `:39-40`: the ground at 17.5/12.5, scaled 36x26.
  - `:47-61`: the border and 17/18 ridge rock props, from `FirstMatchVisibility.Width/Height`.
  - `:64-67`: the mine and quarry props at the first-land deposit cells.
  - The forest props after `:68`.
  - `:266-267` and `:370`: the fog texture is sized from the first-land constants.
  - `:376-378`: the fog plane at 17.5/12.5, scaled 36x26.
- `Runtime/FirstMatchDensityFixture.cs:14`: camera target 17.5/12.5. It is a fixture scene, so first-land only is acceptable.
- `Runtime/MatchSaveStore.IsValid` does not check `settings.map` or that coordinates are in bounds. A map save loads into a Runtime that cannot draw it until AI-144 (and AI-143 for `Validate`).
- The AI-133 note named a river at `FirstMatchCombatFx.cs:524`. At `4df791a` no river or grid shape is left in that file; `:689` `x >= 26` is the arrow sprite's head, not terrain.
- `FirstMatchSimulation.CheckpointBarracksX/Y` and `CheckpointFarmX/Y` (9,9 and 9,16) are first-land HUD wrapper cells. On a map the HUD should place by tap only.

## Checkpoint 2026-12-10 (Game Coder, Opus)

- **Status:** Done in staging. The code is green, and the coordinator authorised landing by cherry-pick (do not push).
- **Base:** `ai117b-staging` was rebased onto `4df791a` (the AI-091 batch as landed). The old `98b8802` batch commits are dropped.
- **Parent run at `4df791a`** (`.tmp/ai117b-parent-20261210`, `Logs/parent.log`): exit 0, 355 keys = 1. Its 242 pinned `AI*` lines (excluding `AI137_NAV_BUDGET`) are byte-identical to the `98b8802` run (`Logs/base.log`).
- **Candidate strict run** (`Start-Process -Wait` on `FirstMatchFixtureVerifier.RunOpeningEconomy`, `Logs/strict1.log`): exit 0, `Exiting batchmode successfully`, 0 `Fixture failed`, 0 `error CS`. **363 keys = 1**: 355 plus the 8 AI-117b keys.
- **Pinned lines:**
  - The 241 non-marker `AI*` lines are byte-identical to the parent (`AI137_NAV_BUDGET` wall-clock excluded).
  - The marker line equals the parent's with the 8 keys appended.
  - First-land milestones 260/1601/1954, the passive Defeat at 3742 and the AI-093 state-move sha are unchanged.
  - New pinned lines: `AI117B_START`, `_WALK`, `_DEPOSITS`, `_GATHER`, `_RAID`, `_FIRST_LAND`.
- **Map file move:** `node unity/scripts/export-map.mjs` still writes a byte-identical file (checksum 63f5d22d).
- **Not run:** no Web or Android build. The match cannot reach a map from the menu until AI-143 and AI-144, so there is nothing for a player to see yet.
- **Next action:** AI-143 (skirmish start: `SkirmishDefaults`, `Validate` accepts `ashford-original`, the Phaser roster through `NewMatchOnMap`'s map path), then AI-144 using the site list above.
