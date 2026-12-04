# AI-071 Phaser to Unity feature parity audit

Owner: Ash & Iron Expert (Sonnet). Branch `ai-004-first-unity-match`, base `7871642`. Date 2026-12-05.

## Evidence boundary

- **Observed by play: none.** I did not run `npm run dev` or any Unity build in this pass. Every Phaser behaviour below is **from code and README** (paths relative to `src/`). Every Unity status is **from code reading** of `unity/Assets/AshAndIron/Simulation/` and `Runtime/` at `7871642`, plus AI-009, AI-029, AI-069 and the backlog. Unity runtime behaviour that is not in an existing playtest report is unverified. The Playtester must confirm each "present" before a card is closed.
- Unity statuses assume the in-flight AI-070 (deselect, box select, select by type) and AI-048 (idle worker) land as specified. They are listed as **covered**, not audited.
- Phaser is far larger than the README slice: five races, six maps, naval units and transports, hall upgrades, towers, walls, templates, multiplayer. Most of that is **later** by AGENTS.md and AI-009 ("fixed map, fixed AI, one building per kind, provisional").

## 1. Feature table

Status: **present** = behaves like Phaser for the slice; **partial** = exists with a narrower rule; **missing**. "Cover" = existing backlog or plan card. Class (missing only): **E** first-match essential, **S** slice-plus, **L** later.

### Economy

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Gold, wood, stone gather loop, carry load to HQ, repeat (30/35/25) | `shared/economy.ts:10` | present (AI-009 values) | AI-004 | - |
| Gather button to nearest explored source | `client/battle.ts:449` | present (GOLD/WOOD/STONE buttons, `FirstMatchRuntime.cs:345`) | - | - |
| Gather order from tapping a deposit, stock readout, "Gather here" | `battle.ts:696,716` | partial (Move onto a deposit cell is rejected; no stock readout) | none | S |
| Several workers gather at once (group order) | `battle.ts:483,811` | missing (Issue is single-actor, `FirstMatchRuntime.cs:203`) | AI-070 selects, no group gather | S (AI-077) |
| Per-source worker limit, excess redirect | `shared/match-settings.ts` | missing (3 workers, no limit needed) | none | L |
| Income and worker breakdown | `main.ts:782` | missing | none | S (AI-078) |
| Population cap, +10 per Farm, reserved on queue | `economy.ts:16-17` | present (`FirstMatchSimulation.cs:210`) | AI-004 | - |
| Starting stock 300/180/120 | `economy.ts:9` | partial (45/55/20 by AI-009 design) | AI-009 deviation | - |

### Buildings and upgrades

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Build menu, choose any legal explored tile, ghost, tap to place | `battle.ts:471`, `economy.ts:133`, `main.ts:462` | partial (two buttons, fixed cells `(9,9)` and `(9,16)`, `FirstMatchRuntime.cs:425-426`) | none | **E** (AI-073, AI-075) |
| More than one of each building | `economy.ts:21` | missing (one Barracks, one Farm) | none | **E** (AI-073) |
| Barracks, Farm | `economy.ts:22,25` | present (one each) | AI-004 | - |
| Archery Range, Stables (Elite), Settlement, Port | `economy.ts:23,24,29,30` | missing | none | S (Range via AI-081), L (rest) |
| Walls (drag a line), towers, structure upgrades | `economy.ts:26,27,34`, `main.ts:457` | missing | none | S |
| Smithy research: weapons, armor, precision, vitality, range, speed (5 levels) | `economy.ts:41-79` | missing | TA-03 (plan only) | S |
| Hall upgrades (3 levels) | `main.ts:649,1805` | missing | none | L |
| Resume, cancel foundation with refund | `server/match.ts` (`resume-build`, `cancel-build`) | partial (`FirstMatchEconomy.cs:147,170` exist in the fixture class; runtime wiring not confirmed) | none | S (AI-077) |
| Repair a damaged building (20 HP per 1 wood + 1 stone) | `economy.ts:38-39`, `battle.ts:843` | missing | none | S (AI-079) |
| Demolish, kill worker | `protocol.ts:193` | missing | none | L |

