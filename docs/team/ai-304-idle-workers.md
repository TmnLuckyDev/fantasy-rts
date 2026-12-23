# AI-304: Worker management (idle workers, ALL IDLE TO WORK, SPLIT)

Branch `c/ai-304-idle-workers` (includes AI-382, 274c27a6). Not pushed.

## Checkpoint 2026-12-23 (Game Coder)

User decision 2026-12-20: workers never gather by themselves. This replaces the auto-gather rules of AI-369 and AI-380.

### Removed for player seats (offline and WorldSim)
- Auto-gather at spawn (AI-369).
- Builder resume and auto-gather after building (AI-380 item 5), with the NoJob flag in `hero`. A finished builder is Idle.
- Kept: rally on a resource gathers, SPLIT, the missing-resource hint, the other AI-380 touch fixes.

### ALL IDLE TO WORK
- First slot of the awareness row (above IDLE); shown while a worker is idle. The row has five equal slots, so the other four are narrower and do not move when it hides.
- Label "ALL IDLE / TO WORK"; "ALL / WORK" when it does not fit (360 px and 320 px wide).
- Rule (`FirstMatchWorkers.PlanIdle`): `demand = {160, 120, 80}` (gold, wood, stone) plus the gold and wood of queued units and the wood and stone of unfinished own foundations. Each idle worker, by id, takes the highest `demand - bank - 40 * own workers on that resource`; ties gold, wood, stone; exhausted resources are skipped. It gathers at the deposit nearest its nearest own Hall or finished settlement.
- Orders are ordinary `Gather` orders through `IMatchCommandSink` (group order for two or more on one deposit). Toast: "4 workers: 2 gold, 1 wood, 1 stone".
- Quantum: `ViewBuilding.QueuedGold/QueuedWood` carry the queued training cost, which the shadow state does not hold.

### SPLIT (AI-388 finding)
Gold filled up to 3 before wood got any, so three workers all went to gold. Now each resource gets one first, then fills to 3 / 2 / 2: 3 workers 1/1/1, 6 workers still 3/2/1. The toast states the real counts. Same rule in WorldSim.

### Computer
Its worker rules moved to `FirstMatchComputer.WorkerSpawned` (the former auto-gather) and `WorkerBuilt` (back to Gather). Computer pins are unchanged, including AI353F. WorldSim has no computer yet (AI-247); only the builder-back-to-Gather rule is mirrored there.

### Re-pins (`// AI-304`, requirement changes)
- Trained Peasant is Idle; UpgradeHall gold has no +75; touch_flow builders end Idle; worker_auto_gather section 1 asserts Idle.
- Scripted traces (opening, hall, troops, state golden, opening stats gold 150 to 0): the scripted builders now stay idle.
- Oracle expected files changed: ai-221, ai-222, p1-economy-pinewatch.
- Pins: `ai-304-pins-new.txt` (681 lines). Changed against the post-AI-382 baseline: AI080_STATS, AI093_STATE_MOVE, AI216_COMMAND_DATA, AI221_REPLAY, AI222_TWO_SEATS, AI223_QUEUE (all player-seat scripts).

### Not verified
No Web build or device check of the button and toast. Next: game-playtester replay of ALL IDLE TO WORK and SPLIT at 412x915.
