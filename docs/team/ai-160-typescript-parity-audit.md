# AI-160–AI-168 · TypeScript parity expansion

This wave closes the deliberate gap between the Unity rewrite and the playable TypeScript game. The source of truth is the implementation and tests under `src/` and `tests/`, not a visual imitation. These cards are additive; existing AI-114–AI-124 placeholders should be folded into the cards below when their scopes overlap.

## AI-160 · parity register

Inventory every player-facing TypeScript feature from `src/shared/protocol.ts`, `race-rules.ts`, `map.ts`, `units.ts`, `heroes.ts`, `economy.ts`, `src/client/main.ts`, `game-guide.ts`, `match-settings.ts`, `src/server/rooms.ts`, `formations.ts`, `coast.ts` and the matching tests. For every row record Unity entry point, status, evidence and an owning AI card. Acceptance: no duplicate ID, no unowned missing feature, and every deliberate deferment has a written reason.

## AI-161 · faction identity

Port and expose the exact race names and identities: Valorian Crown (Human), Bloodfang Horde (Orc), Ironbound Clans (Dwarf), Sylvan Covenant (Elf) and Hollow Legion (Undead). Add portrait, short playstyle, colour, seat-independent race selection and meaningful rules: Dwarf armour/Fortress Engineering, Elf concealment/reveal, and Undead corpses/raising with reserved population and expiration. Acceptance: all five cards render at mobile width, mirror matches validate, and a fixture pins each race's 23 entity labels, roster and production overrides.

## AI-162 · land maps

Port the remaining TypeScript land maps: Ashford Crossing Expanded (176×80), Pinewatch Vale (112×64), Ironbreak Pass (144×72) and Twinmere Basin (160×88). Preserve dimensions, bases, deposits, bridges, passages, fog bounds and names. Expose fixed and seeded random starts on eligible maps using the reference mirrored start candidates. Acceptance: select a map and start rule, then reload the same seed, starts and minimap. Reject malformed or unknown maps and preserve the First Land default.

## AI-163 · naval and islands

Implement Shattered Isles (192×112) and the TypeScript naval loop: coast-only Harbor, 30-population transport cargo, warship, coast traversal, auto-pickup, interrupted pickup, own-passenger-only unload/Transfer and coastal attack rules. Acceptance: a practice naval lesson and a skirmish fixture load, transport/unload works on both seats, blocked landings recover after save/load, illegal land/water orders reject with a visible reason, and the land-only maps remain unchanged.

## AI-164 · complete roster and heroes

Expose each race-specific unit/building name and role from `protocol.ts`, `units.ts`, `economy.ts` and `heroes.ts`, including heavy, siege, support, scout, tower, wall, Blacksmith, Stables, Harbor and the two named heroes per race. Acceptance: production sheet, troop bar, guide and selection panel agree on names/costs/requirements; each non-placeholder kind has original Runtime art or an explicit art-gate entry.

## AI-165 · cross-system parity milestone

This is an integration gate, not a replacement for the existing AI-124 formations or AI-139 Army Groups cards. On a landed candidate, run representative matches that combine race identity, map loading, production, formations, save/resume and presentation. Acceptance: no cross-system mismatch in names, ownership, map dimensions, orders or save data; the first-land pinned lane remains unchanged.

## Army Groups and formations (folded into AI-139 and AI-124; not a card)

Folded into AI-139 (Army Groups, Replenish) and AI-124 (formations); this paragraph is kept as their combined acceptance. Port Army Groups and the three formation choices (Line, Compact, Spread), including exclusive membership, wanted-versus-actual replenishment, formation preview, melee-front/ranged-back ordering, passage traversal and persistence. Acceptance: create/edit/replenish/remove a group, save and restore it, and run all three formations through a chokepoint without stacking or losing ownership.

## AI-166 · practice and guide