### Units and races

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Human Peasant and Footman; Orc Peon and Grunt | `shared/units.ts` | present | AI-004 | - |
| Pikeman / Cleaver | `economy.ts:93` | missing (stats in AI-009 only) | none | S (AI-081) |
| Archer, Crossbowman and ranged projectiles | `economy.ts:94,95`, `battle.ts:1215` | missing (BaseRange only for melee) | none | S (AI-081) |
| Knight / Ogre (2 pop), Support, Siege | `economy.ts:86,96` | missing | none | L |
| Scout (85 gold, fast, large sight) | `economy.ts:90` | missing | none | **E** (AI-074) |
| Batch queue per building, cancel last | `main.ts:1211` | present (CANCEL button, FIFO) | KA-01 | - |
| Naval, transports, Board/Unload/Transfer | `protocol.ts:178-180` | missing | none | L |
| Races dwarf, elf, undead; race skills | `shared/race-rules.ts` | missing | none | L |
| Orc side playable by the player | `race-picker.ts` | missing (Human only) | none | L |

### Heroes and abilities

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Recruit one hero (460 gold, 80 wood), Find hero | `shared/heroes.ts`, `main.ts:831` | missing | AI-039 (HE-02) | S |
| Vanguard War Cry, Pathfinder Arrow Storm, cooldown ring | `heroes.ts:8`, `main.ts:675-685` | missing | AI-057, 058, 059 | S |
| XP, levels to 5, +26 HP and +4 damage per level | `heroes.ts:4-7` | missing | AI-039, HE-05 | S |
| Opponent hero decisions | `server/computer.ts` | missing | HE-07 | L |

### Selection and control

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Tap select, deselect, drag box, shift add, select same kind | `battle.ts:381,636,725,771` | partial | **AI-070** | covered |
| Idle worker cycle (key I) | `battle.ts:429`, `main.ts:1998` | missing | **AI-048** | covered |
| Select all troops, army group, retreat | `main.ts:1999`, `battle.ts:547` | present (SELECT ARMY, RETREAT; AI-029) | AI-029 | - |
| Move and attack a target, Stop | `battle.ts:820,485` | present | AI-023 | - |
| Attack-move (A) | `battle.ts` (`advance`), `main.ts:2000` | missing | none | S (AI-072) |
| Formations Line, Compact, Spread | `main.ts:77`, `server/formations.ts` | partial (per-unit slots near the target, no formation choice) | AI-029 | S (extend AI-029) |
| Group through the passage | `server/navigation.ts` | present on branch | AI-029 | - |
| Counterattack when an ally is hit | `server/match.ts:1551` | partial (idle auto-strike in range only; AI-068 for Orc home guard) | AI-068 (Orc only) | S (AI-076) |
| Rally point | `battle.ts:606` | missing | none | L |
| Explore order | `battle.ts:543` | missing | none | **E** (AI-074) |
| Troop groups and army templates (save, replenish) | `troop-bar.ts`, `shared/army-templates.ts` | missing | none | L |
| Keyboard shortcuts Q S H A I Esc | `main.ts:1998-2002` | n/a on touch | AI-070 | - |

### HUD and information

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Resource bar with population | `index.html:157-160` | present | AI-033 | - |
| Selection panel: name, HP bar, damage, level | `main.ts:700-735` | partial (name, bar) | AI-070 (counts) | S |
| Production sheet: Recruit, Upgrades, Queues, ETA | `main.ts:1211`, `global-production.ts` | partial (one TRAIN button) | AI-049 | covered |
| Global recruit across buildings | `global-production.ts` | missing | none | L |
| Worker and income breakdown | `main.ts:782` | missing | none | S (AI-078) |
| Minimap: units, tap to jump, camera marker | `battle.ts:1263`, `main.ts:599` | present (`FirstMatchRuntime.cs:399`; no fog or terrain, no drag) | AI-033 | - |
| Expanded tactical map, Last attack, Army buttons | `main.ts:47,1915` | missing | AI-056 | covered |
| Attack alerts with minimap pings, merge, HQ priority | `server/attack-alerts.ts`, `main.ts:513-541` | missing (one status notice on HQ attack) | AI-056 (partly) | S (AI-078) |
| Action feedback toasts | `index.html:175` | present (reject toast) | AI-067 | - |
| How-to-play, wiki, practice lessons | `game-guide.ts`, `main.ts:428` | missing | AI-051 | covered |

