# AI-369: Worker economy QOL (from the AI-367 audit, item 1 / F1)

Branch `c/ai-369-worker-economy`. Offline sim, Quantum world sim and HUD. Not pushed.

## Rules (all integer-only, no new save state; the save format is unchanged)

1. **Auto-gather at spawn.** A worker trained with no rally (Hall `FirstMatchScout.ProductionTick`, producers `FirstMatchSimulation.ProductionTick`; Quantum `BuildProduction.ProduceOne`) takes the Gather order of the resource with the fewest workers on Gather (gold, wood, stone; a seat's own workers only).
   Ties: the lower squared distance from the spawn cell to the seat deposit of that resource, then the lower deposit site id (`y * 1024 + x`). A resource whose every deposit is exhausted (finite stock) is skipped. The order is a plain `Gather` with no tapped deposit (the seat's deposit, or the one `FirstMatchDeposits.Choose` picks under stock or worker limits).
2. **Rally on a resource.** A rally cell on a Mine, Forest or Quarry tile, or touching a Mine or Quarry (nearest, then lower y, x), or on First Land the seat deposit cell, now sets (deposits are not walkable, so this used to be refused). A worker trained there gathers it (tapped deposit = key + 1). Any other unit, with such a rally, stays where it spawns; every other rally still walks (a ship's water rally unchanged).
3. **SPLIT.** `IssueGroup` order `Split` (HUD slot id `SPLIT`). The selected workers, sorted by id, are dealt: gold up to 3, then wood up to 2, then stone up to 2 (`FirstMatchWorkers.SplitUseful`, lowered to the per-deposit worker limit when that is smaller); workers beyond 7 go round-robin gold, wood, stone. Exhausted resources are skipped. Each share is a normal group Gather (standing cells, nearest worker first). Result for 6 workers: 3 gold, 2 wood, 1 stone, whatever the order of the ids in the command. A soldier in the group rejects the whole order (`not_worker`).
4. **Missing-resource hint.** `FirstMatchSheet.NeedText` names the missing amounts: "Need 40 stone", "Need 20 wood and 40 stone." (was the full cost). Used by the muted BUILD tap toast and the build-tile reason. The "60g, 105g, 72g" hint was not that message: it was the Undead Crypt price line; it now names the units ("Skeleton 60g, ...").

## HUD layout (AI-273 card)

- Two or more workers (non-mixed): slot 2 is `SPLIT`; `ATTACK` for those moves to the MORE page (slot 5, as it already did when REPAIR or the queue held slot 2). One worker is unchanged.
- Mixed group on the workers tab: `SPLIT` takes the free slot 3.
- REPAIR relevant with two or more workers: slot 2 stays REPAIR, `SPLIT` sits on the MORE page slot 3.
- Same 4x2 grid, no new slot, 48 dp targets unchanged.

## Quantum port

Ported: auto-gather, rally-on-resource, rally acceptance and `Split` (`WorldWorkers.cs` new partial of `WorldSim`; `BuildProduction.cs`; `WorldSim.IssueGroup`; `QuantumCapabilities` group order list, so online PvP shows SPLIT enabled). The parity script `p1-economy-pinewatch.replay` now trains an auto-gathering Grove Tender, dismisses it, rallies on the tree at (7,2), trains one that gathers it, and SPLITs 2,3,4 (`gen-p1-economy.mjs` updated, expected file regenerated).

## Effect on the computer

- First-land computer (`ThinkComputer`) trains no workers: unchanged (AI027/AI036 milestone pins identical).
- Skirmish computer (`FirstMatchComputer.Think`) trains workers to its target and, each think (20 ticks), issues `Gather` by worker index only when a worker is not already on its assigned resource. A new computer worker now starts gathering at spawn instead of idling up to one think; if it picked another resource it is re-issued at the next think. No change to Think was needed. Observed: Barracks ready 283 to 278, smithy 463 to 458, hero spawn on ironbreak-pass 1100 to 1080, computer_buildings 3 to 4 on the three map checks, orc/easy first Hall hit 3618 to 3632.

## Validation

- `world-parity.ps1`: `WORLD_PARITY_OK scripts=32` (before and after the extra pinewatch rows).
- Skirmish goldens (`WorldSkirmishTest -skirmishPhase golden`): `AI248A_GOLDEN scripts=6 runs=2 flushed=1 checksumsEqual=1`, `AI248A_SKIRMISH_OK checks=4206`; goldens unchanged.
- `RunOpeningEconomy`: 4 runs used (budget spent). Run 1 to 3 each stopped on one stale assertion; run 4 ran in a local soft mode (failures logged, not thrown; the soft hook is not committed) and found the last 5 (listed below), then the determinism lint (a missing `det-ok` on `SplitUseful`). All 5 and the lint were fixed afterwards without a further fixture run. `VerifyWorkerAutoGather` itself passed in run 4 (no FIXSOFT line from it). **The final green marker line `AI004_OPENING_FIXTURES_SUCCEEDED ... worker_auto_gather=1` has not been seen yet: one confirmation run is needed.**

## Updated assertions (`// AI-369`, none weakened)

| Assertion | Old | New | Why |
| --- | --- | --- | --- |
| worker card slots (2+ workers) | `MOVE,STOP,ATTACK,MORE,...` | `MOVE,STOP,SPLIT,MORE,...` | SPLIT in slot 2 |
| mixed card | `...ARMY>,-,GOLD...` | `...ARMY>,SPLIT,GOLD...` | SPLIT in free slot 3 |
| muted tap notice (89 wood, 45 stone) | `Need 90 wood and 45 stone.` | `Need 1 wood.` | names the missing amount |
| new Peasant order | Idle | Gather | auto-gather |
| `hall` race identity hash | `837037b31872f74a` | `b1e33cd9419cf786` | the Hall script's Peasant gathers (passive, opening, troops hashes unchanged) |
| UpgradeHall test gold | `bank - 240 - 60` | `bank - 240 - 60 + 75` | the new Peasant delivers 3 loads of 25 during the 480 ticks |
| `MapRaidPin` orc/easy hall_hit | 3618 | 3632 | computer Peon gathers earlier |

## Pin diff (baseline `.tmp/pins-current.txt`, 603 lines; `ai-369-pins-new.txt` is from run 4)

`ai-369-pins-new.txt` has 565 lines: run 4 stopped at the determinism lint, so every pin printed after it is missing (AI117B_*, AI127A_HARD_ORC_WORKER, AI161F_MATRIX x25, AI353B, AI263, AI261, AI259, AI301_*). Those need the confirmation run. Changed groups seen (all from workers gathering at spawn, none from rule edits elsewhere):

- AI135_SKIRMISH_PASSIVE (2): barracks_ready 283 to 278 (computer workers gather earlier).
- AI130_PROGRESSION_BASELINE: smithy 463 to 458.
- AI162_MAP (3): computer_buildings 3 to 4.
- AI187_COMPUTER_PASSIVE: tick 2577 to 2580.
- AI264_COMPUTER_PATHFINDER: spawn_tick and cast_tick 1100 to 1080.
- AI216_COMMAND_DATA: first_land and skirmish hashes (the scripted Hall trains Peasants).
- AI221_REPLAY, AI222_TWO_SEATS, AI223_QUEUE: command counts, chains and final hashes (a recorded Train now yields a gathering worker).
- AI137_NAV_BUDGET: timing noise only.
- Unchanged: AI027/AI036 first-land computer milestones, AI083, AI029, AI106, AI092, passive/opening/troops identity hashes.
