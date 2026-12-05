# AI-099 Town Hall TRAIN PEASANT (Simulation)

Owner: Game Coder. Source brief: `docs/team/ai-087-contextual-command-card.md` (the Hall has no Peasant row in `FirstMatchTroops.Trains`). Staging worktree `.tmp/ai099-unity-20261205` (from `2f979f1`, Library copied from `.tmp/ai084-unity-20261205`). Scope: `Simulation/` and an `// AI-099` block in `Editor/FirstMatchFixtureVerifier.cs`. `Runtime/` untouched. No Web build.

## Phaser rules (matched)

- Cost, time, population: `src/shared/economy.ts:91` `worker: { gold: 60, ticks: 95, population: 1 }`.
- Producer: `src/shared/economy.ts:102` `headquarters: ['worker', 'scout', ...heroKinds]`; Phaser display name Peasant (`src/shared/protocol.ts:47`).
- Stats: `src/shared/units.ts:25` worker 55 HP, radius 8, no damage.
- Queue and spawn: `src/server/match.ts:1237-1262` (`train`): one FIFO `building.queue`, the head counts `left` down, then waits for population (`used + population > limit`) and a free spawn slot. Unity already mirrors this for the Scout (AI-074) and the Barracks (AI-009, AI-081).

## Rules in Unity

- `FirstMatchTroops.Train(state, 0, hallId, "Peasant", out reason)` now works. The Hall is a unit (kind `Town Hall`), not a building, so `Producer()` looks in `buildings` first and then for the Hall unit. The Hall has no `Ready` gate (it is always built). Reason codes as before: `match_ended no_producer wrong_producer unfinished queue_full need_gold population empty_queue`; the Hall accepts Peasant and Scout, and rejects Footman, Pikeman and Archer with `wrong_producer`. A rejection leaves the state JSON identical.
- 60 gold and one reserved population are spent at once. The head takes 95 ticks (Peasant) or 110 (Scout), then waits at full work for capacity and a spawn cell. The new Peasant spawns Idle beside the Hall with 55 HP and counts in `used`, `unitsTrained` and not in `troopsTrained` (AI-080).
- One Hall queue, FIFO, for both kinds. Cap `QueueLimit` = 30 (shared with the Barracks bitmask).
- `CancelNewest(state, 0, hallId, out reason)` refunds the newest slot's own cost (60 or 85). `FirstMatchScout.CancelNewest` (the legacy Runtime call) now also refunds by the newest slot's kind, so a Peasant is never refunded 85.
- `FirstMatchScout.Train` marks its slot as a Scout through `FirstMatchTroops.Append`. `FirstMatchScout.ProductionTick` (the Hall tick) now reads the head kind, work ticks (`TrainTicks`) and HP (`MaxHp`), spawns it, and shifts the bits (`PopHead`). It masks stray bits each step like the Barracks (F-081-02).
- `GoldCost`, `TrainTicks`, `MaxHp` and `Trains` know Peasant and Scout. Cost/tick/HP constants are `FirstMatchTroops.PeasantGold/PeasantTicks/PeasantHp`.

## Save format

No new field. Bit i of the Hall's `resource` marks queue slot i (0 = head) as a Peasant; a clear bit is a Scout. A Hall's `resource` was never used (only workers write it, `FirstMatchSimulation.cs:40,241,770`). Every save before AI-099 has a Scout-only queue with no bits and loads as all Scouts (`peasant_old_save_loads`). Bits at or beyond `queued` are dropped by `MaskQueue` every step. The cap of 30 keeps the bits in one int, and population stops a queue long before. The Orc Great Hall is untouched (no Peon training).

## One existing fixture changed

`range_requires_complete_building` expected `no_producer` for an Archer ordered at the Town Hall ("the Town Hall is not a producer here"). The Hall is now a producer, so the expected code is `wrong_producer`. The assertion and its comment were updated. Nothing else was edited.

## Fixtures (`// AI-099`, 6 marker keys appended)

`peasant_train_cost_time` (59 gold reject with identical JSON, Footman at the Hall rejected, 60 gold, spawn at tick 95 not 94, 55 HP, Idle, beside the Hall, population, AI-080 counts, the new Peasant can gather, ended match rejects), `hall_mixed_queue_scout_peasant` (P, S, P spawn in order at ticks 95, 205 and 300; bits 0b101; a Scout-only queue still spawns at 110 with no bit), `peasant_pop_limit` (9 used accepts one, the next is refused with identical JSON; a paid head waits at full work (95) while capped, spawns when room opens; a Farm lifts the cap), `peasant_cancel_refund` (S P P bits 0b110; Peasant refund 60, bit cleared, population refunded; the legacy Scout cancel refunds the newest Peasant 60, not 85; Scout 85; empty_queue reject with identical JSON; a cancel keeps the head's work), `peasant_old_save_loads` (a Hall queue saved without `resource` yields two Scouts; a Peasant joins behind an old Scout; stray bits dropped), `peasant_save_restore` (from `NewMatch` with the real Orc brain: P S P at tick 0, cancel at 150, another P at 260; replay identical; save and restore at ticks 1, 94, 95, 96, 150, 151, 205, 261, 300 and 400 equals the straight run).

## Runtime hook for the card (not applied)

TRAIN PEASANT button, shown when the Town Hall is selected (next to TRAIN SCOUT):

```csharp
string notice = FirstMatchTroops.Train(state, 0, hall.id, FirstMatchTroops.Peasant, out _);
if (notice == "") Save(); else Notice(notice);
```

`hall` is the selected Town Hall unit (`FirstMatchScout.Hall(state, 0).id`). Cost label: `FirstMatchTroops.GoldCost("Peasant")` (60). Cancel: `FirstMatchTroops.CancelNewest(state, 0, hall.id, out _)`, valid for either kind; the existing Scout cancel button is also correct now. Queue display: `FirstMatchTroops.KindAt(hall, i)` for i < `hall.queued`. The Hall tooltip text for the population reject is `TrainNotice("population", ...)`.

Playtester note: a trained Peasant spawns Idle, so it appears in the IDLE (n) count of the AI-070 idle-worker cycle until it is given a Gather order.

## Checkpoint 1, 2026-12-05

- Status: Done for the Coder (Simulation only), pending the Runtime hook.
- Check: `RunOpeningEconomy` exit 0, `Logs/r2.log`, 186 `=1` keys (180 plus 6), no `Fixture failed`, no `error CS`. `AI027_ORC_MILESTONES ... war_barracks_ready=258 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=` unchanged. `AI083_PASSIVE end_tick=3742 outcome=Defeat` unchanged. The first run (`r1.log`) failed on the one `no_producer` expectation described above.
- Not done: mutation run, Runtime wiring, Web build.
- Next action: the Runtime writer (AI-087 card) wires TRAIN PEASANT with the hook above; the Playtester then checks the IDLE count.