### Camera

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Drag pan, pinch zoom, clamp | `battle.ts:914-940` | present (`FirstMatchGesture.cs`, zoom 6 to 19) | AI-023 | - |
| Base button (H), previous-position return | `battle.ts:555,562` | missing | AI-056 | covered |
| Smooth glide | - | missing | AI-030 | covered |
| Focus group / alert / hero | `battle.ts:392,556` | missing | AI-056 | covered |

### Fog and scouting

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Three-state fog, terrain stays, hostiles hidden | `shared/fog.ts`, `server/visibility.ts`, `battle.ts:361` | present (`FirstMatchVisibility.cs`) | AI-009 | - |
| Build on explored but fogged ground | `economy.ts:133` | partial (fixed cells only) | none | E (AI-073) |
| Auto-explore with scouts | `battle.ts:543` | missing | none | **E** (AI-074) |

### Combat feedback

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Projectiles, hit sparks, fire on buildings, health bars (capped 30 or 65) | `battle.ts:1071,1207-1262` | partial (strike callback, hit flash in presentation; no projectiles) | AI-045, AI-053 | S |
| Selection rings, order markers | `battle.ts:341,888` | present | AI-045 | - |
| Construction progress, damage states | `battle.ts` | partial | AI-043 | S |
| Hero glow, spell effects | `battle.ts` | missing | AI-045 | S |

### Match flow

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| HQ destroyed ends match, outcome text, frozen orders | `main.ts:240` | present (AI-067) | AI-067 | - |
| Result screen with statistics for both sides | `main.ts:270`, `server/match-scoring.ts` | missing (one-line outcome) | AI-062 (explain), counters none | S (AI-080) |
| Rematch, same or other map, swap sides | `main.ts:49-52` | partial (NEW button) | AI-062 | covered |
| Lobby, faction pick, Practice, Find opponent | `index.html:11-74` | missing (boots into the match) | none | L |
| Match options sheet, settings (resources, time limit, objectives) | `client/match-settings.ts` | missing | none | L |
| Difficulty easy, normal, hard; Orc AI economy and raids | `server/computer.ts:13` | partial (one fixed Orc AI) | AI-027, AI-068 | S (later difficulty) |
| Timed match, control sites, score | `match-scoring.ts` | missing | none | L |
| Pause on tab hidden | `solo.ts:30` | present (pause, background save) | AI-028 | - |

### Save

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Solo save and resume on device | `solo.ts:8-62` | present (`MatchSaveStore.cs`, SAVE, Resume) | AI-028 | - |
| Server checkpoint, reconnect token | `server/rooms.ts` | missing | none | L |

### Audio

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Seven synthesized cues (order, build, train, shot, hit, fallen, alert), mute button, alert audio | `client/audio.ts:1-105` | missing (no AudioSource in `Runtime/`) | AI-054 (P2) | S (recommend raising to P1; cheapest feel gain) |

### Maps and modes

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Six maps, random starts | `shared/map.ts:16` | partial (one fixed map `first-land`) | AI-060 | L |
| Practice mode lessons | `main.ts:428` | missing | AI-051 | L |

### Multiplayer

| Feature | Phaser | Unity | Cover | Class |
| --- | --- | --- | --- | --- |
| Rooms, invite code, ready, matchmaking, forfeit, reconnect | `server/rooms.ts`, `client/network.ts` | missing | AI-002 (later online phase) | L |

## 2. Missing features by class

**First-match essential** (the AGENTS.md loop gather, build, recruit, explore, command, defeat HQ):

1. Free building placement on explored ground, and more than one Barracks or Farm (AI-073, AI-075). Unity builds only at two fixed cells, once.
2. Scout and automatic exploration (AI-074). Unity has no way to scout except hand-moving a Footman.

