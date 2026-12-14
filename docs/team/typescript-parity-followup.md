# TypeScript parity · match rules, economy and orders

Source review of the TypeScript implementation and its tests against Unity at `bf26a91`. The scenarios below describe future acceptance evidence. Sequence simulation changes through the existing writer queue and combine interactive checks on one milestone build per the team test budget.

## AI-118 Finite deposits and worker limits

Wire the stock and active-worker settings for gold, wood and stone into the simulation. Support unlimited stock, the exact final partial load, diversion to an explored source when full, and reassignment when a tree is exhausted. AI-113 owns the inspection interface and reads the same visibility-filtered data.

**Acceptance.** Share a capped mine, save just before the last partial delivery, and compare the restored delivery and worker reassignment with an uninterrupted run. Inspection respects current visibility.

Reference: [settings and gathering tests](../../tests/match-settings.test.ts), [depletion tests](../../tests/pop-cap-dismiss-deposits.test.ts).

## AI-121 Time limits and Control Points

Enable the time-limit and Control Points settings. Show the timer, control sites, scores and win reason. Match the reference scoring for timed Classic and Control Points, including draws and the HQ victory route. Keep unlimited Classic as the existing default. Confirm objective-site placement on supported maps before exposing them for this mode.

**Acceptance.** Run the same setup with the two modes and a lopsided bank. At expiry, Classic uses army and resource scoring and Control Points uses territory. Capture the last point after restoring a save and retain the correct result reason.

Reference: [scoring](../../src/server/match-scoring.ts), [control tests](../../tests/control-match.test.ts), [timed-match tests](../../tests/match-settings.test.ts).

## AI-122 Rally points

Let players set a rally for an owned producer and, once AI-139 lands, for an Army Group. Preview the target and allow cancellation on touch and desktop. Apply the reference precedence for newly trained troops and preserve rallies on reload. Coordinate water rally support with AI-163.

**Acceptance.** Assign distinct producer and group points, queue a group recruit, save, reopen and observe where it goes. Cancel targeting or tap an invalid location and verify the previous rally survives.

Reference: [battle input](../../src/client/battle.ts), [rally orders and recruitment](../../src/server/match.ts).

## AI-123 Walls and defensive upgrades

Port adjoining wall segments and the wall/tower upgrade jobs through level five. Reuse the base tower from AI-130d. On touch, preview the wall line and its cost before committing. Route units around built segments and preserve usable coastline where the reference protects it.

**Acceptance.** Place a short wall line, watch units route around it, then upgrade a wall and tower during a match. Restore a mid-upgrade save and verify the level cap and invalid-placement behavior.

Reference: [economy tests](../../tests/economy.test.ts), [tier tests](../../tests/upgrade-tiers.test.ts), [coast rules](../../tests/naval-islands.test.ts).

## AI-169 Settlements and local drop-off

Build the faction's Settlement at an expansion and deliver gold, wood and stone to the nearest completed allied drop-off on the same landmass. Re-evaluate the route when a drop-off becomes unavailable. Cover island expansion when AI-163 lands.

**Acceptance.** Establish an expansion near a deposit, observe the worker use it after completion and re-route when it is destroyed. An unfinished or enemy settlement cannot receive deliveries.

Reference: [gathering and delivery tests](../../tests/match.test.ts), [building definitions](../../src/shared/economy.ts).

## AI-170 Worker construction queues

Extend AI-077 single-site assignment/resume with the reference worker order for finishing multiple assigned foundations. Show current work in the contextual HUD. Clear cancelled or destroyed jobs, carry the queue through save/resume, and return the worker to Idle when the assigned work ends.

**Acceptance.** Assign a worker to several foundations, cancel the active one, and verify it finishes the next valid site and becomes idle. A later unrelated foundation stays untouched.

Reference: [construction assignment tests](../../tests/mobile-controls.test.ts).

### Architecture note (game-architect, 2026-12-11)