Port the seven TypeScript practice lessons (intro, build, attack, group, replenish, hero, naval) and the game wiki/how-to-play text. Keep practice isolated from the solo save and make every lesson usable with touch at 412×915. Reuse AI-115/AI-116 as the named parity references rather than creating duplicate cards. Acceptance: each lesson reaches its completion state, explains the next action, and exposes the same unit/building/hero numbers as the production sheet.

## AI-167 · multiplayer parity umbrella

Preserve the TypeScript lobby contract through AI-167a–e. AI-167a owns private create/join, invite sharing, race selection and Ready reset after a settings change. AI-167b owns the transport and authoritative state. AI-167c owns reconnect, restart recovery and forfeit. AI-167d owns a first-player rematch proposal and second-player acceptance. AI-167e owns the public queue and practice while waiting. Validate both the private-room and public-queue journeys at AI-168.

## AI-168 · parity gate

Reviewer and Playtester run a fresh candidate against the TypeScript reference. Cover all five races, all six maps, naval, formations, practice, save/resume, setup/result/rematch and the multiplayer protocol smoke. Acceptance: every parity row is Verified or has a named deviation; no P0 row remains Mangler; evidence records build SHA, editor version, viewport and exact test command. This gate must not silently promote emulated phone evidence to physical-device evidence.

The second review adds [match rules, economy and orders](typescript-parity-followup.md) to the AI-168 gate.

### Source anchors

- Names, rosters and groups: `src/shared/protocol.ts`, `race-rules.ts`, `units.ts`, `heroes.ts`.
- Maps and coasts: `src/shared/map.ts`, `src/server/coast.ts`, `src/server/navigation.ts`, `tests/naval-islands.test.ts`.
- Practice and guide: `src/client/main.ts`, `src/client/game-guide.ts`, `tests/control-match.test.ts`.
- Formations and multiplayer: `src/server/formations.ts`, `src/server/rooms.ts`, `src/server/validate.ts`, `tests/formations.test.ts`, `tests/socket.test.ts`.

## Parity register

Owner: Ash & Iron Expert (Sonnet). Branch `ai-004-first-unity-match`, HEAD `5a81f80`, 2026-12-11. Docs-only; no build, no Phaser run, no Playwright. Unity status comes from the fixture marker in `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs:369` (392 keys), the `Runtime/` and `Simulation/` files, landed commits and the backlog. Phaser behaviour comes from `src/shared/protocol.ts`, `match-settings.ts`, `race-rules.ts`, `heroes.ts`, `map.ts`, `src/client/main.ts`, `game-guide.ts`, `src/server/rooms.ts`, `formations.ts`, `coast.ts`, `computer.ts`, `match.ts` and `tests/`. It extends the 200-row [AI-101 matrix](parity-matrix.md) (older, `7a79c66`) with the landed cards AI-092, AI-093 step 4, AI-094, AI-097, AI-105, AI-106, AI-110, AI-117b, AI-127a, AI-135, AI-143 and TypeScript-only features the matrix lacked (heroes regen, bulk upgrades, cancel-run, worker queues, objective scoring, extended reconnect).

**Status rules.** Done: a fixture key or a played run covers the player action (cited). Partial: code or a narrower rule exists, or only a UI or model half. Missing: nothing in Unity (cards in staging, such as AI-130 and AI-118, count as Missing or Partial at HEAD). Deferred: a written reason. **Evidence** is a key, a commit or a file; "code" means code reading only. Statuses are at HEAD, not for staging.