**Slice-plus:** attack-move; group gather, assign builder, cancel and resume foundations; counterattack when an ally is hit; income and worker breakdown, attack alerts with a tap-to-focus ping; repair; match statistics; Pikeman and Archer with ranged projectiles; towers and walls; Smithy upgrades; formations; hero recruitment and abilities (AI-039, 057 to 059 cover); audio (AI-054); deposit stock readout.

**Later:** lobby, match settings, timed score, practice, extra maps, extra races, Orc player side, naval units, hall upgrades, rally, army templates, global recruit, server saves, all multiplayer.

## 3. Ranked top 10 by player impact per effort

Rank order matches ID order. Tags: **Simulation** cards touch only `unity/Assets/AshAndIron/Simulation/` and `Editor/FirstMatchFixtureVerifier.cs` and can run in parallel. **Runtime** cards touch `Runtime/` and run one at a time (single Runtime writer). Each Simulation card keeps the AI-009 tick order and adds fixture keys to the `AI004_OPENING_FIXTURES_SUCCEEDED` set. Do not change the Orc milestones `war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794` without recording the decision.

### AI-072 Attack-move (rank 1, slice-plus)

- **Owner** Game Coder. **Tag** Simulation (order and fixtures). The Attack-move button is a one-line Runtime hook and rides with AI-070's next Runtime card or AI-078.
- **Dependencies** AI-029 (group slots), AI-036.
- **Change** Add `"Advance"` order to `Issue` and `IssueGroup`: move to the destination via the group slots, and on the way strike the nearest visible hostile in range, then continue. Phaser reference `battle.ts` advance mode, `server/match.ts:1578`. Rejects follow the existing `GroupX` codes.
- **Acceptance** Fixtures: `advance_engages_in_passing` (a Footman with Advance to `(24,13)` fights a visible Grunt placed on its route and then reaches the goal), `advance_ignores_hidden`, `advance_vs_move` (Move still ignores a hostile), `advance_save_restore`. Replay identical JSON. No change to the 100+ existing keys.
- **Scenario** Select ARMY, tap ATTACK MOVE, tap `(24,13)`. Expected: the army kills the raiding Grunt on the way and ends idle on slots near the goal. A plain Move at the same cell walks past it.

### AI-073 Free building placement and multiple buildings (rank 2, first-match essential)

- **Owner** Game Coder. **Tag** Simulation.
- **Dependencies** AI-009 build rules, AI-036.
- **Change** Add `FirstMatchSimulation.TryBuild(state, team, workerId, kind, x, y, out reason)`. Checks: explored tile (`humanVisibility >= 1`), radial footprint clear of terrain, deposits, structures and mobile units with the AI-009 two-unit margin, cost, builder owned. Foundation at 20% HP, snap to cell centre. Lift the one-Barracks and one-Farm limit (Phaser has none, `economy.ts:21`). Keep the fixed cells as the Orc AI's choice.
- **Acceptance** Fixtures: `build_free_site_ok`, `build_unexplored_reject`, `build_overlap_reject`, `build_rock_reject`, `build_second_farm_raises_cap` (limit 20 to 30), `build_two_barracks_two_queues`, `build_save_restore`. Rejected builds leave the state JSON identical (existing reject-whole rule).
- **Scenario** Gather 160 wood and 65 stone, order a worker to build a Farm at `(12,16)`, then another at `(12,19)`. Expected: two foundations, 140 wood and 40 stone spent, after 100 work ticks each the limit becomes 30.

### AI-074 Scout and auto-explore (rank 3, first-match essential)

- **Owner** Game Coder. **Tag** Simulation.
- **Dependencies** AI-073 not required; AI-036 visibility.
- **Change** Add Scout (Town Hall, 85 gold, 110 ticks, 1 pop; stats from `shared/units.ts`, fast and sight about 10) and an `"Explore"` order that picks the nearest reachable cell with fog 0 and repeats until none is left or another order arrives (`battle.ts:543`). Scouts cannot attack and are a valid target, as in Phaser.
- **Acceptance** Fixtures: `scout_trained_85_gold`, `scout_explore_reveals_orc_hq` (the Orc Great Hall cell goes 0 to 2 within a bounded tick count, crossing the passage), `scout_explore_cancelled_by_move`, `scout_explore_ends_when_all_explored`, `scout_save_restore`.
- **Scenario** Train a Scout, tap EXPLORE. Expected: it walks the map unattended and the minimap fills with explored ground. Tap MOVE to cancel.