Facts: a builder today is a unit with `order == "Building"` and `work == foundationId` (one site; `GroupBuild`, `CancelFoundation`, `TryBuild` in `FirstMatchSimulation.cs`). Save blocks follow the `FirstMatchWalls.cs` pattern (`MatchXxx` class, `version`, `Ensure(s)`; a missing block reads as version 0). Phaser has no dedicated "queue" order: the queue is the list of further foundations the worker is sent to after the current one (`assignWorkers` in `src/server/match.ts`). Order the sub-cards as below; each is one session and one fixture run.

| Sub-card | Chain | Files | Save block | New fixture keys (rule each checks) | Pinned values |
|---|---|---|---|---|---|
| AI-170a Queue block and advance rule (Ready) | Simulation | new `FirstMatchBuildQueue.cs` (`MatchBuildQueue`: per worker id, ordered list of foundation ids, max 8), `FirstMatchSimulation.cs` (Build order with several sites; advance when the active site completes, is cancelled or is destroyed; skip invalid ids; worker returns to Idle when the list empties), verifier | `buildQueue` version 1, appended; absent = version 0 = empty | `queue_assign_three` (3 sites accepted, first active); `queue_cancel_active_advances` (cancel active, worker takes next valid site); `queue_ends_idle` (last site done, order Idle); `queue_unrelated_untouched` (a later foundation not in the list gets no builder); `queue_dead_site_skipped`; `queue_duplicate_builder_rejected` (a site with another builder is refused, as AI-077); `queue_empty_block_default` | None. An empty queue must leave `ToJson` of an unqueued match byte-identical, so omit the block until used (as the seats note in AI-093). Run AI117B, AI143 and AI135 once to prove it. The computer never writes the block |
| AI-170b Save, resume and auto-pick idle worker | Simulation | `FirstMatchBuildQueue.cs`, `FirstMatchSimulation.cs` (`Ensure`/normalise in `Step`; `PickIdleBuilder(s, team, x, y)`: nearest idle worker by path distance, ties lower id, none returns reason `no_idle_worker`), verifier | same block, version stays 1 | `queue_save_roundtrip` (ToJson/FromJson mid-queue then Step equals uninterrupted run); `queue_old_save_v0` (save without block loads, no queue); `queue_damaged_block_repaired` (ids of dead or foreign sites dropped); `autopick_nearest_idle`; `autopick_none_idle_rejects`; `autopick_skips_busy_and_gathering` (a gathering worker is not idle) | None for existing pins. Auto-pick is only called by the player path, never by `FirstMatchComputer` |
| AI-170c Runtime: assign, readout | Runtime | `FirstMatchRuntime.cs` and the command card/HUD file (one writer), `Editor/FirstMatchFixtureVerifier.cs` source checks | none | `hud_builder_current_site` (worker card names the active site and `n more`); `hud_queue_add_by_tap` (with a worker selected, tapping foundations appends); `hud_builder_idle_label` (reads Idle after the list ends); `hud_layout_bottom_30` (bottom block stays at or under 30%, as AI-087) | None (presentation only) |

Rules fixed here: queue cap 8; a foundation can appear in one queue only; cancel and refund stay as AI-077 (`CancelFoundation`); no queue for repair jobs (separate order `Repair`).

## AI-171 Dismissal and demolition

Add contextual actions for dismissing own workers or scouts and demolishing an eligible allied building. Use confirmation on touch and distinguish demolition from cancelling a foundation. Reuse the existing population and production accounting.

**Acceptance.** A cancelled confirmation leaves state unchanged. A confirmed dismissal frees population and a confirmed demolition frees the footprint. A soldier, an enemy unit and the player's Hall are rejected for the respective actions.

Reference: [dismissal tests](../../tests/pop-cap-dismiss-deposits.test.ts), [demolition and repair tests](../../tests/economy.test.ts), [match rules](../../src/server/match.ts).

### Architecture note (game-architect, 2026-12-11)