| ID | Player-facing feature (TypeScript source) | Unity entry point | Status | Evidence | Owner |
| --- | --- | --- | --- | --- | --- |
| **Menu, setup, save** | | | | | |
| P-01 | Main menu, Play, race cards, difficulty row (`main.ts`, `race-picker.ts`) | `FirstMatchFlow`, `FirstMatchSetupScreen` | Done | e0e53c7, b3681ab; `setup_*` keys | AI-092 |
| P-02 | Resume as primary action; confirm before NEW replaces a save (`main.ts:190-204`) | `FirstMatchSetupScreen` | Done | `setup_resume_only_with_save`, `setup_new_confirm_keeps_save` | AI-092 |
| P-03 | Resume card shows race, map, play time, saved-at | none | Missing | D-102 decided, not built | AI-102b |
| P-04 | Save and quit, End match with confirm, finished save cleared on leave | MENU sheet only (`card_menu_sheet`) | Partial | exits and `SaveSummary` not built | AI-102a, AI-102b |
| P-05 | Autosave, pause, cold resume equals uninterrupted run (`solo.ts`, `resume.test.ts`) | `MatchSaveStore` | Done | `save_resume`, `*_save_restore`, `recovery` | AI-004 |
| P-06 | Practice kept apart from the solo save (`solo.ts`) | none | Missing | single slot `first-match.json` | AI-107 |
| P-07 | System back closes one dialog at a time (`native-app.ts`) | Escape deselect only | Missing | code | AI-104 |
| P-08 | Options: sound, box and camera options, stats, exit, reserved-pop detail (`main.ts`) | PAUSE and MENU only | Missing | code | AI-108 |
| P-09 | Solo and Practice work offline, no server wait (`solo.ts`) | whole `Runtime/` | Done | AI-018 Web, `web_template` | AI-018 |
| P-10 | Setup: population cap, start gold/wood/stone, reset, per-field message (`match-settings.ts`) | `FirstMatchSettingsScreen` | Done | 7f73c9a; `settings_screen_*`, `settings_cap_enforced` | AI-106 |
| P-11 | A saved match keeps its own ruleset (`resume.test.ts`) | `MatchState.settings` | Done | `settings_saved_match_keeps`, `settings_old_save_loads` | AI-105 |
| P-12 | Setup: map choice among six maps (`shared/map.ts` `mapOptions`) | `settings.map`; MORE MAPS toast | Partial | two ids only; map menu in AI-144 staging | AI-144, AI-162 |
| P-13 | Setup: fixed or random starts with seed, mirrored start candidates (`map.ts`, `match.ts:176`) | `randomStarts` field only | Missing | field is greyed LATER | AI-162 |
| P-14 | Setup: timed match and Control Points objective | `mode`, `minutes` fields | Missing | greyed LATER | AI-121 |
| P-15 | Setup: stock and worker limit per source | `stock`, `workers` fields | Partial | model only; wiring in staging | AI-118 |
| P-16 | Setup: number of gold, wood, stone sites (`MAX_DEPOSITS` 24) | `sites` field | Missing | greyed LATER | AI-173 |
| P-17 | Setup: progression (Town Hall tiers) switch (`progression`) | `progression` forced false | Missing | in AI-130 staging | AI-130j, AI-131 |
| P-18 | Result: Victory/Defeat/Draw with reason, stats both sides, Play again, Setup (`main.ts:1241`) | `FirstMatchResultScreen` | Done | 39f76b0; `result_stats_columns`, `result_play_again_same_setup` | AI-092 |
| P-19 | Result scoring: army, research, territory score and win reasons time/control (`match-scoring.ts`) | `FirstMatchStats` counters | Partial | `stats_*`; no score or time/control reason | AI-121 |
| **Races and rosters** | | | | | |
| P-20 | Valorian Crown (Human) playable | `FirstMatchRaces` | Done | `races_default_identity`, played | AI-093 |
| P-21 | Bloodfang Horde (Orc) playable, east seat | `FirstMatchRaces`, setup | Done | b3681ab; AI-149 playtest PASS | AI-093 |
| P-22 | Ironbound Clans (Dwarf) incl. Fortress Engineering | none | Missing | code | AI-161 |
| P-23 | Sylvan Covenant (Elf) incl. concealment and reveal | none | Missing | code | AI-161 |
| P-24 | Hollow Legion (Undead) corpses, raise, reserved pop, expiry | none | Missing | code | AI-161, AI-175 |
| P-25 | Race portraits, colours, short playstyle on five cards (`race-picker.ts`) | two cards | Partial | `Blurbs` for Human and Orc | AI-161 |
| P-26 | Seat and race independent; mirror matches (`protocol.ts:7`) | seats block `team`/`race` | Partial | `human_computer_seat_mirrors`; no same-race pick | AI-161 |
| P-27 | 23 race-specific entity labels (`protocol.ts` `entityNames`) | Human and Orc rows | Partial | `races_orc_rows`, `races_role_lookup_total` | AI-164 |
| P-28 | Worker, Blade, Polearm, Ranged, Scout units (Human, Orc) | `FirstMatchTroops` | Done | stats keys; guard a40cc15, 1ddc0b4 | AI-081 |
| P-29 | Marksman unit and Steady Aim (`race-rules.ts:42`) | none | Missing | code | AI-174 |
| P-30 | Heavy unit (Knight/Ogre) and Stables/Elite producer | none | Missing | code | AI-141 |
| P-31 | Siege unit (reach by target type) (`siege-races.test.ts`) | none | Missing | code | AI-172 |
| P-32 | Support unit: Mend, Raise the Fallen (`race-rules.ts:43-48`) | none | Missing | code | AI-175 |
| P-33 | Hero recruit (one at a time), XP, levels, out-of-combat regen (`heroes.ts`) | none | Missing | code | AI-039 |
| P-34 | Vanguard War Cry, Pathfinder Arrow Storm (six nearest) (`hero-abilities.test.ts`) | none | Missing | code | AI-057, AI-058, AI-059 |
| P-35 | Heroes unlock at Town Hall L3 (`idea-bank.test.ts`) | none | Missing | AI-130 spec D-130 | AI-130k |
| P-36 | Race-aware art per unit and building | `FirstMatchKindArt` | Partial | Human and Orc; Orc rows AI-095b | AI-095b, AI-164 |
| **Economy and building** | | | | | |
| P-37 | Gather gold/wood/stone, deliver, repeat; Phaser rate (`economy.ts`) | `Issue("Gather")` | Done | `gather`, `gather_rate_matches_phaser`; a1c55e4 | AI-097 |
| P-38 | Group gather, idle worker cycle, select all workers | `FirstMatchPlacement`, IDLE | Done | `group_gather_*`, `idle_worker_cycle` | AI-077 |
| P-39 | Tap a deposit: type, stock, Gather here (`battle.ts:696`) | none | Missing | `wood_deposit_reject` asserts reject | AI-113 |
| P-40 | Finite stock, empty deposit redirect, per-source worker cap | none | Missing | in AI-118 staging | AI-118 |
| P-41 | Worker and income breakdown; carry shown for workers only | none | Missing | code | AI-078 |
| P-42 | Place Barracks, Farm, Range; ghost, cost, reject reasons (`economy.ts:133`) | `FirstMatchPlacement` | Done | `placement_*`, `build_*_reject` | AI-075 |
| P-43 | Cancel a foundation with refund; resume or replace a builder | `CancelFoundation`, `Resume` | Done | `construction_*` keys | AI-077 |
| P-44 | Worker queue of several foundations; auto-pick an idle worker (`idea-bank.test.ts`) | none | Missing | one site per worker | AI-170 |
| P-45 | Repair friendly building | REPAIR button | Done | `repair_*` keys, `card_repair_only_when_relevant` | AI-079, AI-087 |
| P-46 | Demolish building, dismiss worker or scout, confirmations (`protocol.ts` `demolish`, `dismiss`) | none | Missing | code | AI-171 |
| P-47 | Walls (line placement), Tower, defensive upgrades, bulk upgrade (`wall-line`, `bulk-structure-upgrade`) | none | Missing | code | AI-123, AI-130d |
| P-48 | Blacksmith building and six research lines | none | Missing | in AI-130 staging | AI-130 |
| P-49 | Town Hall tiers L1-5 | none | Missing | in AI-130 staging | AI-130 |
| P-50 | Dwarf Fortress Engineering (seventh upgrade) | none | Missing | code | AI-161 |
| P-51 | Settlement and local drop-off (`economy.ts`) | none | Missing | code | AI-169 |
| P-52 | Harbor, transports, warships | none | Missing | code | AI-163 |
| P-53 | Train Peasant, Scout, Footman, Pikeman, Archer; FIFO queue; cancel newest | command card | Done | `card_*_trains`, `queue_*`, `peasant_*` | AI-087 |
| P-54 | Pay and reserve at accept, release on cancel; spawn waits for pop | `ProductionTick` | Done | `capacity`, `spawn_offset`, `building_loss_release` | AI-004 |
| P-55 | Cancel one training run by revision (`cancel-training-run`) | none | Missing | code | AI-125 |
| P-56 | Global Recruit 1/5/10, Upgrades and Queues panels | none | Missing | code | AI-125 |
| P-57 | Population cap and reserved pop display | `settings.populationCap`, POP | Partial | `settings_cap_enforced`; no reserved figure | AI-108 |
| P-58 | Producer and Army Group rally points | none | Missing | code | AI-122 |
| **Orders and control** | | | | | |
| P-59 | Tap select, box, touch drag box, multi-select (`input.ts`) | `FirstMatchGesture` | Done | AI-110 8833672; `touch_*` | AI-110 |
| P-60 | Tap ground or enemy orders selection; extra finger never orders | `TryWorldTap` | Done | `touch_tap_orders`, `gesture_*` | AI-110 |
| P-61 | Mouse right-click move/attack/gather, left box | `FirstMatchPointer` | Done | `mouse_right_*`, `mouse_left_*` | AI-127 |
| P-62 | Desktop shortcuts A, S, H, Q, Shift and camera QOL | Escape, I | Partial | code | AI-142 |
| P-63 | Move, Attack, Attack-move, Explore, Stop, Retreat buttons | command card | Done | `card_armed_move_attack`, `advance_*`, `explore_*` | AI-087 |
| P-64 | Attack enemy buildings; attack workers | `Issue("Attack")` | Partial | buildings `building_attack_*` (AI-127a); workers AI-147 in staging | AI-147 |
| P-65 | Troop bar: All, per-type chips, hero shortcut, re-tap centres | SELECT ARMY | Partial | `group_select` | AI-126 |
| P-66 | Army Groups: create, exclusive membership, wanted vs actual, priority, rename | none | Missing | `army-groups.test.ts` | AI-139 |
| P-67 | Replenish with preview, stale preview rejected (`army-templates.ts`) | none | Missing | code | AI-139 |
| P-68 | Formations Line, Compact, Spread, melee ahead of ranged (`formations.ts`) | slot order only | Missing | `group_slot_order` is not formations | AI-124 |
| P-69 | Group passage without stacking; blocked-destination reason | `IssueGroup` | Done | `group_passage_*`, `group_blocked_reason` | AI-029 |
| P-70 | Per-unit movement speed (`units.ts`) | none | Missing | code | AI-140 |
| P-71 | Combat: melee reach, armor, cooldown, counterattack, retreat | `FirstMatchCombat` | Done | `melee`, `armor`, `counterattack_*` | AI-004 |
| P-72 | Ranged missiles with flight and landing | `FirstMatchMissiles` | Done | e38164c; `missile_*` | AI-091 |
| P-73 | Combat feedback: swing, hit flash, HP bars, death | `FirstMatchCombatFx` | Done | `attack_anim_*`, `hp_bar_above_head` | AI-089, AI-129 |
| P-74 | Building-attack target ring, destroyed visual and notice | partial | Partial | sim done; presentation pending | AI-148 |
| **Information** | | | | | |
| P-75 | Fog: unknown, explored, visible; hidden targets rejected | `FirstMatchVisibility` | Done | `hidden_attack_reject`, `scouting` | AI-004 |
| P-76 | Resources, pop, notice, rejected-order text | `OnGUI` HUD | Done | `hud_text_14`, `ray_miss_notice` | AI-087 |
| P-77 | Minimap tap; drag, camera rectangle, fog | `DrawMinimap` | Partial | tap done; no drag, no fog | AI-109 |
| P-78 | Map overview, Base button, previous camera | none | Missing | code | AI-109, AI-056 |
| P-79 | Attack alerts: ping, HQ priority, merge, focus (`attack-alerts.ts`) | one notice | Missing | code | AI-056 |
| P-80 | Audio cues for orders, combat, alerts, mute (`audio.ts`) | none | Missing | no `AudioSource` | AI-054 |
| P-81 | Match timer, score, control sites on HUD | none | Missing | code | AI-121 |
| **Modes and maps** | | | | | |
| P-82 | Classic: destroy the HQ, draw rule | `Step` outcome | Done | `victory`, `defeat`, `draw` | AI-004 |
| P-83 | Time-limit Classic scoring; Control Points (96 radius, 180 score) | none | Missing | code | AI-121 |
| P-84 | Ashford Crossing Classic map data, loader, walk, deposits | `FirstMatchTerrain`, `FirstMatchMapData` | Done | ced28b1, 52a4ee8; `map_*` | AI-117b |
| P-85 | Draw the loaded map, map menu, minimap for any size | hard-coded 36x26 grid | Partial | in AI-144 staging | AI-144 |
| P-86 | Skirmish start: Hall, 3 workers, 5 troops, 300/180/120 (`match.ts`) | `NewMatch(setup, SkirmishDefaults())` | Done | cd86346; `skirmish_start_roster` | AI-143 |
| P-87 | Ashford Crossing Expanded 176x80 | none | Missing | code | AI-162 |
| P-88 | Pinewatch Vale, Ironbreak Pass, Twinmere Basin | none | Missing | code | AI-162 |
| P-89 | Shattered Isles 192x112 | none | Missing | code | AI-163 |
| P-90 | Coast rules, transport cargo (30 pop), auto-pickup, unload, Transfer, warship (`coast.ts`) | none | Missing | `naval-islands.test.ts` | AI-163 |
| P-91 | Unity-only development map `first-land` | `NewMatch()` | Done | pinned fixtures | AI-009 |
| **Computer** | | | | | |
| P-92 | Computer plays workers, buildings, mixed growing waves, home defence, rebuilds | `FirstMatchComputer` | Done | 0e0f947; `computer_skirmish_*` | AI-135 |
| P-93 | Easy/Normal/Hard with real knobs | `FirstMatchDifficulty` | Done | 311a6d1, a84579e; `difficulty_*` | AI-094 |
| P-94 | Human or Orc as the computer | `computer_human_milestones` | Done | b3681ab | AI-093 |
| P-95 | Five seeded strategies | none | Missing | code | AI-136 |
| P-96 | Computer uses advanced roster, research, heroes, abilities, naval, tower defence | none | Missing | code | AI-176, AI-172 |
| **Practice and guide** | | | | | |
| P-97 | Practice lesson 1 (First orders) | none | Missing | code | AI-107 |
| P-98 | Practice lessons build, attack, group, replenish, hero, naval | none | Missing | code | AI-166 |
| P-99 | How to play and game wiki from definitions (`game-guide.ts`) | none | Missing | code | AI-166, AI-051 |
| **Multiplayer** | | | | | |
| P-100 | Private room: create or join by code, invite, seats, race, Ready reset (`rooms.ts`) | none | Missing | `socket.test.ts` | AI-167a |
| P-101 | Node transport, ownership and target validation, stale-state rejection (`validate.ts`) | none | Missing | code | AI-167b |
| P-102 | Reconnect to same seat, forfeit, extended 90 s lobby option | none | Missing | `network-lifecycle.test.ts` | AI-167c |
| P-103 | Rematch with first-player proposal, map choice, side swap | none | Missing | code | AI-167d |
| P-104 | Public queue, cancel search, practice while queued | none | Missing | code | AI-167e |
| P-105 | Delta snapshots (`snapshot-delta.ts`) | none | Deferred | wire optimisation, not player-facing; decided with transport design | AI-167b |
| **Platform** | | | | | |
| P-106 | Mobile-width layout, 48 dp targets, safe area | HUD, `FirstMatchHud` | Done | `hud_48dp`, `card_targets_48dp_no_clip` | AI-087 |
| P-107 | Android native app (Capacitor `native-app.ts`) | Unity Android build | Partial | smoke build AI-012; physical Pixel 3 blocked | AI-011 |
| P-108 | iOS native app (`nativeIOS`) | none | Deferred | no Mac or Apple account on this host; Android and Web first; revisit after AI-168 | AI-168 |
| P-109 | Large battles (`massive.spec.ts`, 1000 units target) | `FirstMatchDensityFixture`; lab | Partial | lab S5 only | AI-159, AI-157 |
| P-110 | Balance values guarded against `src/` (`balance.test.ts`) | `balance_guard` | Done | a40cc15, 1ddc0b4 | AI-138 |

