# AI-029 Group through the passage (ST-03), phase 1

Owner: Game Coder (Opus, medium). Branch `ai-004-first-unity-match`, base `c42e8e6`, rebased onto the branch head before commit. Staging worktree `.tmp/ai029-unity-20261204` (Library copied from `.tmp/ai027-unity-20261204`). Unity 6000.6.5f1, Editor batch mode, Windows 10.0.19045. Scope: `Simulation/FirstMatchSimulation.cs` and an `// AI-029` block in `Editor/FirstMatchFixtureVerifier.cs`. `Runtime/` untouched (AI-033). No Web build.

## Reproduction before the change (`c42e8e6`)

- There is no group order. The runtime issues one `Move` per selected unit, with the tapped cell as the target.
- Six Footmen given `Move (23,13)` one by one all end on `(23,13)`. The new fixture keeps this baseline for the single-unit `Move` (unchanged on purpose) as the first assertion of `group_passage_runs`.
- Friendly units are passable (AI-009 line 47), so walking units also share passage cells freely.

## Design

- **Command.** `FirstMatchSimulation.IssueGroup(state, team, int[] unitIds, order, x, y, out string reason)`. `order` is `"Move"` (destination x,y) or `"Retreat"` (own headquarters, x,y ignored). It returns `""` when accepted, otherwise the notice text. `reason` is a stable code: `match_ended`, `empty`, `duplicate`, `actor` (foreign, dead, missing or headquarters; rejects the whole list), `unknown_order`, `blocked_destination` (rock, deposit, out of bounds), `no_room`, `no_headquarters`. A rejection changes nothing.
- **Destination slots.** Each unit gets its own free cell within 4 path steps of the destination (`GroupSlotSteps`). Slots are ordered by path distance, then squared distance, then lower y, then lower x. Units are ordered by path distance to the destination, then by lower ID, and the nearest unit takes the nearest slot. A slot is free when it holds no structure, no friendly unit outside the group, and is not the target of another friendly `Move`. A Human group ignores hostiles on cells it cannot see, so the choice leaks nothing. A visible hostile cell is skipped.
- **Replaces the order.** Every unit gets a plain `"Move"` order with `targetX/Y` = its slot and `work = 0`, so a redirect or retreat overwrites the previous order (Move, Gather, Attack, Stop, ...). Cargo is kept, as with the single `Move`. A unit holding a queued stride is reset to `Pace - 1`, so it steps on the next tick and never carries an old wait. Retreat is a group `Move` to slots around the own Town Hall, never on it.
- **Passage queue.** The passage cells are `(17..18, 11..14)`. In `Walk`, once a `Move` stride is due, a passage cell held by another friendly unit that is still walking a `Move` is treated as blocked. The unit takes the other lane if that also makes progress. Otherwise it holds the stride (`movement` keeps counting past `Pace`) for at most `PassageWaitTicks = 20`, then passes through as AI-009 allows. The bound makes a head-on deadlock impossible, so the last unit always arrives. `NextCell` uses the same rule, so a held unit previews its own cell. Without friendly movers in the passage the path is identical to before, so all single-unit traces are unchanged.
- **Determinism and save.** Integer state only, actor order unchanged, no change to the AI-009 tick order. No new `MatchState` field: slots live in `targetX/Y`, the queue wait in `movement`, and the order stays `"Move"`. Old saves load and the presentation sees no new order string.

## Fixture keys (appended to `AI004_OPENING_FIXTURES_SUCCEEDED`)