Phaser rules (`src/server/match.ts` `dismiss` and `demolish`, about line 465): dismiss accepts only own worker or scout units that are not embarked, destroys them with no refund; demolish accepts exactly one own building that is not the headquarters and not a foundation (`buildDuration` unset), destroys it with no refund. Foundations keep using `CancelFoundation` (refund, AI-077). Population is derived from living units and buildings, so destroying them frees pop; queued production of a demolished producer must be refunded or dropped by the same path a destroyed producer uses today (the sub-card must read that path first and reuse it, not add a new one).

| Sub-card | Chain | Files | Save block | New fixture keys (rule each checks) | Pinned values |
|---|---|---|---|---|---|
| AI-171a Dismiss rule (Ready) | Simulation | `FirstMatchSimulation.cs` (`TryDismiss(s, team, ids, out reason)`), verifier | none (no new state) | `dismiss_worker_frees_pop`; `dismiss_scout_ok`; `dismiss_soldier_rejected`; `dismiss_enemy_rejected`; `dismiss_carrying_worker_loses_cargo` (no refund, bank unchanged); `dismiss_builder_releases_site` (foundation back to abandoned, resumable) | None: nothing calls it from the computer. Pins AI117B, AI143, AI135 stay unchanged and are run once |
| AI-171b Demolish rule | Simulation | `FirstMatchSimulation.cs` (`TryDemolish(s, team, id, out reason)`), `FirstMatchTerrain`/occupancy only if the footprint cache needs a clear, verifier | none | `demolish_frees_footprint` (cell placeable again via `FirstMatchPlacement.Check`); `demolish_hall_rejected`; `demolish_foundation_rejected` (reason points to cancel); `demolish_enemy_rejected`; `demolish_producer_drops_queue_and_pop` (queued units refunded or dropped as for a destroyed producer; pop and cap correct, housing cap lowered); `demolish_no_refund` | None for the computer. Housing cap and score/stats (`stats` block unitsLost) must not count a demolition as a loss: add `stats_demolish_not_loss`. Run the three pins once |
| AI-171c Runtime: confirm UI | Runtime | command card file, `FirstMatchRuntime.cs` (one writer), verifier source checks | none | `confirm_dismiss_cancel_unchanged` (cancel leaves state byte-identical); `confirm_demolish_ok`; `confirm_distinct_from_cancel_foundation` (foundation shows CANCEL, building shows DEMOLISH); `confirm_hall_has_no_demolish`; `confirm_two_step_touch` (no one-tap destroy, minimum 44 px targets); `hud_layout_bottom_30` | None |

Rules fixed here: no refund; confirmation is a Runtime concern only (Simulation rules take the final order); dismissal of a mixed selection applies only to the worker and scout members and rejects the whole order if any member is a soldier (Phaser behavior).

## AI-172 Siege units and defensive counterplay

Port trainable siege for races that field it, with reference costs, projectile rules and reach by target type. Reuse AI-141's elite producer work and hand names/art coverage to AI-164. Add the computer's defensive-tower response once the siege producer and validated tower behavior exist.

**Acceptance.** Train siege through normal production, spot a defended site and demonstrate that siege can threaten a researched tower and a wall while keeping its reference reach against troops. Verify the computer can account for the tower defense under its documented strategy.

### Slice note (game-coder, 2026-12-13)

Done (Simulation, 7 keys): `Role.Siege`, one shared kind id "Siege Engine" for Human and Orc (Phaser gives both the same row), stats 165 HP, 28 damage, armor 3, range 185, cooldown 32, radius 13, 245 gold 95 wood, 230 ticks; +16 against structures (walls and towers included), -4 against units, reach 211 against structures and 185 against units (`FirstMatchCombat.SiegeAdjust`, `InReach`, `ReachCells`); it counts as combat and ranged (projectiles, flight cap 12). The art coverage check skips it until AI-164.

Left for later sessions: (1) the elite producer building (AI-141): `Stats.Producer` for the Siege row is null and training, the Heavy/Siege queue bits and population 2 (`used` counts 1 per unit today) wait for it; add the training fixture then (cost, 230 ticks, pop 2, refused without the building). (2) The pathfinder aura +12 (AI-130j). (3) Computer: train siege and the defensive-tower response (computer must stay off until pins are re-baselined). (4) Runtime: card, names ("Siege Engine"; dwarf, elf, undead names come with their races), art.

