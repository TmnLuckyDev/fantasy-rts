# AI-137: deterministic grid pathfinding library

Status: see the checkpoint at the end. Scope: one new Simulation file plus fixture keys. The match does not call it yet. AI-117b wires it into `Walk`.

## Files

- `unity/Assets/AshAndIron/Simulation/FirstMatchNav.cs` (+ `.meta`), namespace `AshAndIron.Game.Rules`: `NavResult`, `NavGridData`, `NavGrid`, `FirstMatchNav`.
- `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`: 6 `VerifyNav*` methods called from `RunOpeningEconomy`, 8 keys.

**File name.** The brief asked for `FirstMatchPath.cs`, but that file already exists. It holds the AI-036 first-land router (36x26, BFS distance field), and the live match uses it. Replacing or editing it would break first-land byte identity and the no-edit rule. So the library uses the name from the AI-132 proposal, `FirstMatchNav.cs`. `FirstMatchPath` is unchanged.

## Rules (Phaser `src/server/navigation.ts` `findPath`, radius 0)

- The map is 8-connected with no corner cutting: a diagonal step needs both orthogonal corner cells open, the same as Phaser and `FirstMatchPath.CanStep`.
- Costs are integers: a straight step costs 1000 and a diagonal 1414. Phaser uses a float √2. Over 200 seeded Classic pairs the total cost equals Phaser's routes scored the same way (7 547 740), so no route changes length class.
- A* uses an octile heuristic (`1000*max + 414*min`), which is the exact open-ground cost, so it is admissible and consistent. It keeps a closed set and an indexed binary heap with decrease-key.
- **Determinism:** the open list has a total order: lower f, then lower h, then lower cell index (`y*W+x`). The neighbour order is fixed to Phaser's E, W, S, N, SE, NW, NE, SW. A parent changes only on a strict cost improvement. There are no floats, no hash containers and no time-dependent state.
- **Allocation:** buffers are sized once per grid (`8 × W×H` ints) and reused through a generation stamp. A query allocates nothing when the caller reuses the route `List`.
- **Equal-cost routes can differ from Phaser, cell by cell.** Phaser breaks ties by heap insertion order. On the pinned Classic route both have cost 41 726, but Phaser goes down x=33 and Unity goes diagonally to x=35 first. Only cost is the parity contract.

## Integration contract for AI-117b (and AI-124 formations)

```csharp
var grid = NavGrid.FromMap(map);                 // AI-117a FirstMatchMapData; grass/road/bridge open
var nav  = new FirstMatchNav(grid);              // one per grid, keep it for the match (not serialized)
var route = new List<Vector2Int>(256);           // reuse
switch (nav.FindPath(ux, uy, tx, ty, route)) {
  case NavResult.Found:         /* route = cells after the start .. target inclusive */ break;
  case NavResult.AlreadyThere:  /* nothing to do */ break;
  case NavResult.TargetBlocked: /* optional: nav.NearestOpen(tx, ty, ux, uy, 3, out var c) then retry with c */ 
  case NavResult.StartBlocked:
  case NavResult.NoRoute:       /* reject: unit does not move, notice FirstMatchNav.NoPathNotice */ break;
}
```

- **Reject case:** any result other than `Found` leaves `route` empty and stale cells are cleared. The caller must not move the unit, and it shows `FirstMatchNav.NoPathNotice` ("No path to that spot.", the Phaser string).
- **Blocked tap:** Phaser picks the nearest open cell within 3 of the tap. `NearestOpen(target, start, radius)` reproduces that ranking: squared distance to the target, then to the start, then the lowest index. Whether the match uses it is AI-117b's choice.
- **Dynamic blockers** (buildings, foundations): `grid.SetOpen(x, y, false)` before a query. The grid holds no cached fields, so a change applies to the next query. Units are not obstacles: the caller handles local avoidance.
- **Save:** do not serialize the grid or the nav. Rebuild them from the map id when the match loads. `NavGrid.ToJson/FromJson` (JsonUtility, `cells` string of `.`/`#`) exists for fixtures and tools. `FromJson` returns null for a damaged record.
- **Tick use:** the route is a plan of cells. `Walk` should take one cell per movement step and requery when the next cell is blocked or the order changes. Do not requery every tick: the budget is per query.
- `LastCost` and `LastExpanded` describe the last query, for telemetry and fixtures.

## Fixtures (keys)

| Key | Proof |
|---|---|
| `nav_small_grid_optimal` | 5 small grids (open, wall gap, corner trap, maze, split): 2 714 found pairs equal an independent O(n²) Dijkstra and are legal step by step. 314 unreachable pairs agree. Corner cutting is refused |
| `nav_blocked_target_reject` | Rock, out-of-map and enclosed-pocket targets and a blocked start return a non-Found result with an empty route. A same-cell query returns `AlreadyThere`. The notice text is pinned. `NearestOpen` picks the bank cell |
| `nav_tie_break_deterministic` | A 6x5 open grid tie route is pinned (`1,1 2,2 3,2 4,2 5,2` and the reverse query). It is the same after other queries and on a fresh instance |
| `nav_classic_bridge_route` | Classic 88x40 (Phaser dump), (30,20)→(57,20). Cost 41 726 equals Phaser findPath. The route crosses the south bridge (y 29). The north-bridge detour costs more. The route is pinned cell by cell. A river target is rejected |
| `nav_random_pairs_identical` | 200 seeded pairs (LCG seed 137) give identical routes on two runs and after a grid JSON round trip. The total cost equals Phaser (7 547 740). All pairs are reachable. Damaged JSON is refused |
| `nav_perf_p95` | p95 is under 0.5 ms per query on Classic in the editor (best of 3 timed passes) |
| `nav_no_alloc` | Unity Mono's per-thread counter reports 0 for a probe, so the managed-heap fallback is used. A 64 KB probe proves it can see an allocation, and 1 000 queries add 0 bytes |
| `nav_grid_from_map` | `NavGrid.FromMap(AI-117a classic map)` equals the Phaser dump and gives the same pinned bridge route |

The Phaser reference numbers come from a read-only script that imports `src/shared/map.ts` and `src/server/navigation.ts` and runs `findPath` over the same seeded pairs.

## Checkpoint 2026-12-06 (Game Coder, Opus)

- Status: Done (library). Not wired into movement.
- Worktree: `.tmp/ai137-unity-20261206`, rebased on e94d758 (after AI-117a, AI-138 and AI-129). The verifier conflict in the call list and the marker was resolved by keeping every key from both sides.
- `RunOpeningEconomy` (run5): exit 0, `Exiting batchmode successfully`, 0 `Fixture failed` and 0 `error CS`. The marker `AI004_OPENING_FIXTURES_SUCCEEDED` has 290 keys (273 + 5 AI-117a + 4 AI-138/AI-129 + 8 AI-137).
- `AI137_NAV_BUDGET pairs=200 passes=3 p95_ms=0.156 max_ms=26.097 max_expanded=914 alloc_bytes=0 alloc_counter=0 heap_delta=0 heap_counter=1`. The max is a single scheduler spike: another Unity editor was running at the same time. Earlier runs measured p95 0.136, 0.381, 0.328 and 0.246 ms.
- First-land unchanged: the 92 pinned `AI0xx_*` log lines (excluding timings) are byte-identical to the AI-093 s3 baseline (`rebased.log`): milestones 260/1601/1954, passive Defeat at 3742, state-move sha.
- Next action: AI-117b uses the contract above to route `Walk` on a loaded map. First-land keeps `FirstMatchPath`.
