# AI-079 Repair

**Owner** Game Coder. **Tag** Simulation. **Editor** Unity 6000.6.5f1, batch `RunOpeningEconomy`, no Web build. Runtime untouched.

## Checkpoint 2026-12-05

- **Status** Done for the Simulation scope.
- **Rules** (Phaser `economy.ts:38-39`, `match.ts:832`, `:1292`) A worker with order `"Repair"` and `work` = site id walks beside an owned, completed, damaged building or Hall. Every 14 ticks it spends 1 wood and 1 stone and restores 20 HP, capped at max HP (the last pulse is paid in full, as Phaser). Max HP: Barracks and War Barracks 550, Farm 310, Halls 1500. Stops (order Idle) at full HP (notice "<kind> repaired."), when the site is destroyed, when wood or stone is short (notice "Not enough wood/stone to repair."), or on any new order (Move, Gather, Stop, Build, Attack, Explore, Advance). Re-issuing starts a full 14-tick pulse.
- **API** `FirstMatchSimulation.TryRepair(state, team, int[] workerIds, siteId, out reason)` returns "" or a notice. `Issue(..., "Repair", 0, 0, siteId)` and `IssueGroup(..., "Repair", 0, 0, out reason, siteId)` (new optional last parameter `target`) both call it. `RepairNotice(code)` gives the text. Constants `RepairOrder`, `RepairHealth`, `RepairTicks`, `RepairMaxHp(site)`.
- **Reason codes** `match_ended empty duplicate actor not_friendly not_building foundation full_hp need_wood need_stone already_repairing unreachable`. `not_friendly` covers a hostile, hidden or missing id (one code, so no id probing leaks fog). A reject leaves the state JSON identical (fixture).
- **Group** As Phaser `assignWorkers`: accepted as a whole, the worker nearest the site (path distance, ties by lower ID) repairs, the others keep their orders. One repairer per site (`already_repairing`).
- **State and tick order** Unchanged. No new field: the pulse counter lives in the worker's `cooldown` (only combat units use it). Step adds one `else if (order == "Repair")` branch in the existing actor loop. Old saves load as before.
- **Fixtures** 151 keys on top of AI-076 (142 plus 9, in a `// AI-079` block): `repair_restores_20_per_step repair_stops_full repair_stops_no_resources repair_rejects_enemy_and_foundation repair_group repair_new_order_stops repair_stops_destroyed repair_hall repair_save_restore`. Scenario: Barracks at 400 HP reaches 550 after 8 steps (tick 112), 8 wood and 8 stone spent. Save at ticks 0, 1, 20, 40, 60, 99 equals the straight run at tick 150.
- **Orc milestones** Rebased on AI-076 (6537bcc): `war_barracks_ready=258 first_raid=1601 hq_attacked=1954`, no outcome by tick 3000. Identical with and without AI-079 (before the rebase, with AI-079 only: 1905 and 2794).

## Runtime hook for the REPAIR button (AI-078, not applied)

Show REPAIR when the selection holds at least one worker and a friendly damaged, completed building or Hall is tapped (Phaser `workOnBuilding`, `battle.ts:843`): `notice = FirstMatchSimulation.IssueGroup(state, 0, selectedWorkerIds, "Repair", 0, 0, out _, building.id); if (notice == "") Save();` (single worker: `Issue(state, 0, id, "Repair", 0, 0, building.id)`). Hide it when `building.hp >= FirstMatchSimulation.RepairMaxHp(building)` or `building.order == "Building"`. Optionally show a repairing marker for any worker with `order == "Repair"`; a worker's `cooldown` is the pulse counter, do not read it for combat UI.

## Next action

Coordinator: record AI-079 done; AI-078 can wire the button.