Reference: [siege tests](../../tests/siege-races.test.ts), [race rules](../../src/shared/race-rules.ts), [computer strategy](../../src/server/computer.ts).

## AI-173 Configurable resource site counts

Enable the existing settings fields for the number of gold, wood and stone sites. Use the reference symmetric placement rules and keep authored defaults intact. Use the same resulting layout in the match, minimap and restored save.

**Acceptance.** Choose non-default counts in the menu and verify the resulting counts and rotational symmetry on a supported map. Reload the match and confirm the same deposit cells. Invalid counts keep the last valid settings.

Reference: [custom map settings tests](../../tests/match-settings.test.ts), [map generation](../../src/shared/map.ts).

## AI-124 Combat formations

Port Line, Compact and Spread with an order preview. Face the movement direction, keep melee ahead of ranged units and resolve blocked slots through the existing pathing and passage rules.

**Acceptance.** Give the same mixed group each formation through a narrow passage. Confirm the preview, front and rear ranks, and arrival without stacking. Reference: [formation rules](../../src/server/formations.ts), [formation tests](../../tests/formations.test.ts).

## AI-167e Public matchmaking

Expose Find opponent and Cancel search through the existing public queue, with practice available while waiting. Preserve the active solo save and avoid joining a match from a cancelled search.

**Acceptance.** Cancel a queue, then requeue and pair two clients while one is in practice. Verify each client enters the correct seat and the prior solo save remains available. Reference: [room logic](../../src/server/rooms.ts), [socket tests](../../tests/socket.test.ts).

## AI-174 Marksmen and Steady Aim

Add the Marksman as an advanced ranged unit with its own training requirements and stats for each faction. Add the Elf's Steady Aim order and cooldown. AI-164 owns names and art coverage.

**Acceptance.** Train a Marksman alongside a regular archer and verify their distinct costs and ranged behavior. Activate Steady Aim on an Elf Marksman and compare damage during the effect and after expiry. Reference: [unit stats](../../src/shared/units.ts), [faction abilities](../../src/shared/race-rules.ts).

## AI-175 Support unit production and abilities

Wire the Elf elite building and Undead smithy to their support units. Expose Mend and Raise the Fallen in the command card. Reuse the corpse, population and summon rules owned by AI-161.

**Acceptance.** Train each support unit through normal production, cast Mend on wounded allies and Raise the Fallen on an eligible corpse, and preserve cooldown and summon state through save/resume. Reference: [faction rules](../../src/shared/race-rules.ts), [race tests](../../tests/races.test.ts).

## AI-176 Computer uses the expanded roster

Extend AI-135's landed economy and wave planner to use the faction-appropriate advanced roster, upgrades, heroes and ability orders from the reference. Reuse AI-172's siege response and AI-136's strategies. Track naval AI under AI-163.

**Acceptance.** In a progression-on match, observe the computer spend resources on research and an eligible late-game roster, then use an available support or hero ability. Preserve the existing First Land behavior. Reference: [computer logic](../../src/server/computer.ts), [computer tests](../../tests/computer.test.ts).

## Checkpoint

AI-118, AI-121–AI-124, AI-167e and AI-169–AI-176 are Backlog. Unity already has a contextual Repair command. Next action for the coordinator: scope AI-118 against the map and settings branches when the Simulation writer is available.

## AI-163a slice 2 (not started): transport load and unload
Slice 1 (Harbor, Transport Ship, Warship rows, coast placement, water-only movement, Warship range strike) is in. Still open under AI-163: board and unload orders with a 30 population cargo (match.ts:28, 594-720), auto-pickup, Transfer, water rally for the Port, mixed land and ship group orders split by kind (match.ts:494-529), ship Retreat, Shattered Isles, the computer using ships, and the Runtime card for Harbor and ship art, build tile and train buttons. Role.Port, Role.Transport and Role.Warship were appended after Role.Marksman and may need re-ordering at merge.
