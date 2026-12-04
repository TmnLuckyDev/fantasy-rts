# AI-077 Group gather, builder assignment, cancel and resume of foundations

**Owner** Game Coder. **Tag** Simulation. **Editor** Unity 6000.6.5f1 batch `RunOpeningEconomy`, no Web build.

## Checkpoint 2026-12-05

- **Status** Done for the Simulation scope. Runtime untouched (AI-070 owns it). AI-009 tick order unchanged.
- **Group gather** `IssueGroup(s, team, ids, "Gather", resource, 0, out reason)`, resource 0 gold, 1 wood, 2 stone (the x argument, as `Issue`). All workers or none. Each worker gets a standing cell on the 8-cell ring around the deposit (nearest worker takes the nearest free cell by path, ties lower id, then y, x; the ring is reused when the group is larger) kept in `targetX/Y`. `GatherTick` works only on that cell and restores it after the trip to the Town Hall, so workers spread and never chop on one cell. A stand cell is recognised by shape (passable, unbuilt, touching the deposit), so single `Issue("Gather")` and the Orc workers keep the old behaviour exactly.
- **New codes** `not_worker unknown_resource no_foundation has_builder unreachable complete`, plus the existing `match_ended empty duplicate actor`. Reject leaves the state JSON identical.
- **Builders** `IssueGroup(..., "Build", x, y)` means resume: x,y is the tapped foundation cell. The nearest given worker (path, ties lower id) takes an abandoned foundation (no living `Build` order on it, so after Move-away, Stop, death). Work and HP are kept, no second charge. A foundation with a builder rejects `has_builder`, a finished one `complete` (Phaser `resume-build`, AI-009 "duplicate builder"). Helpers do not speed construction up (Phaser has one builder per site). If the product wants helper speed-up, that is a rule decision for the Architect. `HasBuilder(s, site)` is public for the HUD.
- **Cancel** `CancelFoundation(s, team, foundationId, out reason)`: refund `floor(cost * (duration - work) / duration)` per resource of the building kind (Barracks 40/140: 64 wood, 32 stone; Farm 50/100: 35 and 10), builders go Idle, foundation removed. `FirstMatchEconomy.CancelConstruction` used Barracks cost for Farms; fixed to the kind cost.
- **Saves** No new field, validator (`MatchSaveStore.IsValid`) unchanged; old saves load. Fixtures save and restore at several ticks.
- **Fixtures** 9 keys in an `// AI-077` block: `group_gather_three_workers group_gather_rejects_combat_unit construction_resume_by_other_worker construction_cancel_refund_64_wood construction_cancel_refund_farm group_build_rejects group_gather_save_restore construction_resume_save_restore construction_cancel_save_restore`. `group_build_rejects` is asserted inside the resume fixture. Total marker keys 125.
- **Result** exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with all keys; `orc_milestones` green (258, 1601, 1905, 2794).

## Runtime hook (not applied, for AI-070 or AI-075)

1. With a group selected, GOLD/WOOD/STONE call `FirstMatchSimulation.IssueGroup(state, 0, selectedGroup.ToArray(), "Gather", resource, 0, out _)` when more than one unit is selected; on "" call `Save()`, else `notice = text`.
2. Tapping an own unfinished building with a worker selected: `IssueGroup(state, 0, ids, "Build", cellX, cellY, out _)` (label RESUME, shown when `!HasBuilder(state, site)`).
3. CANCEL on a selected foundation: `CancelFoundation(state, 0, site.id, out _)`, then `Save()`.

## Next action

Coordinator: record AI-077 done; AI-070 wires the three Runtime calls above.