### Counts

110 rows: **Done 36, Partial 17, Missing 55, Deferred 2** (P-105 delta snapshots, P-108 iOS; reasons in the rows). Every row has an owner; no ID repeats.

## Card merges

Proposals only; the coordinator applies backlog edits. Retire only with the reason given. None of the retired IDs has a backlog row today; they exist only as names in [parity-matrix.md](parity-matrix.md) section 7.

1. **Duplicate ID AI-166.** This file has two "AI-166" headings. The first (Army Groups and formations) overlaps AI-139 and AI-124. Keep AI-166 = practice and guide (matches the backlog) and retitle the first as a folded note. Done in this commit.
2. **AI-114 (other races)** retired into AI-161 (identity, rules), AI-164 (roster names and art), AI-172, AI-174, AI-175 (siege, marksman, support). Reason: AI-161..175 are finer and carry acceptance; AI-114 never had a row.
3. **AI-115 (remaining practice lessons) and AI-116 (guide and wiki)** retired into AI-166. AI-107 stays as the framework and lesson 1; AI-166 depends on it. Reason: same scope, AI-166 already says it reuses them as references.
4. **AI-117 (maps)**: the placeholder is retired. AI-117a and AI-117b are Done, AI-144 owns presentation, AI-162 owns the four land maps and random starts, AI-163 owns Shattered Isles.
5. **AI-060 (second map with route choices)** retired into AI-162. Reason: Phaser already supplies four more routed maps; an original second map would not close parity.
6. **AI-119 (online)** retired into AI-167a..e. **AI-120 (naval)** retired into AI-163.
7. **Matrix ID collisions.** The matrix named AI-127 (Army Groups) and AI-128 (balance test), but the backlog uses AI-127 for the Codex integration and AI-128 for the live playtest. Army Groups is AI-139 and the balance test is AI-138 (Done). Treat the matrix names as void.
8. **AI-111 (stutter fix)** retire. Reason: AI-100 (02836ad) did not reproduce the hitch; reopen as a new card only if AI-153 or a phone run measures one.
9. **AI-112 (first run at real zoom)** merge into AI-050 (observe new players) and AI-055. Reason: same observation set; AI-112 needs a placeholder-free HUD that now exists.
10. **AI-123 scope trim.** Matrix rows 4.12, 4.20..4.24 assign Harbor, Settlement, elite producer and Smithy to AI-123. Reassign them: Harbor to AI-163, Settlement to AI-169, elite to AI-141, Smithy and tiers to AI-130. AI-123 keeps walls, towers, structure upgrades and bulk upgrade.
11. **AI-078 scope.** The Attack-move, Explore and Repair buttons landed with AI-087. Reduce AI-078 to the worker and income breakdown, carry display and repair estimate; move the alert ping and focus to AI-056 (alerts) and AI-109 (minimap).
12. **Overlap kept separate:** AI-125 owns the upgrade sheet shell, AI-130j fills it with the six lines; AI-126 (troop bar) and AI-139 (group chips) share a Runtime UI, so AI-139 reuses the bar, not a new one; AI-142 keeps only the remaining desktop shortcuts, since AI-110 and AI-127 landed mouse and touch.
