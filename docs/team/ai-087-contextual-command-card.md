# AI-087 Contextual command card (design brief)

Owner of this brief: Mobile UI Expert (Sonnet). Implementer: Game Coder, `Runtime/` only, after AI-075 releases `FirstMatchRuntime.cs`. No Unity file was edited. Branch `ai-004-first-unity-match`.

Evidence layer: **code and document reading only.** No build was run, no emulation, no device. Every number below is a layout calculation from `FirstMatchHud.Compute` (layout units, `scale = min(w/420, h/740)`), to be proven by the fixtures and the Playwright list at the end. Not read for this brief: AI-005 mobile criteria and the AI-024 latency budget in full. Feedback timing is therefore specified as "same frame as the tap" and left unmeasured. `docs/team/ai-075-placement-ui.md` does not exist yet; the BUILD hand-off to AI-075 is a contract, not a reading.

## 1. Problem and measurements

Today (`FirstMatchHud.cs`) the bottom block is `76 + 5 x 48 + 4 x 4 + 16 = 348` layout units, 47% of 740. Five fixed rows are always drawn whatever is selected: orders (GOLD WOOD STONE MOVE ATTACK STOP), select (IDLE, SELECT, DESELECT), group (SELECT ARMY, WORKERS, RETREAT), build (BARRACKS, FARM, TRAIN FOOTMAN, CANCEL), system (PAUSE, SAVE, NEW). A Footman shows GOLD, WOOD and STONE, a worker shows ATTACK and TRAIN FOOTMAN, and NEW sits two rows from the build controls. The land strip is about 288 px at 420x740. MOVE and ATTACK are inert today (`FirstMatchRuntime.cs:424` only sets a notice); the real orders come from tap context (ground = Move, enemy = Attack).

What Phaser does (`src/client/main.ts:603-690`, `drawSelection`): one `commandContext` (`economy` for workers, `army` for units, empty for nothing), one contextual primary button (`economyAction`: Build for a worker, Train for a producer, Construction for a foundation, Manage otherwise), `gather-open` only with workers, `explore` only with a Scout, `group-retreat` only for a group, `formation` only for non-workers, `deselect` hidden with no selection, and touch collapses the rest behind `battle-more`. So the parity rule is: **commands follow the selection; one slot opens a sub-sheet.** This brief copies that rule, not the Phaser DOM.

## 2. Decisions

| Question | Decision | Why |
| --- | --- | --- |
| Fixed block | Resources and POP, MENU (top bar); IDLE (n), selection panel with DESELECT, minimap (bottom strip) | The three things a player checks every few seconds stay visible and never move. |
| Card height | **Constant 2 rows of 48 dp** (blank slots are not drawn), not a card that grows and shrinks | A bottom edge that moves with the selection moves `IsHud` and the camera viewport, so taps near the edge would sometimes hit land and sometimes the HUD. A constant 186-unit block gives the Playtester one boundary. One-row states use the lower row and put a hint line in the upper row. |
| Columns | 4 equal slots, 98 x 48 at 420 wide, 4 gap | 98 dp fits `BARRACKS` and two-line labels. 3 slots would make `ATTACK MOVE` and `TRAIN PIKEMAN` clip. |
| Thumb reach | **Lower row = the frequent action, upper row = secondary.** The lower row sits 12 units above the bottom (plus `InsetB`) | Worker: GOLD WOOD STONE BUILD. Combat: ATTACK, ATTACK MOVE, MOVE, STOP. Producer: the TRAIN buttons. |
| Mixed group | **Tab switch, not the union.** The card shows the dominant type, one slot (upper, column 2) flips to the next type present | Union is 10 buttons (GOLD WOOD STONE BUILD REPAIR ATTACK ATTACK MOVE MOVE STOP RETREAT) against 8 slots, and it moves every button out of its learned position. The tab keeps the pure-type layout, so muscle memory carries over. MOVE, STOP and RETREAT already act on the whole group, so nothing is lost. Default tab: larger count, ties Army then Workers then Scouts. REPAIR is omitted in a mixed group (select the workers alone to repair). |
| HOLD | **Dropped.** | `Simulation/` has no Hold order. `Stop` ends `Idle`, and an `Idle` unit already strikes in reach (`FirstMatchSimulation.cs:343`) and answers `CallDefenders`. A HOLD button that does the same as STOP is two buttons for one meaning. If a real hold-position is wanted it is a Simulation card, then a slot. The Coder confirms in a fixture that a stopped Footman and Archer strike in reach before this is final (`card_stop_holds_and_strikes`). |
| SELECT box mode | **Keep the SELECT toggle.** Replace nothing with long-press drag. Slot upper row, column 3, on every card that commands units, and on the empty card | See section 3. |
| DESELECT | A 48 x 48 `X` inside the selection panel, drawn only with a selection | Frees the select row. Same call as today (`Deselect()`, Escape). |
| Menu | One 48 x 48 `MENU` button at the top-left of the top bar. It opens a sheet with PAUSE/RESUME, SAVE and NEW. NEW needs a second tap within 3 s (`NEW?`) | Removes the system row (52 units). Rare and destructive actions belong where the thumb does not rest. The ASH & IRON wordmark leaves the in-match bar and stays on the menu sheet and the start page. |
| TRAIN labels | Two lines, `TRAIN` over the unit name (`FOOTMAN`), cost in the notice and the disabled state | `TRAIN FOOTMAN` is already clipped at 412x915 (AI-084 finding 1). Two lines at 98 wide cannot clip a 7-letter unit name. |

## 3. SELECT toggle versus long-press drag

Keep the toggle. Tradeoffs on touch:

| | SELECT toggle (kept) | Long-press then drag (rejected) |
| --- | --- | --- |
| Gesture conflict | None. With it off, a drag pans (AI-023 rule, unchanged). With it on, a drag is only a box. | A hold of about 350 ms must be told apart from a slow tap and from the start of a pan. Finger tremor on a 5 inch screen moves 6 to 10 px in that time, which is more than the pan dead zone, so the box would fire by accident or never fire. |
| Missed or accidental | One extra tap, visible state (brass fill, label `SELECT ON`, notice). The risk is forgetting it is on: the next tap on ground is rejected, not issued, so nothing bad happens (AI-070). | An accidental hold starts a box while the player is panning, and an expected hold turns into a pan. The failure is silent. |
| Latency | Box starts at touch-down, no delay. | Adds the hold time before feedback, against the AI-024 budget. |
| Discoverability | A labelled button. | None on touch. Needs a tutorial line. |
| Testability | Playwright and CDP can drive it exactly. | Timing-dependent, flaky on emulation, not provable without a device. |
| Cost | One 98 x 48 slot. | Zero slots. |

The slot cost is paid for by the lower row freed elsewhere. Mitigation for "forgot it is on": the toggle auto-clears after one successful box (single-shot), unless the player double-taps it, which latches it. Latching is shown by the label `SELECT ON` and a brass border. This is a behaviour change from AI-070 (which stays on until toggled off); the Coder keeps AI-070 latching as the default and adds single-shot as `FirstMatchSelection.SingleShotBox = true` only if the Playtester reports stuck-on mode. Do not change it speculatively.

## 4. Geometry (layout units, 420 wide, scale 1)

```
y 0     +------------------------------------------------+  top bar (unchanged height 104 + InsetT)
        | [MENU] GOLD  WOOD  STONE  POP                  |  MENU 48x48 at left, resources keep 4 x 70
        |        notice, 2 lines                         |
        +------------------------------------------------+
        |                  LAND  (454 px at 420x740)     |
        |                                                |
y 554   +------------------------------------------------+  bottom block starts (740 - 186)
        | [IDLE ] [portrait name  HP  X ]  [  MAP      ] |  strip  62  (>= ControlH)
        | [ (n) ] [ ======== bar        ]  [           ] |
        | [slot0] [slot1] [slot2] [slot3]                |  upper row 48
        | [slot4] [slot5] [slot6] [slot7]                |  lower row 48  (thumb row)
        +------------------------------------------------+  12 margin + InsetB
```