### AI-075 Placement UI: build menu, ghost, tap to place (rank 4, first-match essential)

- **Owner** Game Coder with Mobile UI Expert brief. **Tag** Runtime.
- **Dependencies** AI-073, AI-070 (selection), AI-048.
- **Change** Replace BARRACKS and FARM fixed-cell buttons with a BUILD menu, a placement ghost that tints valid or invalid using `TryBuild`'s reason, tap to confirm, tap elsewhere or CANCEL to abort. Keep the 48 dp targets and the 14 px font policy. Phaser: `battle.ts:471`, `main.ts:457-462`.
- **Acceptance** Existing HUD fixtures stay green plus `placement_ghost_valid`, `placement_ghost_blocked_reason`. Playtester capture at 420x740 and 412x915 of the ghost in both states.
- **Scenario** Select a worker, BUILD, FARM, drag the ghost over rock (red with notice), drop on grass (green), confirm. Expected: foundation appears, worker walks there and builds.

### AI-076 Ally-hit counterattack for the Human army (rank 5, slice-plus)

- **Owner** Game Coder. **Tag** Simulation.
- **Dependencies** AI-068 (reuse its leash and reserve logic), AI-036.
- **Change** Idle Human combat units within `HomeDefenseCells` of a unit or building that was struck by a visible hostile move to engage, and break off beyond the leash. A Move or Attack order takes priority (README rule). Mirrors `server/match.ts:1551`.
- **Acceptance** Fixtures: `counterattack_idle_engages`, `counterattack_move_priority`, `counterattack_leash_breaks_off`, `counterattack_hidden_attacker_ignored`. Orc milestones recorded before and after, with any shift justified in the report.
- **Scenario** Leave two Footmen idle near the Barracks and let the 1601 raid arrive. Expected: they fight without orders and return when the Grunt dies or retreats.

### AI-077 Group economy orders (rank 6, slice-plus)

- **Owner** Game Coder. **Tag** Simulation.
- **Dependencies** AI-070 (multi-select), AI-073.
- **Change** `IssueGroup` accepts `"Gather"` (resource kind, nearest source per worker, same reject codes) and `"Build"` for helpers on one foundation. Wire the existing `ResumeConstruction` and `CancelConstruction` (`FirstMatchEconomy.cs:147,170`) into the state model, with the refund rule in AI-009.
- **Acceptance** Fixtures: `group_gather_three_workers`, `group_gather_rejects_combat_unit`, `construction_resume_by_other_worker`, `construction_cancel_refund_64_wood`, save and restore of each.
- **Scenario** Box-select the three Peasants, tap WOOD. Expected: all three chop and deliver. Start a Barracks, drop the builder, resume with another worker. Complete at 550 HP with no second charge.

### AI-078 HUD information pack (rank 7, slice-plus)

- **Owner** Game Coder with Mobile UI Expert brief. **Tag** Runtime.
- **Dependencies** AI-070, AI-048, AI-072 (button), AI-074 (button), AI-079.
- **Change** One panel line `Workers n · Gold a · Wood b · Stone c · Idle d`, deposit stock readout on selecting a source, ATTACK MOVE and EXPLORE buttons shown only when relevant, and an attack alert chip that focuses the camera plus a minimap ping (merge nearby, HQ priority). Phaser: `main.ts:782`, `main.ts:513-541`, `server/attack-alerts.ts`. Coordinate with AI-056 so the focus shortcut is built once.
- **Acceptance** Layout fixtures for the new row at 420x740 and 412x915, all targets at least 48 dp, notice text 14 px. Playtester screenshot set.
- **Scenario** Let the first raid hit the Town Hall. Expected: a chip and a minimap ping appear, a tap centres the camera on the fight.

### AI-079 Repair (rank 8, slice-plus)