| Key | What `Step` proves |
| --- | --- |
| `group_passage_runs` | Three runs with 6 units through the passage: 6 Footmen west to east to `(23,13)`, 6 Footmen east to west to `(12,13)`, and 4 Footmen plus 2 Peasants from a spread start to `(24,17)`. Every unit visits a passage cell, moves at most one cell per step and never stands on rock or a deposit. A replay gives identical JSON. |
| `group_last_unit` | The tick when the last unit arrives ends the order. Logged per run. |
| `group_no_stack_arrival` | Each unit ends Idle on its own slot. No two units share a cell. |
| `group_passage_queue` | No two walking group units share a passage cell on any tick. Run 1 holds strides (9 held ticks). No hold exceeds `PassageWaitTicks`. |
| `group_redirect` | At tick 45, with 2 units in the passage, a group Move to `(24,6)` replaces the order. All units end on the new distinct slots, none on an old slot. |
| `group_retreat` | Redirect, then Retreat one tick later: all end on distinct slots around the Town Hall `(5,13)`, never on it, west of the ridge. |
| `group_blocked_reason` | `(17,5)`, `(2,9)`, `(33,17)`, `(9,18)`, `(0,5)`, `(40,13)` give `blocked_destination` with notice text and identical state JSON. |
| `group_reject_whole` | Empty, duplicate, foreign (#7), headquarters (#1), missing (#99), unknown order and finished match are each rejected as a whole with their code. |
| `group_fog_slots` | A hidden Grunt on `(23,13)` leaves all slots unchanged. A visible Grunt cell, a friendly unit's cell and another Move's destination are never slots. |
| `group_save_restore` | Save and restore through `MatchSaveStore` at ticks 44, 45, 46 and 50 (mid-passage) give JSON at the end tick identical to the uninterrupted run. |

Run log lines:

```
AI029_GROUP_PASSAGE run=1 goal=23,13 last_unit=43 last_kind=Footman last_cell=24,13 last_order=Idle last_tick=126 queue_holds=9
AI029_GROUP_PASSAGE run=2 goal=12,13 last_unit=45 last_kind=Footman last_cell=11,12 last_order=Idle last_tick=126 queue_holds=0
AI029_GROUP_PASSAGE run=3 goal=24,17 last_unit=40 last_kind=Footman last_cell=24,18 last_order=Idle last_tick=135 queue_holds=0
AI029_GROUP_REDIRECT at_tick=45 end_tick=144
AI029_GROUP_RETREAT at_tick=46 end_tick=171
```

Mutation evidence: with `Queues` forced false, `Logs/ai029-mutation-queue.log` fails on `group run 1 no two walking units share passage cell 17,13 at tick 45`. The fix was then restored.

## Known limits

- The passage queue applies only to `Move`. Gather, Build, Attack and Raid walkers still pass friendly units, as before (A64-03 friendly stacking for pursuers remains).
- Slots are fixed when the order is accepted. A unit that later stops on another unit's slot (for example a single `Move` issued afterwards) can still cause stacking on arrival. The single `Move` keeps the tapped cell and does not reserve.
- A `Move` may still end on a hidden enemy's cell (AI-009 passability). A hidden hostile structure on a slot stops that unit next to it, which is the existing Move rule.
- `no_room` and `no_headquarters` exist but have no fixture: on `first-land` every open cell has at least 6 free cells within 4 steps, and the headquarters loss ends the match.

## Phase 2 Runtime hook (for after AI-033 releases `Runtime/`)

1. Selection: keep a sorted `List<int> selectedGroup` next to `selected` (presentation-only, never saved). Box or multi-tap selection fills it.
2. In `FirstMatchRuntime` the ground tap currently calls `Issue("Move",x,y,0)` (`FirstMatchRuntime.cs:179`). When `selectedGroup.Count > 1`, call `FirstMatchSimulation.IssueGroup(state, 0, selectedGroup.ToArray(), "Move", x, y, out var reason)` instead. Add a RETREAT HUD button that calls the same with `"Retreat"`.
3. On `reason == ""`: same accept path as `Issue` (marker per slot via `presentation?.ShowMarker(u.targetX,u.targetY,MarkerKind.Move)`, then `Save()`). On `reason != ""`: call the existing `Reject(text, x, y, true)` so the blocked destination gets the red marker and the notice. Log `AI029_GROUP_ORDER reason=<code> units=<n> at=<x>,<y>` for the playtester.
4. No save change and no new order string, so `MatchSaveStore` and `AshAndIronPresentation` need no change. `NextCell` already previews a held unit on its own cell.

## Checkpoint 1, 2026-12-04, phase 1 implemented and green

- Status: phase 1 done for the Coder, pending review. Phase 2 (Runtime wiring and played evidence) waits for AI-033.
- Files: `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Check: `FirstMatchFixtureVerifier.RunOpeningEconomy` in the staging worktree, exit 0, full marker with every earlier key plus the 10 AI-029 keys, `Exiting batchmode successfully now!`. Log `.tmp/ai029-unity-20261204/unity/Logs/ai029-fixtures.log`.
- Next action: rebase onto the branch head (AI-027 follow-up `de59270`, 72 keys), re-run the fixtures on the rebased commit and commit.

## Checkpoint 2, 2026-12-04, rebased and re-verified

- Status: phase 1 done for the Coder, pending review. Phase 2 is blocked on AI-033 releasing `Runtime/`.
- Rebased onto `69df1bd`, which includes the AI-027 follow-up `de59270`. The one conflict, in the `RunOpeningEconomy` call list and marker, was resolved by keeping both: `VerifyOrcPopulationCap` and `orc_pop_cap=1` plus the AI-029 block and its 10 keys. Source commit `c2a57fa`.
- Check on `c2a57fa`: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with 82 keys (72 earlier + 10 AI-029), the same `AI029_*` lines as above, `AI027_ORC_MILESTONES` unchanged (`war_barracks_ready=258 first_raid=1601 end_tick=2794`), `Exiting batchmode successfully now!`, no `Fixture failed`, no `error CS`. Log `.tmp/ai029-unity-20261204/unity/Logs/ai029-fixtures-c2a57fa.log`.
- Next action: the Game Reviewer checks the slot, queue and rejection rules against ST-03 and AI-009. After AI-033, a phase 2 Runtime task wires the hook above, and the Playtester records one redirect in the middle of the passage.

## Checkpoint 3, 2026-12-04, phase 2 Runtime wiring and review follow-ups (staging `.tmp/ai029b-unity-20261204`)

- Status: implemented, fixtures green (95 keys), web candidate built; see Checkpoint 4 for the frozen candidate and SHA.
- Source commit `5a4e5ef` on top of `c819394`. Files: `Runtime/FirstMatchRuntime.cs`, `Runtime/FirstMatchHud.cs`, `Runtime/FirstMatchGesture.cs` (new `FirstMatchGroup`, `GroundRoute`), `Simulation/FirstMatchSimulation.cs` (one-line `ClearHold`), `Editor/FirstMatchFixtureVerifier.cs`. `AshAndIronPresentation.cs`, `MatchSaveStore.cs` and the save format are unchanged.
- **Group selection (chosen: SELECT ARMY HUD button).** A 48 dp button in a new group row (HUD row 1, between the orders row and the build row, labelled `SELECT ARMY (n)`) selects every living own Footman or Grunt into a presentation-only `selectedGroup` (never serialized, cleared on tap-select, NEW and load, pruned of the dead each frame; fewer than two is no group). It is a button, so touch and mouse behave the same and it cannot interact with pan, pinch or drag. Workers join no group; tapping a single unit returns to single selection.
- **Group Move.** With a group, a clean ground tap calls `IssueGroup(state,0,ids,"Move",x,y,...)`; with one unit it still calls `Issue("Move")`. Attack on an enemy and STOP also apply to every group unit (per-unit `Issue`).
- **RETREAT.** Second button in the group row (danger tone plus the text label), sends `IssueGroup(...,"Retreat")` for the group, for one selected unit, or rejects `empty` with nothing selected.
- **Feedback.** Rejection: notice text via `Reject(text,x,y,true)` (red marker and toast path; RETREAT uses no world marker). Acceptance: a Move marker on each unit's assigned cell, `WillWalk` per unit, then `Save()`. The selected panel shows `ARMY  n UNITS` and `Tap ground: group move`. Selected units keep the selection ring (colour) and the panel text carries the count.
- **Log.** `AI029_GROUP_ORDER reason=<code|ok> units=<n> at=<x>,<y> order=<Move|Retreat> tick=<t>`, plus `AI029_GROUP_SELECT units=<n> tick=<t>`.
- **HUD cost.** The bottom panel is one row (52 layout units) taller. Row indexes: 0 orders, 1 group, 2 build, 3 system (`FirstMatchHud.OrdersRow/GroupRow/BuildRow/SystemRow`).
- **A29-01 head-on (done).** `group_head_on`: two 6-unit groups cross west-east and east-west. Both groups arrive on distinct cells, `AI029_GROUP_HEAD_ON end_tick=129 held_ticks=280 max_hold=20 release_after=20 shared_after_release=6`. The 20-tick release is reached; sharing a passage cell happens only for a unit released at `Pace+19`, as in AI-009 line 47. No unit is held longer than the bound.
- **A29-02 deviation (recorded).** Single `Move` orders also queue in the passage lanes (x 17..18, y 11..14): a Move behind a walking friendly Move holds its stride for at most 20 ticks, unlike AI-009 line 47 (friendly units passable). Orc AI issues no `Move`, so `orc_milestones` is unchanged. `single_move_queues` pins it: six single Moves through the crowded passage hold strides (`six_holds=9`, bounded) and all arrive; a pair also arrives (`pair_end_tick=64`).
- **A29-04 (fixed).** `Issue` now clamps `movement` to `Pace - 1` on an accepted Stop, Gather or Move (`ClearHold`, same as `IssueGroup`). `hold_cleared` takes a held unit (movement above Pace) and proves all three.
- **A29-05 (pinned).** `group_slot_order`: slots follow (path distance, squared distance, lower y, lower x) and the nearest unit takes the first one. Run 1 exact list: `#40=23,13 #41=23,12 #42=22,13 #43=24,13 #44=23,14 #45=22,12`.
- **Fixture keys added (8):** `group_head_on single_move_queues hold_cleared group_slot_order group_select group_tap retreat_layout gesture_no_group_order`. Existing keys all green. `group_tap` checks Route (Group, Single, None), the group tap through `IssueGroup`, a blocked tap rejected with no state change, RETREAT with one or no selected unit, and that the Runtime source routes through `IssueGroup` and logs `AI029_GROUP_ORDER`. `retreat_layout` checks four screens (420x740, 412x915 with insets, 360x800, 320x568): both group controls at least 48 dp, inside the safe area, text widths for 14 px. `gesture_no_group_order` runs pan, pinch, HUD start, cancel and long hold: zero orders and unchanged JSON, and one clean tap is the only path to a group order.
- Check: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, marker with 95 keys, `Exiting batchmode successfully now!`. Log `unity/Logs/ai029b/fix5.log`. Not mutation-tested for `hold_cleared`.
- Known limits: `SELECT ARMY` includes all Footmen on the map including those far from the camera; no box select. A29-03 (Gather, Attack or Build source order replaced by a group Move) is still untested; A29-06 ridge-split slots remain a playtest watch.