- Bottom block = `8 + max(62, ControlH) + 4 + 2 x ControlH + 4 + 12 = 186` units at scale 1, 25.1% of 740. At 412x915 (scale 0.981): 182 px of 915 = 19.9%. At 360x800 (scale 0.857, `ControlH` 56): about 21%. At 320x568 (scale 0.762, `ControlH` 63): 28.6%. Insets (bottom 34 px on a gesture phone) are added on top and are not counted in the 30% rule (the gate is the layout block, the Playtester also records the inset-inclusive figure).
- Land strip at 420x740: 740 - 104 - 186 = 450 px (was 288). Roughly 56% more land.
- Slot x: `left + 8 + c x (98 + 4)`, `c = 0..3`, width from `inner = width - InsetL - InsetR - 16`: `(inner - 12) / 4`. Slot y: upper `strip.yMax + 4`, lower upper + `ControlH` + 4.
- Strip: IDLE button `76 x max(62, ControlH)` at left, `IDLE` over `(n)` on two lines. Panel from `left + 88` to `minimap.x - 4` (220 at 420). Minimap `96 x 62` at the right (unchanged jump behaviour). Panel `X` button is `ControlH` square, flush to the panel's right edge, so its target is at least 48 dp at every scale. (Today's 62 unit panel is 47 dp at scale 0.762, which is why the strip is `max(62, ControlH)`.)
- Panel text: single unit keeps the 48 x 48 portrait, line 1 `KIND #id`, line 2 `HP a / b` (width about 108). A group drops the portrait (width about 156) and uses two lines: `3 Footmen` and `2 Peasants`. Drop `CARRY` here (F-076-01, AI-078).
- Top bar keeps its height. `MENU` takes the title's place (`Title` rect becomes `Menu`, 48 x 48). Notice stays.
- Safe area: `InsetL`, `InsetR` shrink `inner`; `InsetB` is added under the lower row (`Bottom.height += InsetB`); `InsetT` unchanged. Nothing is drawn under the notch or the gesture bar.
- `IsHud(pixelY)` keeps the same shape (`BottomPixels` is now constant for the whole match), so the camera and tap routing need no change.

## 5. Card by selection state

Legend: `[ ]` empty slot (not drawn), `(a)` armed state (pressed look: brass fill, `>` after the label), lower row is the thumb row. Labels are the exact strings. Two-line labels are written `A/B`.

### 5.1 Nothing selected

```
 upper | hint: Tap a unit, or pick a group.   (across slots 0-2) | [ SELECT ]
 lower | [ SELECT/ARMY (n) ] [ WORKERS/(n) ] [          ] [          ]
```
Lower row `SELECT ARMY (n)` slot 4, `WORKERS (n)` slot 5, slots 6-7 empty. Upper row: hint text in slots 0-2, `SELECT` slot 3 (`SELECT ON` when latched). Counts are live (`FirstMatchGroup.Army(state).Length`, `FirstMatchSelection.Workers(state).Length`); a button with count 0 is muted and shows the existing reject notice on tap. No ATTACK, no GOLD.

### 5.2 Worker(s) selected (one or a group of workers)

```
 upper | [ MOVE ] [ STOP ] [ REPAIR* ] [ SELECT ]
 lower | [ GOLD ] [ WOOD ] [ STONE   ] [ BUILD  ]
```
`REPAIR` shows only when the selection holds a worker, `wood >= 1`, `stone >= 1`, and at least one own completed building or Hall has `hp < FirstMatchSimulation.RepairMaxHp(b)` and `order != "Building"`. Otherwise slot 2 is empty. In a mixed group slot 2 is the tab (5.7).

### 5.3 Build sub-card (worker, after BUILD)

```
 upper | hint: Pick a building, then tap the land.       |
 lower | [ BARRACKS ] [ FARM ] [ RANGE ] [ BACK ]
```
`BACK` returns to 5.2. `BARRACKS`, `FARM`, `RANGE` start the AI-075 placement ghost; while the ghost is active the whole card is owned by AI-075 (its PLACE / CANCEL). A building the player cannot afford is muted and the tap shows `Need N wood and M stone.` (`FirstMatchTroops.BuildWood/BuildStone`); it does not close the sub-card. The sub-card closes on BACK, on placement start, on deselect, or on any selection change. Costs go in the notice, not in the label (`BARRACKS` is 8 letters, the widest label at 98).

### 5.4 Combat units selected (Footman, Pikeman, Archer, Grunt-class)

```
 upper | [ RETREAT ] [        ] [        ] [ SELECT ]
 lower | [ ATTACK  ] [ATTACK/MOVE] [ MOVE ] [ STOP  ]
```
`ATTACK` and `MOVE` are armed commands (5.8). A default tap still works unarmed: ground = Move, enemy = Attack, friendly = select (AI-023, AI-067, unchanged), so a new player gets an order from one tap and the buttons are the precise form.

### 5.5 Scout selected