- **Owner** Game Coder. **Tag** Simulation (the REPAIR button is added by AI-078).
- **Dependencies** AI-073.
- **Change** `"Repair"` order for a worker on an owned damaged completed building: step every 14 ticks, restore up to 20 HP for 1 wood and 1 stone, stop at full HP or when the bank runs out (`economy.ts:38-39`).
- **Acceptance** Fixtures: `repair_restores_20_per_step`, `repair_stops_full`, `repair_stops_no_resources` with the notice, `repair_rejects_enemy_and_foundation`, save and restore.
- **Scenario** Let a Grunt hit the Barracks to 400 HP, order a Peasant to repair. Expected: 550 HP after 8 steps, 8 wood and 8 stone spent.

### AI-080 Match statistics counters (rank 9, slice-plus)

- **Owner** Game Coder. **Tag** Simulation (counters in `MatchState`, versioned save field). The panel is part of AI-062's Runtime result screen.
- **Dependencies** AI-028 save envelope, AI-062 for display.
- **Change** Count per team resources delivered, units trained, buildings completed and razed, enemy units killed, losses, surviving army value. Exclude starting units and resources (README). Old saves start counting at load.
- **Acceptance** Fixtures: `stats_counts_delivery_and_training`, `stats_excludes_start`, `stats_old_save_loads`, `stats_end_tick_totals` over the full AI-069 line to tick 2794.
- **Scenario** Play to victory. Expected: totals shown on the result screen match the telemetry log.

### AI-081 Second troop line: Pikeman and Archer with projectiles (rank 10, slice-plus)

- **Owner** Game Coder. **Tag** Simulation (ranged strike model, Archery Range as one more building kind after AI-073). Projectile visuals are in AI-045.
- **Dependencies** AI-073, AI-076, AI-032 hero roles for stat parity.
- **Change** Pikeman at the Barracks (105 gold, 120 ticks, HP 120, armor 4, damage 19, range 34). Archery Range (100 wood, 40 stone, 155 ticks) trains Archer (90 gold, 120 ticks) with a ranged strike. Values from `shared/units.ts`. Cleaver for the Orc AI is optional here.
- **Acceptance** Fixtures: `pikeman_stats_and_cost`, `archer_strikes_at_range`, `archer_blocked_by_hidden_target`, `range_requires_complete_building`, replay and save and restore. Orc milestones unchanged unless the Orc AI is updated, with its change recorded.
- **Scenario** Build a Barracks and an Archery Range, train two Pikemen and two Archers and attack the Orc raid. Expected: Archers shoot from behind the Pikemen and win with fewer losses than four Footmen. This is an observation for the Playtester, not a fixed number.

### Below the top 10 (next candidates)

Towers and walls; Smithy weapons and armor; audio (AI-054, raise to P1); formations on top of AI-029 slots; deposit tap-to-gather; difficulty levels for the Orc AI. Hero cards AI-039, 057, 058, 059 already cover heroes.

## Conflicts and risks

- **Runtime is a single writer.** AI-075 and AI-078 both touch `FirstMatchRuntime.cs` and `FirstMatchHud.cs`. Run them after AI-070 and AI-048, one at a time.
- **Orc milestones.** AI-073 (more buildings for the player), AI-076 and AI-081 change combat and economy timings that AI-065 and AI-069 replays rely on. Each card reruns the 105 fixture keys and the four AI-065 lines before merge.
- **Save format.** AI-080 and AI-081 add `MatchState` fields. Use a versioned optional field so old saves load, as in AI-029.
- **AI-009 deviations stay deliberate.** Starting bank 45/55/20, one fixed map and the 36x26 size are provisional Unity choices, not regressions.
- **Escalation.** None needed. Any decision to change the AI-009 tick order for attack-move or counterattack should go to the Architect before AI-072 or AI-076 merge.

## Checkpoint

- **Status** Report complete. No source file or backlog edited. No commit.
- **Next action** Coordinator adds AI-072 to AI-081 to the backlog, runs AI-072, AI-073, AI-074, AI-077, AI-079 and AI-080 in parallel as Simulation cards (separate staging worktrees, merge by file area), and queues AI-075 and AI-078 behind AI-070 and AI-048.
