# AI-074 Scout and auto-explore (Simulation)

Owner Game Coder. Source: `docs/team/ai-071-phaser-parity-audit.md` card AI-074. Phaser: `economy.ts:90`, `units.ts:24`, `visibility.ts:9`, `battle.ts:543`, `server/match.ts` `scoutDestination`.

## Rules implemented (`Simulation/FirstMatchScout.cs`)

- Scout: Town Hall trains it for 85 gold in 110 ticks, 1 population, 48 HP, pace 5 ticks per cell (Phaser speed 148 against Footman 77 at pace 9), cannot attack, valid enemy target (Grunts auto-strike it; Orc home defense counts it as a non-Peasant intruder). Respects `PopulationLimit`; the head waits at 110 until room and a spawn cell exist, as for Barracks.
- Sight 9 cells. Phaser is 13 against Footman 7; scaled to Unity's Footman sight 5 (card said "about 10"). Deliberate deviation.
- Hall queue reuses the Town Hall unit's `queued` and `cooldown`; no `MatchState` field added.
- `Explore` order (`Issue` and `IssueGroup`, Scouts only; mixed group rejects whole with `GroupActor`): nearest passable cell with Human fog 0 by path distance, ties lower y then lower x; cells within 6 of another exploring Scout's target are skipped unless nothing else remains. Re-picks on arrival or when the target is explored; ends Idle when nothing is left or the next step is blocked by a hostile structure. Reads only terrain, own fog and own units.
- Any Move, Stop, Gather or group Move replaces it.
- Save compatibility: `MatchSaveStore.IsValid` accepts any non-empty kind and order, so **no validator change**. Old saves load unchanged.
- Orc milestones unchanged (258, 1601, 1905, 2794; fixture `orc_milestones` green).

## Fixtures (marker keys appended)

`scout_train`, `explore_reveals` (Great Hall cell revealed at tick 125, passage crossed at 95, all passable cells explored and order ends Idle at 301), `explore_deterministic`, `explore_stops_on_new_order`, `explore_fog_safe`, `explore_save_restore` (saves at ticks 0,1,7,50,199 plus a queued-Scout save), `explore_group_reject`.

## Runtime hooks for AI-070 or AI-078 (not edited here)

- EXPLORE button, shown when the selection holds Scouts: single `FirstMatchSimulation.Issue(state, 0, id, "Explore", 0, 0, 0)`; group `FirstMatchSimulation.IssueGroup(state, 0, ids, "Explore", 0, 0, out reason)`.
- TRAIN SCOUT button (Town Hall selected): `string notice = FirstMatchScout.Train(state, 0)` (empty means accepted, then `Save()`); cancel `FirstMatchScout.CancelNewest(state, 0)`; queue count `FirstMatchScout.Hall(state, 0).queued`. Cost constant `FirstMatchScout.GoldCost` (85).
- Presentation needs a Scout view (kind `"Scout"`, order `"Explore"`); `FirstMatchRuntime.HitPoints`-style max HP helper should return 48 for Scout.

## Checkpoint 2026-12-04

- Status: Done for Simulation scope, awaiting cherry-pick. Rebased onto abb38d3 (AI-072 and AI-073 kept), all keys green, exit 0, Unity 6000.6.5f1 batch, no Web build.
- Next action: cherry-pick onto `ai-004-first-unity-match`, then AI-078 wires the buttons.