```
 upper | [        ] [        ] [        ] [ SELECT ]
 lower | [ EXPLORE ] [ MOVE ] [ STOP ]
```
No ATTACK (a Scout cannot attack, `IsCombat` is false), no RETREAT needed (`IssueGroup(.., "Retreat")` accepts it, but it is not offered; the Scout is the player's cheapest unit and runs by MOVE). A group of Scouts shows the same.

### 5.6 Buildings

Town Hall (own, complete):
```
 upper | hint: Peasant 50g. Scout 85g. Queue n.
 lower | [ TRAIN/PEASANT ] [ TRAIN/SCOUT ] [ CANCEL/(n) ]
```
Barracks:
```
 lower | [ TRAIN/FOOTMAN ] [ TRAIN/PIKEMAN ] [ CANCEL/(n) ]
```
Archery Range:
```
 lower | [ TRAIN/ARCHER ] [ CANCEL/(n) ]
```
Foundation (own, unfinished):
```
 upper | hint: Barracks 41%. No builder.   (or: Barracks 41%. Worker #3 building.)
 lower | [ RESUME ] [ CANCEL ]
```
`RESUME` is drawn only when `!FirstMatchSimulation.HasBuilder(state, site)`; with a builder it is replaced by a muted `BUILDING` label (not tappable). No SELECT slot on building cards (the player taps away to leave).

### 5.7 Mixed group (tab)

```
 upper | [ MOVE ] [ STOP ] [ ARMY>/(2) ] [ SELECT ]      (workers tab, 3 workers + 2 Footmen)
 lower | [ GOLD ] [ WOOD ] [ STONE ]    [ BUILD  ]
```
Tab label names the type it switches to and its count: `ARMY>`, `WORKERS>`, `SCOUTS>`. Flipping is local UI state (`cardTab`), it never changes the selection. The tab is hidden when the selection is one type. Orders that apply to a type are sent only to that type: `GOLD/WOOD/STONE/BUILD` to the workers (AI-077 `IssueGroup Gather` is all-workers-or-none, so the Runtime must pass the worker ids only), `ATTACK`, `ATTACK MOVE` to combat (AI-070 already lets a Peasant reject and the Footmen go), `EXPLORE` to Scouts. `MOVE`, `STOP`, `RETREAT` go to everyone.

### 5.8 Enemy selected

No card. The panel shows the enemy kind and HP, the card area shows one hint line: `Enemy. Tap your units to command them.` This is a new capability (today an enemy tap with no selection is a reject, `FirstMatchRuntime.cs:188`). P2: ship it last, behind the fixture `card_enemy_info_only`. With an own selection, tapping an enemy remains Attack.

### 5.9 Terminal and paused

- Outcome set: the card is one full-width `NEW` in the lower row (as AI-070 does). No other button is drawn.
- Paused: the card is replaced by one full-width `RESUME` in the lower row. Selection panel and minimap stay.

## 6. Armed commands (input rule)

`MOVE`, `ATTACK`, `ATTACK MOVE` and `REPAIR` arm a one-shot command, `armed` in `FirstMatchRuntime`. Today they only print a notice.

- Arming: the button turns brass (`(a)`, label gets `>`), the notice says what to tap (`Tap the ground to move.` / `Tap an enemy to attack.` / `Tap the ground to attack-move.` / `Tap a damaged building.`).
- A tap in the land strip consumes the armed command: valid target issues the order and clears `armed`; an invalid target (ATTACK on ground, MOVE on a wall) shows the AI-023 reject toast and **keeps `armed`** so one wrong tap does not cost a re-arm.
- `armed` clears on: the same button again, STOP, DESELECT, any selection change, the match ending, pause, or the next valid order.
- MOVE armed overrides the tap-near-friendly selection rule (otherwise the player cannot move onto a spot beside a friendly unit). A tap near a friendly unit while MOVE is armed issues the Move.
- A HUD tap never reaches the land (existing `IsHud` rule), so a card tap can never also be a world tap. A box drag started while a command is armed cancels `armed` only if SELECT is on.
- Feedback: arming repaints in the same `OnGUI` frame. The feedback-to-game-action latency (tap on land to `Issue`) is already one frame. Not measured here.

## 7. Button to Simulation call (exact)

`ids` = `FirstMatchSelection.OrderIds(state, order, selectedGroup, selected)` filtered to the type the button targets. `x,y` = tapped cell. Single versus group: one id uses `Issue`, two or more uses `IssueGroup`. `notice = ""` means accepted, then `Save()`; otherwise `Reject(notice)`.

| Button | Arms? | Call | Source |
| --- | --- | --- | --- |
| GOLD, WOOD, STONE | no | one worker: `FirstMatchSimulation.Issue(state, 0, id, "Gather", resource, 0, 0)`; two or more: `FirstMatchSimulation.IssueGroup(state, 0, workerIds, "Gather", resource, 0, out reason)`; resource 0 gold, 1 wood, 2 stone | AI-077 hook 1 |
| BUILD | no (opens 5.3) | none | AI-075 |
| BARRACKS, FARM, RANGE | no | begin the AI-075 ghost for kind `"Barracks"`, `"Farm"`, `"Archery Range"`; ghost validity from `PlacementError(state, kind, x, y)`; confirm with `TryBuild(state, 0, workerId, kind, x, y, out reason)` where `workerId` is the lowest id in the selected workers | AI-073, AI-081 hook 3 |
| REPAIR | yes | tap a damaged own building `b`: one worker `Issue(state, 0, id, "Repair", 0, 0, b.id)`; group `IssueGroup(state, 0, workerIds, "Repair", 0, 0, out reason, b.id)`. Show only when `b.hp < FirstMatchSimulation.RepairMaxHp(b)` and `b.order != "Building"` | AI-079 hook |
| MOVE | yes | tap ground: one unit `Issue(state, 0, id, "Move", x, y, 0)`; group `IssueGroup(state, 0, ids, "Move", x, y, out reason)` (existing `IssueGroupOrder("Move", x, y)`) | AI-029 |
| ATTACK | yes | tap enemy `e`: per unit `Issue(state, 0, id, "Attack", e.x, e.y, e.id)` (existing loop in `Issue`, a Peasant in the group rejects, the rest go) | AI-023 |
| ATTACK MOVE | yes | tap ground: one unit `Issue(state, 0, id, "Advance", x, y, 0)`; group `IssueGroup(state, 0, combatIds, "Advance", x, y, out reason)`. In `IssueGroupOrder` and `Issue` the `world` flag must also be true for `"Advance"` | AI-072 hook |
| STOP | no | per unit `Issue(state, 0, id, "Stop", 0, 0, 0)` for every selected unit; clears `armed` | existing |
| RETREAT | no | `IssueGroup(state, 0, ids, "Retreat", 0, 0, out reason)` (existing `IssueGroupOrder("Retreat")`); also used for a single unit | AI-029 |
| EXPLORE | no | one Scout `Issue(state, 0, id, "Explore", 0, 0, 0)`; several `IssueGroup(state, 0, scoutIds, "Explore", 0, 0, out reason)`; pass Scouts only, a mixed list rejects whole with `GroupActor` | AI-074 hook |
| TRAIN PEASANT | no | **no Simulation call exists.** `FirstMatchTroops.Trains` has no Town Hall row. Until a Simulation card adds it (Game Coder, Simulation, new backlog item), the button is not drawn and the Town Hall card is `TRAIN SCOUT`, `CANCEL` | gap |
| TRAIN SCOUT | no | `string n = FirstMatchScout.Train(state, 0)`; `""` then `Save()`. Cost `FirstMatchScout.GoldCost` (85) | AI-074 hook |
| CANCEL (Town Hall) | no | `FirstMatchScout.CancelNewest(state, 0)`; count `FirstMatchScout.Hall(state, 0).queued` | AI-074 hook |
| TRAIN FOOTMAN, TRAIN PIKEMAN | no | `FirstMatchTroops.Train(state, 0, producer.id, "Footman" or "Pikeman", out reason)`; producer = the selected Barracks. Notice = `FirstMatchTroops.TrainNotice(reason, kind)` | AI-081 hook 1 |
| TRAIN ARCHER | no | `FirstMatchTroops.Train(state, 0, producer.id, "Archer", out reason)`, producer = the selected Range | AI-081 hook 1 |
| CANCEL (Barracks, Range) | no | `FirstMatchTroops.CancelNewest(state, 0, producer.id, out reason)`; **replaces `CancelLastHumanRecruit`** (flat 75 refund is wrong for a Pikeman, AI-081 review F-081-02); ship with the Pikeman button | AI-081 hook 2 |
| RESUME (foundation) | no | `IssueGroup(state, 0, builderIds, "Build", site.x, site.y, out reason)` where `builderIds` = every own worker with no living `Build` order (Simulation picks the nearest). Show only when `!HasBuilder(state, site)` | AI-077 hook 2 |
| CANCEL (foundation) | no | `FirstMatchSimulation.CancelFoundation(state, 0, site.id, out reason)` then `Save()`. Notice gives the refund | AI-077 hook 3 |
| SELECT ARMY (n) | no | `SelectArmy()` (unchanged) | AI-029 |
| WORKERS (n) | no | `SelectWorkers()` (unchanged) | AI-070 |
| IDLE (n) | no | `SelectIdleWorker()` (unchanged) | AI-048, AI-070 |
| SELECT | no | `ToggleSelectMode()` (unchanged) | AI-070 |
| `X` (panel) | no | `Deselect()` (unchanged) | AI-070 |
| MENU | no | opens the sheet: `PAUSE/RESUME` (existing pause code), `SAVE` (`Save()`), `NEW` (`NewMatch()` after a second tap) | existing |
| tab (`ARMY>` ...) | no | sets `cardTab`, no Simulation call | UI |

Rules for every button: respect `FirstMatchCombat.CanAcceptGameplay` and `paused` the way `Issue` does now; every Simulation reject goes to `Reject(...)` unchanged (notice, toast, marker).

## 8. Order of slots and rationale

| State | Upper row (slot 0..3) | Lower row, thumb (slot 4..7) |
| --- | --- | --- |
| Nothing | hint x3, SELECT | SELECT ARMY, WORKERS |
| Workers | MOVE, STOP, REPAIR (if relevant), SELECT | GOLD, WOOD, STONE, BUILD |
| Build sub-card | hint x4 | BARRACKS, FARM, RANGE, BACK |
| Combat | RETREAT, -, -, SELECT | ATTACK, ATTACK MOVE, MOVE, STOP |
| Scout | -, -, -, SELECT | EXPLORE, MOVE, STOP |
| Mixed | MOVE, STOP, tab, SELECT (worker tab) or RETREAT, -, tab, SELECT (army tab) | the type's lower row |
| Town Hall | hint | TRAIN PEASANT (when it exists), TRAIN SCOUT, CANCEL (n) |
| Barracks | hint | TRAIN FOOTMAN, TRAIN PIKEMAN, CANCEL (n) |
| Range | hint | TRAIN ARCHER, CANCEL (n) |
| Foundation | hint | RESUME, CANCEL |

Principles: the most frequent action of a type is slot 4 (bottom-left, under the right thumb's rest). STOP and RETREAT are never next to GOLD. CANCEL is always the last used slot of its row, so a double-tap on TRAIN cannot reach it. SELECT is always slot 3, MOVE and STOP keep their relative order across cards. Fixed positions mean a slot is either the same button or empty, never a different command in the same place for the same selection type.

## 9. Fixture keys the Coder adds

Appended to `AI004_OPENING_FIXTURES_SUCCEEDED`. Pure helpers go in a new `Runtime/FirstMatchCommandCard.cs` (`Slots(selectionKind, tab, flags) -> string[8]`, `Rects(layout, selectionKind)`), so the fixtures need no scene.

| Key | Proves |
| --- | --- |
| `card_empty_no_attack` | Nothing selected: slots contain no ATTACK, MOVE, STOP, GOLD, WOOD or STONE; SELECT ARMY, WORKERS and SELECT present. |
| `card_worker_shows_gather` | A worker (and a group of three workers): GOLD, WOOD, STONE, BUILD, MOVE, STOP in the exact slots of section 8; no ATTACK, no RETREAT, no TRAIN. |
| `card_combat_hides_gather` | Footman, Pikeman, Archer: ATTACK, ATTACK MOVE, MOVE, STOP, RETREAT; no GOLD, WOOD, STONE, BUILD. |
| `card_scout_explore_only` | Scout: EXPLORE, MOVE, STOP, SELECT; no ATTACK, no RETREAT, no gather. |
| `card_mixed_tab` | 3 Peasants + 2 Footmen: default tab Workers, tab slot reads `ARMY>`, flipping gives the combat card, REPAIR absent, selection unchanged; ties Army, Workers, Scouts; the Gather call receives worker ids only. |
| `card_build_subcard` | BUILD gives BARRACKS, FARM, RANGE, BACK; BACK returns; a selection change or deselect closes it; the unaffordable kind is muted and does not close the sub-card. |
| `card_repair_only_when_relevant` | REPAIR absent with no damaged building, absent with `order == "Building"`, absent with no wood or stone, present with a worker and a damaged completed Barracks. |
| `card_townhall_trains` | Town Hall: TRAIN SCOUT and CANCEL (n) (TRAIN PEASANT only once a Simulation call exists); CANCEL count = `Hall.queued`. |
| `card_barracks_range_trains` | Barracks: TRAIN FOOTMAN, TRAIN PIKEMAN, CANCEL; Range: TRAIN ARCHER, CANCEL; the legacy flat-75 cancel is not reachable. |
| `card_foundation_resume_cancel` | RESUME shown with no builder, replaced by `BUILDING` with one; CANCEL always; CANCEL refunds the AI-077 amounts. |
| `card_enemy_info_only` | Enemy selected: no command slot, no SELECT; hint only. |
| `card_terminal_new_only` | Outcome set: only `NEW`, full width; paused: only `RESUME`. |
| `card_armed_move_attack` | MOVE then a tap issues Move and clears `armed`; ATTACK then a ground tap rejects and keeps `armed`, then an enemy tap issues Attack; STOP, DESELECT, selection change, pause and the same button clear `armed`; ATTACK MOVE issues `Advance` (single and group). |
| `card_orders_match_simulation` | Each button of section 7 produces the same state JSON as the direct Simulation call named in the table (same call, same arguments). |
| `card_bottom_share_le_30` | At 420x740, 412x915, 360x800 and 320x568 (insets 0), for every state in sections 5.1 to 5.9: `Bottom.height * Scale / screenHeight <= 0.30` and constant across states (no layout change with selection). Records the inset-inclusive figure for 412x915 with `InsetT 24, InsetB 34` and 320x568 with `InsetB 34` (must be <= 0.36). |
| `card_targets_48dp_no_clip` | Every drawn slot, IDLE, `X`, MENU, minimap and sheet button is at least 48 dp by 48 dp (`rect * Scale`), inside the safe area, on the four viewports plus 412x915 with insets. Every label (including the two-line TRAIN, ATTACK MOVE, SELECT ARMY (n), WORKERS (n), CANCEL (n) and `SELECT ON`) measured with the production `GUIStyle` and `FontUnits(scale)` fits width and height with 2 units padding; the widest single word is `BARRACKS`. Slots do not overlap and keep at least 4 units between them. |
| `card_panel_fits` | Panel lines fit for single units, `4 Footmen`, `2 Peasants` and the longest `PIKEMAN #99 HP 120 / 120`; `X` does not overlap the text; no overlap with IDLE or the minimap. |
| `card_menu_sheet` | MENU opens PAUSE/RESUME, SAVE, NEW; NEW needs a second tap within 3 s (`NEW?`) and a first tap alone does not start a match; after the outcome only NEW. |
| `card_hud_boundary_constant` | `IsHud` boundary equals `BottomPixels` in every state, so a tap on land just above the card never lands on the card and the reverse. |

Updated (not new) fixtures: `hud_safe_area`, `retreat_layout`, `deselect`, `terminal_no_resume`, `selection_panel_counts` read the row constants (`SelectRow`, `GroupRow`, `BuildRow`, `SystemRow`, `RowCount`) and must move to the new constants (`CardRows = 2`, `CardCols = 4`, `StripH`). Remove `TRAIN FOOTMAN` clip allowance from any fixture.

Diagnostics: on every card change the Runtime logs `AI087_CARD state=<empty|worker|build|combat|scout|mixed|hall|barracks|range|foundation|enemy|terminal|paused> tab=<n|workers|army|scouts> armed=<none|move|attack|advance|repair> slots=<comma list, empty slots as "-"> bottom_px=<n> screen=<WxH>` so the Playwright run can assert without OCR.

## 10. Playwright list (Playtester, frozen Web build, normal entry point)

Record build SHA, port, and the layer on every line: **browser touch emulation (CDP, Pixel 7 profile) or mouse; neither is a physical phone.** Viewports 420x740 (gameplay zoom) and 412x915, DPR 1 for geometry, DPR 2.625 emulated touch for one pass. Console errors expected 0. Read state with `readWebMatch` and the `AI087_CARD` log lines (Unity flushes logs in batches, so wait for the line, do not rely on timing).

1. **Fresh match, nothing selected.** `AI087_CARD state=empty`. Slots show SELECT ARMY (n), WORKERS (n), SELECT only. Screenshot `card-empty`. Measure the bottom block height from the screenshot (rows of HUD frame colour): <= 30% of the viewport (<= 222 px at 740). Pass if no ATTACK, MOVE, STOP, GOLD, WOOD or STONE button is drawn.
2. **Worker.** Tap a Peasant. `state=worker`, slots GOLD, WOOD, STONE, BUILD (lower) and MOVE, STOP (upper). Tap GOLD: orders log `AI023_ORDER order=Gather`; tap WOOD, STONE likewise. Pass if each order reaches the worker once and no ATTACK or TRAIN is shown.
3. **Footman.** Tap a Footman. `state=combat`, ATTACK, ATTACK MOVE, MOVE, STOP, RETREAT. GOLD, WOOD, STONE, BUILD absent. Tap ATTACK, tap the ground: toast, still armed. Tap an enemy: `AI023_ORDER order=Attack`, armed cleared.
4. **ATTACK MOVE.** Arm it, tap ground: Footman order `Advance`; hit the enemy in passing (state read).
5. **MOVE armed beside a friendly unit.** Arm MOVE, tap the land adjacent to a friendly unit: Move issued, no selection change.
6. **Scout.** Train a Scout, select it: `state=scout`, EXPLORE, MOVE, STOP; no ATTACK. Tap EXPLORE: order `Explore`.
7. **Mixed.** Select a SELECT-mode box over 3 Peasants and 2 Footmen: `state=mixed tab=workers`, tab reads `ARMY>`; GOLD gives `Gather` to the workers only (Footmen unchanged); flip the tab, ATTACK shows; selection count unchanged.
8. **Build sub-card.** Worker, BUILD: BARRACKS, FARM, RANGE, BACK. BACK returns to the worker card. BUILD then BARRACKS hands over to the AI-075 ghost (verify once AI-075 is in): the card is not clickable through the ghost.
9. **Producers.** Select the Town Hall: TRAIN SCOUT, CANCEL (n). Select the Barracks: TRAIN FOOTMAN, TRAIN PIKEMAN, CANCEL; queue one of each, CANCEL (n): refund 75 then 105 (not a flat 75). Select a Range: TRAIN ARCHER, CANCEL.
10. **Foundation.** Place a Barracks, send the builder away, tap the foundation: RESUME, CANCEL; RESUME gives the Build order; with a builder the slot reads `BUILDING`. CANCEL refunds as AI-077.
11. **DESELECT `X`.** Visible only with a selection, 48 x 48, clears selection and card returns to empty.
12. **Menu.** MENU opens PAUSE, SAVE, NEW. A single NEW tap does not start a match. After the outcome only NEW.
13. **Reach and size.** For every state, bounding boxes from the screenshot: every drawn control >= 48 dp tall and wide, no two overlapping, gap >= 4, all inside the viewport and inside the safe area (412x915 with a 24 / 34 px inset profile, and a 360x800 and 320x568 spot check). No clipped label (crop all slots at 3x, compare to the `AI087_CARD` slot list). The `TRAIN FOOTMAN` clip from AI-084 finding 1 must be gone at 412x915.
14. **No layout jump.** Select, deselect, select a building, pause, and end the match: the bottom edge pixel row (the top of the strip) is at the same y in all of them (+/- 1 px).
15. **Gesture conflict.** SELECT off: a drag from the land into the card issues nothing, a pan across the strip edge does not move the HUD, a tap on the card never reaches the land (no order, no marker). Pinch with a finger down on the card cancels. SELECT on: box still works; the single-shot option is not enabled.
16. **Accidental taps.** Double-tap TRAIN FOOTMAN twice: exactly two units queued, CANCEL not triggered. Tap STOP twice: one order.
17. **Same scenario before and after (comparison).** Opening 5-minute economy (select worker, GOLD, build a Barracks, train one Footman): count taps to complete (new card <= old row count) and time from selection to GOLD order; record n=3 per viewport.
18. **Safe area.** On the 24 / 34 inset profile, nothing drawn within the inset and the lower row at least 12 units plus 34 px above the physical bottom.
19. **Not provable in this layer** (must stay `Unverified` until a phone): thumb reach on a real hand, physical missed-tap rate, system gesture bar conflict, real safe-area values on a notched device.

Acceptance in one line: for each state the `AI087_CARD` slot list equals section 8, the bottom block is <= 30% and constant, every control is >= 48 dp, no label is clipped, and the fixtures `card_*` are green with the earlier 176+ keys.

## 11. Dependencies, order and risks

- Order: AI-075 (placement ghost, build menu) releases `FirstMatchRuntime.cs`; then AI-087. AI-078 (ATTACK MOVE, EXPLORE buttons, CARRY fix, 412 clipping) and AI-085 (TRAIN PIKEMAN/ARCHER, CancelNewest) become slot wiring on this card, so they should be folded into AI-087 or sequenced right after it. Doing them first rebuilds the five-row layout this card removes.
- AI-075 hand-off: the BUILD sub-card is the entry to its ghost; the ghost owns the card region while active. AI-075 must not add a sixth row or a separate build bar.
- Missing capabilities the card needs: (a) TRAIN PEASANT Simulation hook (none exists), (b) tap-to-select of an own building (not verified in `Runtime`, the card needs a `selectedBuilding`), (c) enemy info selection (P2), (d) the armed-command state. (b) and (d) are input-architecture changes several assignments will build on. Recommend an Opus Game Coder or an Opus review of the `armed` and `selectedBuilding` contract before AI-078 and AI-085 start.
- Risk: `ControlH` grows below scale 1, and the bottom block grows with it (28.6% at 320x568). That is inside the target but near it. If a smaller phone matters, drop the strip to `ControlH` and shrink the minimap, do not drop to one row.
- Risk: removing the system row hides SAVE and NEW behind MENU. The autosave on every order (`Save()`) is the real save path, so this costs nothing.
- Unverified: the exact label widths (all computed, none measured), the idle button copy `IDLE (n)` on two lines, whether Stop strikes in reach for every combat kind, building selection by tap, TRAIN PEASANT.

## Checkpoint, 2026-12-05

- Assignment AI-087, role Mobile UI Expert. Status: design brief done. Evidence layer: document and code reading, no build, no emulation, no device.
- Changed files: `docs/team/ai-087-contextual-command-card.md` only. Backlog, checkpoint and Unity files untouched, nothing committed.
- Completed: geometry (186 units, 25.1% at 420x740), 12 card states with mockups, mixed-group tab decision, SELECT toggle kept with the touch tradeoff, button to Simulation table, slot order, 18 fixture keys, `AI087_CARD` log contract, 19-step Playwright list.
- Test results: none run (design only).
- Open issues: no TRAIN PEASANT Simulation call; HOLD has no Simulation order (dropped); building tap-selection and enemy info selection unverified; AI-075 doc absent; AI-005 and AI-024 not re-read.
- Exact next action: Coordinator records AI-087 brief done and dispatches the Game Coder (Opus) for the Runtime card once AI-075 releases `FirstMatchRuntime.cs`, with AI-078 and AI-085 wiring folded in.

## Implementation

Game Coder (Opus), 2026-12-05 to 2026-12-06. Staging worktree `.tmp/ai087-unity-20261205`, rebased onto `ce4d039` (it includes AI-089, AI-090, AI-095, AI-097 and AI-093 step 1).

### Commits

1. `refactor(ai-093)`: AI-093 step 0. `MatchState` and `MatchUnit` move unchanged from `Runtime/FirstMatchRuntime.cs` to `Simulation/FirstMatchState.cs`, still in namespace `AshAndIron.Game`. Fixture `state_move_byte_identical`: the opening script is saved at tick 400, loaded and continued to tick 1000. Its SHA-256 equals the hash recorded from the pre-move tree at `a7e4cb4`, `7a5a44cb...ab05a3`, 5441 bytes. Before AI-097 changed the gather ticks, the hash at `42f6708` was `70e2c1df...`, 5442 bytes, and it also matched. AI-093 step 1 (byte-identical default match) leaves the hash unchanged at `ce4d039`.
2. `feat(ai-087)`: the contextual command card. It adds `Runtime/FirstMatchCommandCard.cs` (pure: card state, slots, labels, rects, armed order, dispatch) and rewrites `FirstMatchHud.cs` (strip and card geometry). `FirstMatchRuntime.cs` gets the OnGUI card, the MENU sheet, armed taps and the train and cancel hooks. `FirstMatchSelection.cs` adds a filtered `Counts` and the Pikeman, Archer and Scout kinds. The commit adds 20 fixtures in the `// ---- AI-087 ----` block and updates 13 existing HUD fixtures to the new geometry.
3. `fix(ai-087)`: a fast tap on a MENU sheet item no longer reaches the land (see Playwright).

### What the player gets

- The bottom block is a constant 186 units at 420x740 (25.1%). It has a strip (IDLE (n), selection panel with an X of at least 48 dp, minimap) and a 2x4 card. MENU at the top left opens PAUSE (RESUME when paused), SAVE and NEW; NEW asks `NEW?` and needs a second tap within 3 s. After the outcome the sheet and the card show only NEW. Shares: 412x915 20.1%, 360x800 21.6%, 320x568 29.1%. With a 34 px bottom inset: 412x915 23.9% and 320x568 35.1%. The inset case is over 30% only at 320x568, as section 11 forecast.
- The card shows only what applies to the selection:
  - workers: MOVE, STOP, (REPAIR when relevant), GOLD, WOOD, STONE, BUILD;
  - BUILD sub-card: BARRACKS, FARM, RANGE, BACK; unaffordable items are muted and say what is missing;
  - combat units: RETREAT, ATTACK, ATTACK MOVE, MOVE, STOP;
  - Scout: EXPLORE, MOVE, STOP;
  - Town Hall: TRAIN PEASANT, TRAIN SCOUT, CANCEL (n);
  - Barracks: TRAIN FOOTMAN, TRAIN PIKEMAN, CANCEL (n);
  - Range: TRAIN ARCHER, CANCEL (n);
  - foundation: RESUME or BUILDING, CANCEL;
  - placement: CONFIRM, CANCEL;
  - enemy: info only;
  - nothing selected: SELECT, SELECT ARMY (n), WORKERS (n);
  - mixed group: a tab slot (`ARMY > (n)`, `WORKER > (n)`, `SCOUT > (n)`); the default is Army, then Workers, then Scouts.
- Training goes through `FirstMatchTroops.Train` and cancelling through `FirstMatchTroops.CancelNewest`. No Runtime file writes `queued` (fixture `runtime_never_writes_queued`, a regex over `Runtime/*.cs`).
- The panel uses `MaxHp` and `BuildMaxHp` for HP. CARRY shows for workers only. The portrait is drawn only where the text still fits.
- Desktop: A arms ATTACK MOVE, S is STOP and Escape disarms or closes. These keys go through the same `CardKey` path as the buttons.

### Armed-command contract

- `FirstMatchRuntime.armed` is `"move" | "attack" | "advance" | "repair" | ""`. MOVE, ATTACK, ATTACK MOVE and REPAIR set it. The armed button is filled brass and outlined, and a banner over the land says what to tap.
- The next clean world tap is resolved by `FirstMatchCommandCard.ArmedOrder` and sent through `Execute`. A clean tap is a `FirstMatchGesture.Up` tap: no pan, pinch or cancel, and not started on the HUD. `Execute` uses `Issue` for one unit and `IssueGroup` for a group, except Attack and Stop, which go per unit as before.
- An accepted order clears `armed`. A miss or a Simulation reject keeps it and shows the reject toast, so one wrong tap costs no re-arm.
- It also clears on: the same button again, STOP, RETREAT, EXPLORE, BUILD, a tab flip, X or DESELECT, Escape, any selection change (`SelectionKey` covers unit, group, selected building and enemy), pause and the outcome.
- Tap priority: open MENU sheet (the tap closes it), then placement ghost, then armed command, then site selection, SELECT-mode toggles and the default tap rules. So MOVE beside a friendly unit moves the selection instead of selecting the friend.
- `selectedBuilding` is the selected site (`siteSel`) or the single selected Town Hall unit. Building cards come from that.
- A box drag with SELECT on changes the selection and so disarms. A drag that starts on the card never issues an order (Playwright step 15).

### Desktop shortcuts (master prompt section 3)

- Added: A (ATTACK MOVE, armed) and S (STOP).
- Open:
  - Right-click to order. This is the Codex branch's `mouseOrder`, for AI-127.
  - Shift-queue. Shift is box-append today; queued orders need a Simulation order queue.
  - Q (no defined meaning yet).
  - H (hold). See the HOLD finding below.

### Deviations from the brief

- The lower row is a 4-slot grid, or a 3-wide grid (`Card3`) for the build sub-card, producers, foundation, placement and the empty card. This lets the longest two-line labels (`BARRACKS`, `TRAIN PIKEMAN`) fit at 320x568 at 14 CSS px.
- Tab labels are singular and two-line (`WORKER\n> (3)`) so they fit at 320x568.
- An armed button gets no `>` suffix. It is filled brass and outlined, with a banner over the land, because the suffix clipped at 320x568.
- RESUME on a foundation uses the selected workers if there are any; otherwise the nearest free workers (`FreeWorkers`), so RESUME works from a site tap with nothing else selected.
- TRAIN SCOUT uses `FirstMatchTroops.Train` with the Scout kind, the same path as the other units.
- HOLD finding: the brief's premise that "a stopped unit strikes in reach" is false. The existing key `stop_no_strike` proves a stopped Footman does not strike. I did not add `card_stop_holds_and_strikes`. A real hold-position needs a Simulation card first.
- Presentation views for Pikeman and Archer were not touched; AI-089 owns `AshAndIronPresentation.cs`.

### AI-092 hook

`RequestNewMatch()` (MENU NEW? confirmed, or the terminal card NEW) is the single entry point. Today it calls `NewMatch()`. The setup screen replaces that call. `card_menu_sheet` pins the hook line. No AI-092 file existed at HEAD.

### Clash points with `playtest/desktop-controls-20261205` (Codex, 964ab23) for AI-127

1. `FirstMatchRuntime.Update` mouse block: its `mousePan` and `mouseOrder` gestures and `UpdateMouse` replace the block where AI-087 added A, S and Escape and the `SelectionKey` disarm.
2. `FirstMatchHud.Compute(..., bool desktop)` and its notice constants: `FirstMatchHud.cs` was rewritten here (strip plus card; `Rows`, `Title`, `RowWeights` and `SystemRowRect` were removed). Port its desktop flag onto the new `Compute`.
3. `TryWorldTap(point, append, mouse)`, with the `SelectUnit` refactor of the enemy-tap branch: AI-087 inserted the menu-close, armed-tap and `SelectEnemy` branches in the same function.
4. Its OnGUI edits to the old rows (`r0` to `rs`) no longer apply. Those rows are now the card.
5. `touchControls` hides SELECT: SELECT is now card slot 3.
6. Its `flow` references (AI-092 hook) should call `RequestNewMatch()`.
Right-click order and an armed command should share `ArmedOrder` and `Execute`.

### Validation

- Fixtures at `cbe7fc9` (`RunOpeningEconomy`, Unity 6000.6.5f1 batch): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with 238 keys. These are the 217 keys at `ce4d039`, plus `state_move_byte_identical`, plus 20 AI-087 keys; none were dropped. Milestones `war_barracks_ready=260 first_raid=1601 hq_attacked=1954` and `AI083_PASSIVE end_tick=3742 outcome=Defeat` are unchanged from the base.
- Playwright (`.tmp/ai087-drive.mjs`, mouse, DPR 1, served on 4192, screenshots in `unity/Logs/ai087/`): see the checkpoint.
- Leak repro (`.tmp/ai087-menu-leak.mjs`, 420x740, mouse): before the fix, a fast click on SAVE and on RESUME each gave the selected Footman a Move (`AI023_ORDER order=Move unit=5 x=1 y=20`), and PAUSE logged a paused reject. On `cbe7fc9`, SAVE, PAUSE and RESUME log only `AI087_MENU` and the card line.

## Checkpoint, 2026-12-06 (Game Coder)

- Assignment AI-087 (and AI-093 step 0), role Game Coder (Opus). Status: Done in staging. Landing on `ai-004-first-unity-match` by cherry-pick follows this commit.
- Commits on `ce4d039`:
  - `8bb74ed` refactor(ai-093);
  - `b99fd32` feat(ai-087);
  - `cbe7fc9` fix(ai-087) menu leak;
  - this docs commit.
- Changed files:
  - `unity/Assets/AshAndIron/Simulation/FirstMatchState.cs` (new);
  - `Runtime/FirstMatchCommandCard.cs` (new);
  - `Runtime/FirstMatchHud.cs`;
  - `Runtime/FirstMatchRuntime.cs`;
  - `Runtime/FirstMatchSelection.cs`;
  - `Editor/FirstMatchFixtureVerifier.cs`;
  - this report.
- Not touched: `AshAndIronPresentation.cs` and the AI-092 files.
- Fixtures: exit 0, 238 keys, milestones 260/1601/1954, passive Defeat 3742, `AI093_STATE_MOVE sha=7a5a44cb... bytes=5441`, `AI087_BOTTOM` shares as in the Implementation section.
- Candidate:
  - Web build `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6512484` from `cbe7fc9`, exit 0.
  - `Web.wasm.gz` SHA-256 `a51cfd4f533a09afd71f1112c2824325747ee0b13f5cbaf41e4c787a0fdf87b8`.
  - `Web.data.gz` SHA-256 `341c6b48a56d22350031941a44b7c9a6515c9e308e663d29e929297c5a31c614`.
  - Served on 4192 from the staging worktree.
  - check-web: Pixel 7 emulation PASS, desktop Chromium 1440x900 PASS.
- Playwright on that build (`.tmp/ai087-drive.mjs`, mouse, DPR 1) at 420x740 and 412x915, errors=0 at both:
  - Passed:
    - empty card;
    - worker GOLD, STONE and WOOD give Gather;
    - ATTACK armed: a ground tap keeps it with the reject toast, and the same button disarms;
    - ATTACK MOVE gives Advance;
    - armed MOVE beside a friendly unit gives Move;
    - mixed box: the workers tab, WOOD (`AI077_GROUP_GATHER units=3`, Footmen stay Idle), then the flip to the army tab;
    - BUILD sub-card and BACK;
    - FARM placement and CONFIRM (after a `unit_in_way` reject, a second spot was tried);
    - foundation CANCEL (`AI077_CANCEL reason=ok`);
    - foundation RESUME (`AI077_RESUME reason=ok`), after which the card shows BUILDING;
    - X gives the empty card;
    - Town Hall TRAIN PEASANT and TRAIN SCOUT; CANCEL (2) refunds the newest (Scout, 85 gold);
    - Scout EXPLORE;
    - MENU: one NEW tap does not reset the match; PAUSE freezes the tick and shows the RESUME card;
    - a drag into the card issues nothing;
    - `bottom_px` is constant: 186 at 420x740 and 184 at 412x915.
  - Not reached: ATTACK on a live enemy. No raider came close enough on screen before tick 3600. The fixture `card_armed_move_attack` covers it.
  - Screenshots are in `unity/Logs/ai087/`.
- Open:
  - right-click, Shift-queue, Q, and H (hold needs a Simulation card);
  - the AI-127 clash list above;
  - 320x568 with a 34 px inset is 35.1%.
- Exact next action: the game-playtester replays the script below on http://127.0.0.1:4192/ (phone or Pixel 7 emulation, touch), then the coordinator resumes the AI-092 rebase.

### Playtester script (4192)

1. Start the match. The bottom card shows only SELECT, SELECT ARMY (n) and WORKERS (n); there is no ATTACK.
2. Tap a Peasant. Then tap GOLD: the Peasant goes to gold. ATTACK is not shown.
3. Tap a Footman. GOLD, WOOD and STONE are gone. Tap ATTACK: the button turns brass and a banner appears. Tap the ground: the toast says it stays armed. Tap ATTACK again: it disarms.
4. With the Footman selected, tap ATTACK MOVE, then the ground: it advances. Tap MOVE, then the ground right beside another Footman: it moves there and does not select the other Footman.
5. Tap SELECT and drag a box over the base. The card shows the workers tab with ARMY > (2). Tap WOOD: only the workers go. Tap the tab: you see the combat card.
6. Tap BUILD, then FARM. Move the ghost and tap CONFIRM.
7. Select all workers with WORKERS, tap MOVE, and send them away. Tap the foundation: you see RESUME and CANCEL. Tap RESUME: it reads BUILDING.
8. Tap X: the card returns to empty. Tap the Town Hall. Tap TRAIN PEASANT and TRAIN SCOUT. Tap CANCEL (2): the Scout gold comes back.
9. Select the Scout and tap EXPLORE.
10. Tap MENU, then NEW once: it reads NEW? and the match goes on. Tap MENU twice, then PAUSE: the card shows only RESUME.
11. With a unit selected, tap MENU, then SAVE quickly: the unit must not move.
12. When raiders come in sight, select a Footman, tap ATTACK, then tap a raider: it attacks.
13. Check that no label is clipped, nothing hides the land, and the card's top edge never moves between states.

## Playtest (AI-087 replay)

Status: DONE with gaps. Step 12 (ATTACK on a live raider) was NOT achieved. Game Playtester, 2026-12-06.

### Build and environment

- Layer: Unity Web emulated mobile. Playwright Chromium, Pixel 7 descriptor (`hasTouch`, `isMobile`, DPR 2.625), `touchscreen.tap`; drags through CDP `Input.dispatchTouchEvent`. Windows 10.0.19045. Normal input only. Not a physical Pixel 3: no AI-011 gate is claimed.
- Source `cbe7fc9` (`unity/` identical to `3c8cd9d`), http://127.0.0.1:4192/ (restarted after it went down). `Build/Web.wasm.gz` SHA-256 `a51cfd4f533a09afd71f1112c2824325747ee0b13f5cbaf41e4c787a0fdf87b8`, checked from disk and over HTTP. No rebuild.
- Drivers (throwaway, in `.tmp/`): `ai087-touch.mjs` (13-step flow, the Coder's driver with touch), `ai087-recheck.mjs`, `ai087-raid.mjs`.
- Runs, each n=1, console errors 0 where the run finished: `run1` 412x915, `run2` 420x740, `run3` 320x568 (full flow), `run4` to `run7` 420x740 (box and WOOD recheck, raid attempts). All JPEG in `docs/team/ai-087-captures/`.
- Match speed: the passive baseline loses at about tick 3742. The 320x568 run reached Defeat before its menu steps (tick 3733), so steps 10 and 11 were not exercised at 320x568.

### Steps (pass or fail)

| Step | 412x915 | 420x740 | 320x568 | Evidence |
|---|---|---|---|---|
| 1 empty card | PASS | PASS | PASS | `slots=-,-,-,SELECT,SELECT_ARMY,WORKERS`, no ATTACK. `01-card-empty` |
| 2 worker then GOLD | PASS | PASS | PASS | `AI023_ORDER Gather`, no ATTACK on the worker card. `02-card-worker` |
| 3 Footman, ATTACK armed, miss, disarm | PASS | PASS | PASS | No GOLD/WOOD/STONE. Ground tap: `AI023_REJECT "Tap an enemy to attack. ATTACK stays armed."`; same button gives `AI087_ARM armed=none was=attack`. `03`, `04`, `05` |
| 4 ATTACK MOVE, MOVE beside a Footman | PASS | PASS | PASS | `order=Advance accepted=1`; armed MOVE beside the friend gave `order=Move` with no select. |
| 5 box, tab, WOOD, flip | PASS | PASS | PASS | Box gives `state=mixed tab=workers`, `ARMY>`; flip gives `tab=army`; Footmen stay Idle. WOOD: in the recheck (`run4`) `AI077_GROUP_GATHER reason=ok units=3 resource=1` on two presses. The driver's first-pass `wood: []` was a log-timing miss. |
| 6 BUILD, FARM, CONFIRM | PASS | PASS | FAIL to reach (driver) | `state=build slots=BACK,BARRACKS,FARM,RANGE`. Placement then `AI075_PLACE reason=ok`. At 320x568 the driver lost the card state after the box step (`PRESS_MISSING`), so that was not driven. |
| 7 foundation RESUME, CANCEL | RESUME PASS | RESUME PASS | Unverified | `AI077_RESUME reason=ok`, card then `BUILDING`. Foundation CANCEL with refund was not driven on touch (driver skipped it). |
| 8 X, Hall TRAIN, CANCEL (2) | PASS | PASS | PASS (hall card) | X gives `state=empty`. `AI087_TRAIN` Peasant and Scout ok; `AI087_CANCEL reason=ok refund=85`. Bank delta read 0 (snapshot lag), so only the log refund is confirmed. `16`, `17` |
| 9 Scout EXPLORE | PARTIAL | PARTIAL | Unverified | Scout card `EXPLORE,MOVE,STOP` shown. The EXPLORE order itself is not in the logs. At 320x568 the match was already lost. |
| 10 MENU, NEW once, PAUSE | PASS | PASS | Unverified | `AI087_MENU item=NEW`, tick keeps running (2660 to 2780); PAUSE froze the tick (2764 and 2764; 3068 and 3068); the card showed only RESUME; RESUME resumed. |
| 11 MENU then fast SAVE | NOT DONE | NOT DONE | NOT DONE | Not driven on touch. The Coder's mouse leak repro covers it; Unverified here. |
| 12 ATTACK on a live raider | NOT ACHIEVED | NOT ACHIEVED | n/a | See below. |
| 13 clipping, land, top edge | PASS (log) | PASS (log) | clipping found | `bottom_px` constant (479 at DPR 2.625 = 182.5 CSS px at 412x915; 488 at 420x740; 372 at 320x568, 29.1%) in every state. 320x568 JPEGs (`run3`): all slot labels fit, including `ATTACK MOVE`, `TRAIN PEASANT`, `ARMY > (2)`. One clip: the selection panel hint `Tap ground: group move` is cut off at the X button (worker-group card). |

Step 12 detail (420x740, runs 4 to 7, n=4). The raid arrives near the base at about tick 1760 to 1800 and the Footmen engage at once:
- Run 5: Footman 5 selected, ATTACK armed. It was at 36 HP when the first raider was in view and dead by the tap; `AI023_REJECT "Select a unit that can take that order."`.
- Run 6: SELECT ARMY, ATTACK armed. My tap at the driver's snapshot position of a moving Grunt landed on ground: `AI087_ARMED_TAP miss=1`, "ATTACK stays armed" (correct armed-miss behaviour). Then the whole army died (`mine []`) and later taps gave "Select a unit first."
- Run 7: the selection was gone while two Footmen were still alive at tick 1800 (hp 36 and 96, order `Defend`) and the tap gave "Select a unit first." Cause not found; this may be a driver timing issue or a real selection loss. Unverified.
- Conclusion: the Footman pair loses to the first raid in every run (consistent with the passive baseline), and my snapshot latency of about 1 s is too slow to land a tap on a moving raider. No `order=Attack` was ever issued, so the "ATTACK then tap a raider" path is Unverified on touch.

### Findings

1. Medium (Unverified): in run 7 the selected army was cleared while Footmen were still alive during the raid (`Select a unit first.`). Retest with a deterministic driver or by hand; look at whether a selected unit that enters `Defend` or takes damage loses the selection.
2. Low: at 320x568 the panel text `Tap ground: group move...` is clipped at the X button.
3. Low: ATTACK against a moving raider is a tight tap target with no tolerance feedback beyond the toast. This is a touch QOL concern, not a defect (see below).

Finding 1 from the earlier partial pass (box select caught 5 units) is not a defect: the box covers 2 Footmen and 3 Peasants and the card correctly shows `ARMY > (2)`. Finding 2 (MOVE went to unit 5 not 6) did not reproduce at 420x740 and 320x568 (`order=Move unit=6`). At 412x915 the aim was driver-approximate, so it is a driver tap-aim error, not a defect. A tap on a Footman while a mixed group was selected (run 4, step B) logged no select line; Unverified.

### Differences from the live reference (Phaser, https://ash-and-iron.onrender.com/)

Played as Practice (offline, solo vs Computer), Pixel 7 emulation, 412 wide, no login, about 10 minutes. DOM HUD, so it was read from the DOM and screenshots.

| Item | Phaser live | Unity card | Class |
|---|---|---|---|
| Worker commands | Gather, Build queue, Build, Stop, Deselect, Kill, Mine gold, Chop wood, Quarry stone | MOVE, STOP, REPAIR, GOLD, WOOD, STONE, BUILD | Unity subset; Build queue and Kill are Phaser extras: parity gap (Build queue), QOL (Kill) |
| Soldier commands | Build, Line, Groups, Attack move, Stop, Deselect | RETREAT, ATTACK, ATTACK MOVE, MOVE, STOP | Phaser has no MOVE or ATTACK button: parity gap in direction (Phaser orders with the default tap), Unity's extra buttons are QOL on touch |
| Formations and groups | Line/Compact/Spread, Groups, All troops/Hero/Footman/Pikeman/Archer filter bar | none | parity gap |
| Building selected | Train opens a recruit panel; Deselect; no inline queue | TRAIN buttons and CANCEL (n) inline on the card | QOL (Unity is faster); Upgrades and Queues panels missing: parity gap |
| Default tap on ground | Footman selected: "Tap ground to move or an enemy to attack." No arming needed | Needs MOVE or ATTACK armed first (tap on ground does nothing without it) | parity gap: Phaser's default tap is the order |
| Attack | Tap an enemy | Arm ATTACK, then tap an enemy | QOL or parity gap (extra tap) |
| Attack move | `Attack move` button; hint "Choose where to attack-move."; a Cancel button appears; tap the button again also toggles | `ATTACK MOVE` brass button and banner; same button disarms; Escape on desktop | Equivalent; Phaser's explicit Cancel is QOL for Unity |
| Build placement | Choose building (costs shown on the buttons), tap the map for a ghost, "Tap to build again. Drag to cancel." plus a Cancel button | BUILD then FARM, ghost, CONFIRM and CANCEL slots | Equivalent; Unity's unaffordable-item muting and CONFIRM are QOL; Phaser's menu has 9 buildings against 3: parity gap |
| Idle and base | Idle: n, Workers, Production n, Base | IDLE (n), WORKERS (n), SELECT ARMY (n) | Equivalent |
| Tutorial | Step prompts ("1/4 Tap Workers...") | none | parity gap |

Cosmetic check: none of these proposals gives a visual or competitive advantage.

### Pending and next action

- Unverified: step 12 on touch, step 11, step 9 EXPLORE order, foundation CANCEL on touch, 320x568 steps 6, 7, 9, 10 (match was lost before them).
- Proposed follow-ups (IDs for the coordinator): AI-087b retest step 12 and the selection loss by hand or with a faster driver (for example Footmen sent to the far corner so the raid reaches the base first); AI-087c clip of `Tap ground: group move` at 320x568; AI-087d decide whether a plain ground tap should order the selection (the Phaser default) in addition to the armed commands.
- Exact next action: play steps 11 and 12 by hand on 4192 at 420x740 touch emulation, with the Footmen already selected and ATTACK armed before tick 1700, and record whether the selection survives to the first Grunt in reach.

### AI-087b

Game Playtester, 2026-12-06. Same build as above: `cbe7fc9`, wasm SHA-256 `a51cfd4f...87b8`, http://127.0.0.1:4192/. Layer: Unity Web emulated mobile (Pixel 7 descriptor, DPR 2.625, `touchscreen.tap`), 420x740. Drivers (throwaway, `.tmp/`): `ai087b.mjs` (save), `ai087b-probe.mjs`, `ai087b2.mjs`, `ai087b3.mjs` to `ai087b5.mjs` (raid). Captures: `docs/team/ai-087-captures/b-save*`, `b-probe`, `b-raid*`. All n are small; runs are listed.

Method note: `readWebMatch` reads the IndexedDB snapshot, which lags the live game by several seconds and always reports `selected:false`. So the per-tick selection track the card asked for is not possible from it. The selection was tracked through the `AI087_CARD`, `AI087_ARM`, `AI023_SELECT` and `AI023_REJECT` console lines. Their ticks are only in the `AI087_TAP` and `AI087_ARMED_TAP` lines.

#### 1. Step 12, ATTACK on a live raider: PASS (n=1 success after 8 attempts)

- Run `b-raid5`: SELECT ARMY at tick 92, ATTACK armed at tick 108. The card stayed `state=combat armed=attack` until the raid.
- I detected the Grunts by red pixels in a screenshot and tapped the sprite:
  - `AI087_ARMED_TAP armed=attack x=9 y=12 order=Attack miss=0 tick=1804`
  - `AI087_ORDER order=Attack units=2 accepted=2 x=9 y=12 target=13 reason=ok tick=1804`
  - `AI087_ARM armed=none was=attack`.
- Both Footmen were then given Attack on Grunt 13; Grunts 13 and 14 were left at 22 and 34 HP and both Footmen were dead by about tick 1880. That is the raid outcome (the same as the passive baseline), not a card defect.
- The earlier failures were my driver aiming at stale snapshot cells (the snapshot lags), not the game: a tap at a cell with a moving Grunt gave `miss=1` and "ATTACK stays armed", which is correct. `b-raid4`: taps on a point where a Grunt had been gave `miss=1`, then `AI023_SELECT unit=6` and `armed=none` when the tap landed on the friendly Footman. So an armed ATTACK tap that lands on a friend selects it and disarms (known tap priority behaviour, worth a toast).
- Caveat: the pixel is found by a driver; a real thumb must hit a moving 20-px sprite. In the screenshots the Grunts are about 20 CSS px wide, below the 48 dp target. Touch-to-enemy hit tolerance is not measured here.

#### 2. Selection loss (run 7): NOT REPRODUCED as a defect; probable cause is unit death

- Selection tracking, 5 runs (`b-raid` to `b-raid5`, two with a card log timeline): the army selection survived from tick 92 to the first raid contact every time. Probe `b-probe` (no raid, group selected, ATTACK armed): two ground misses kept `state=combat armed=attack` with only "ATTACK stays armed" rejects.
- In every raid run the card went `state=empty armed=none` (`AI087_ARM armed=none was=attack`, then `AI023_REJECT "Select a unit first."`) only around tick 1800 to 1900, when the Footmen die. `b-raid2`: the sequence is `AI087_ARMED_TAP ... miss=1` (tick 1792), `ARM armed=none`, `CARD state=empty`; the next snapshot (tick 1900) shows Footman 5 dead and Footman 6 at 24 HP, and by 1940 both are dead. The earlier "two Footmen alive and selection empty" reading came from a snapshot that lags the live game, so it does not show a live selection loss.
- Exact tick and last input: not obtainable. The last input before the empty card was a miss tap at tick 1792 (`b-raid2`) that left the card armed. No unit was trained at that moment (no `AI087_TRAIN` line). A unit death was not logged, so the death hypothesis rests on the snapshots only. I propose a log line when the selection empties and why (died, deselected, replaced). That would settle it.
- Related low defect: the selection-panel hint `Tap ground: group mov...` is clipped at the X button at 420x740 too, not only at 320x568 (`b-raid3/D1-tap-0`).

#### 3. Step 11, MENU then fast SAVE, on touch: PASS with one racy case

- 420x740, a Footman or the army selected, MENU tap then SAVE tap:
  - Gap 300, 150, 80, 40 and 10 ms (5 of 5): `AI087_MENU open=1`, `AI087_MENU item=SAVE`, no `AI023_ORDER`; the unit did not move (`before [8,12,Idle]`, `after [8,12,Idle]`).
  - Gap 0 ms, two taps in the same frame (5 attempts): 1 of 5 leaked a Move to the selected Footman (`AI023_ORDER order=Move unit=5 x=1 y=20 tick=156`, no `AI087_MENU` line); 2 of 5 left the sheet open without saving; 2 of 5 saved normally. At 0 ms the second tap arrives before the sheet exists, so it lands on the land. This needs two touches in one frame, which a thumb cannot do, so I rate it Low. It is not the fast-tap bug the fix targeted (that one is covered by the 5 of 5 above).
- PAUSE then RESUME with 800 ms between taps: tick froze and resumed, no orders.

#### Findings

1. Low: clipped hint `Tap ground: group move...` at the X button at 420x740 and 320x568.
2. Low (needs a decision): an armed ATTACK tap that lands on a friendly unit selects it and disarms with no toast. Phaser has no armed state, so there is no direct reference.
3. Low, QOL: Grunts are about 20 CSS px wide; a moving enemy is a hard touch target. Consider a larger tap radius for enemies while ATTACK is armed (design call for the Mobile UI Expert).

#### Pending

- A by-hand step 12 on a physical Pixel 3 (layer not available).
- Log line for the selection emptying (proposed above).
- Steps 9 (EXPLORE order) and foundation CANCEL on touch remain unverified from the main report.

Exact next action: the Game Coder adds one log line when the selection empties (reason: died, deselected or replaced), and the Mobile UI Expert decides on items 1 to 3; then I replay step 12 once more to confirm the log.
