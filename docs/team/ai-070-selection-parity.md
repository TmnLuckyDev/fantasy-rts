# AI-070 Selection parity with Phaser, with AI-048 idle-worker shortcut

Owner: Game Coder (Opus). Branch `ai-004-first-unity-match`. Staging worktree `.tmp/ai070-unity-20261205` (created from `718b1cf`, `Library` copied from `.tmp/ai067-unity-20261204`). Unity 6000.6.5f1, Windows 10.0.19045, Editor batch mode. Scope: `Runtime/` only (`FirstMatchRuntime.cs`, `FirstMatchHud.cs`, `FirstMatchGesture.cs`, new `FirstMatchSelection.cs`) and the fixtures. No Simulation, save-format or presentation-asset change.

## Phaser reference

- `battle.ts` `deselect()` clears the selection. `selectAll()` and `selectGroup()` select by type. `selectIdleWorker()` takes the idle own workers sorted by id, picks the first id above `lastIdleWorker` (wraps to the lowest), selects it and focuses the camera. `selectBox()` selects inside a drag box and appends with Shift.
- `main.ts`: the `idle-worker` button with a count (disabled at 0), a `deselect` button, keys Escape and I.

## Unity behaviour (before)

Only SELECT ARMY and a single tap selected. No way to clear a selection, to select workers as a set, to box select, or to find an idle worker. A group Gather was impossible (Gather went to `selected` only).

## Design

- **Selection model.** Still `selected` (primary, lowest id) plus the presentation-only `selectedGroup` (two or more ids, never saved). `FirstMatchSelection.Commit` is the single writer: none, one, or a group. Pure helpers in `FirstMatchSelection` (idle workers, `NextIdle`, `InBox`, `Toggle`, `Union`, `OrderIds`, `Counts`) are driven by the fixtures.
- **DESELECT** (button, Escape). Shown only when something is selected. Clears unit and group.
- **IDLE (n)** (button, key I). Idle worker = own living Peasant with order `Idle` or `Stop`. The tap selects the next id above the last pick, wraps, selects it alone, centres the camera (`x`, `y - CameraGroundForward`, zoom unchanged) and pulses the select marker. A worker with a job leaves the list at once. With none: the button is muted, the tap shows the notice and a toast (`No idle workers. Every worker has a job.`) and keeps selection and camera. Like SELECT ARMY it is refused while paused or after the outcome.
- **SELECT toggle** (button). Label `SELECT` / `SELECT ON` with a brass fill (not colour alone). Latched into the gesture at touch-down (`FirstMatchGesture.Down(..., boxMode)`).
  - On: a one-finger drag draws a brass box (translucent fill) and selects own units inside it (combat and workers; the box is clipped to the strip between the HUD bars; units are tested by their rendered screen position). Empty box keeps the selection and says so. A tap on an own unit adds or removes it. A tap on ground or an enemy gives the reject notice and issues nothing (no Move, no Attack).
  - Off: unchanged AI-023 rules. A drag pans, pinch zooms, none of them issue orders; the tap-near-friendly-with-group rule from AI-067 still issues a group Move.
  - Mouse: Shift held at press acts as the toggle for that gesture (Shift-drag box appends to the selection; Shift-click adds or removes a unit). The toggle also works with the mouse.
  - A second finger, cancel or a HUD start cancels a box exactly as it cancels a tap or pan (`Invalidate`).
- **WORKERS (n)** selects every own worker; SELECT ARMY (n) is unchanged. Mixed selections come from the box or toggle taps.
- **Orders for a mixed group.** Move and Retreat: `IssueGroup` with the whole group (peasants included). Gather: only the workers of the group get it (a group with no worker says so). Attack and Stop: per unit as before; a Peasant rejects Attack but the Footmen still go. Order logging uses the first accepted unit (fixes a latent null when the primary unit of a group died).
- **Panel.** A group shows `3 Footmen · 2 Peasants` (combat first) and `Tap ground: group move`. With SELECT on and nothing selected it shows `SELECT ON / Drag a box or tap units`.
- **Logs for the Playtester.** `AI070_SELECT mode=idle|deselect|toggle|toggle-unit|workers|box ...` (Unity flushes console lines in batches, so lines can arrive a little late), plus the existing `AI029_GROUP_SELECT` and `AI023_REJECT`.

## HUD layout (portrait, layout units, scale = min(w/420, h/740))

Five 48 dp rows above the 62-unit selection and minimap strip. The bottom block grows from 296 to 348 layout units (52 for the new row), so at 420x740 the land strip between the bars is about 288 px instead of 340 px. The land stays pannable and the minimap still jumps the camera. This is the main cost of the change and the first thing to review on a device.

| Row | Controls (weights) |
| --- | --- |
| 0 orders | GOLD, WOOD, STONE, MOVE, ATTACK, STOP (unchanged) |
| 1 select (new) | IDLE (n), SELECT / SELECT ON, DESELECT (hidden when nothing is selected; the slot stays empty) |
| 2 group | SELECT ARMY (n) 1.7, WORKERS (n) 1.4, RETREAT 1.0 |
| 3 build | BARRACKS, FARM, TRAIN FOOTMAN, CANCEL (unchanged) |
| 4 system | PAUSE/RESUME, SAVE, NEW (muted, unchanged) |

Row indexes are in `FirstMatchHud` (`SelectRow`, `GroupRow`, `BuildRow`, `SystemRow`, `RowCount`). After the outcome only NEW remains, as before. Every control is at least 48 dp, inside the safe area, text 14 CSS px, the existing safe-area, 48 dp, 14 px and no-clip fixtures run over all rows at 420x740, 412x915 with insets, 360x800 and 320x568.

Known, not new: TRAIN FOOTMAN is tight at 412x915 (scale 0.98) in the build row (screenshot `build-row` in the logs). Not changed here.

## Fixture keys (appended to `AI004_OPENING_FIXTURES_SUCCEEDED`)

| Key | What it proves |
| --- | --- |
| `deselect` | Commit of nothing clears unit and group; the button shows only with a selection; Escape and the button are wired; select row is 48 dp, inside the safe area and unclipped at four viewports. |
| `idle_worker_cycle` | Idle list 2,3,4; picks cycle 2,3,4,2; a worker given Gather leaves the cycle; Stop keeps it; a dead one leaves; camera centring and the I key are wired. |
| `idle_worker_none` | No idle worker gives -1, and the notice and toast come before any selection or camera change. |
| `box_select` | A box selects own combat units and workers only (enemy and dead skipped); the gesture draws and ends in a normalised box, never pans, a short touch is a tap, a HUD start or second finger gives no box. |
| `box_select_toggle_off_pans` | With the toggle off a drag still pans with the AI-023 delta, no box, no tap, no order, match JSON unchanged. |
| `select_append_toggle` | Tap add, add, remove, remove to one (single, not group), remove to none; Shift-box union; the toggle runs before the group-move rule. |
| `mixed_group_orders` | Gather reaches only the workers, Stop and Attack all units, a Peasant rejects Attack, group Move and Retreat accept the mixed group with distinct slots. |
| `selection_panel_counts` | `4 Footmen · 2 Peasants`, singular forms, empty, and the line fits at three viewports. |

Updated (not new) fixtures: `retreat_layout` now expects three group controls and WORKERS (n) fitting; `hud_safe_area` and `terminal_no_resume` use the row constants.

## Checkpoint 1, 2026-12-04, implemented and green

- Source commit `5905d86` (staging). `RunOpeningEconomy` exit 0, 114 keys `=1` (106 earlier + 8 new), no `Fixture failed`, no `error CS`, `AI027_ORC_MILESTONES ... first_raid=1601 hq_attacked=1905 end_tick=2794` unchanged.
- Net-new at checkpoint 2 below: DESELECT drawn in the normal button tone, not the muted system tone, so it does not read as disabled.

## Checkpoint 2, 2026-12-04, frozen candidate on 4187

- Source commits `5905d86` (feature) and `7bdfe0d` (DESELECT tone); docs commit follows. Build from `7bdfe0d`.
- `RunOpeningEconomy` exit 0: 114 keys `=1` (106 + 8), no `Fixture failed`, no `error CS`, `AI027_ORC_MILESTONES first_gold=54 first_wood=54 first_stone=70 barracks_paid=81 war_barracks_ready=258 reinforcements_done=450 first_raid=1601 hq_attacked=1905 end_tick=2794` unchanged.
- `FirstMatchWebBuild.BuildWeb` exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6413064`. `Web.wasm.gz` SHA-256 `e64219ab285cb56a789d2a19aca636e617704f0bd052ac37e1d17f0aff3df0e5`, `Web.data.gz` `2b0e188535e57c308ef896a1b6541d115ca962faff6f9e8e882383c3f630f3db`.
- Served with `node scripts/serve-web.mjs 4187` from `.tmp/ai070-unity-20261205/unity`. `check-web --mobile`: Pixel 7 emulation PASS (16497 ms).
- Driver `.tmp/ai070-drive.mjs` (Playwright, mouse, DPR 1) at 420x740 and 412x915, 0 console errors. Both viewports: IDLE picks 2,3,4,2 (wraps), DESELECT, key I picks 3, Escape deselects, WORKERS selects 3, SELECT ARMY 2, SELECT ON then a drag box selects the units inside (2 at 420x740, 1 at 412x915), a tap on a unit removes it, SELECT off then a drag issues no order. Screenshots and `drive.json` in `unity/Logs/ai070/` (`hud-start`, `idle-1`, `deselect`, `workers`, `select-on`, `box-drag`, `box-result`, `tap-toggle`, `post-pan`, both viewports).
- Not covered: real touch on a device (the box uses the same pointer path as the AI-023 gestures; the touch branch of `Update` is covered by the fixture source checks and the gesture fixtures only), the one-finger touch box and Shift-box with a real keyboard, Pixel 3 safe-area insets.
- Next action: Playtester replay on 4187 with the script in the handoff.

## Checkpoint 3, 2026-12-04, cherry-picked onto the branch and re-verified

- Cherry-picked onto `065bebc` (AI-080) as `bba88c2`, `cdb4556`, `5ece5b6`. One conflict (fixture call list, marker line, appended methods) resolved by keeping both sides. `public MatchStats stats` in `MatchState` and every AI-072..AI-080 key and Simulation change are kept.
- Fixtures on the merged tree (`5ece5b6`, worktree `.tmp/ai070-merge-20261205`): exit 0, 163 keys `=1`, no `Fixture failed`, no `error CS`, `AI027_ORC_MILESTONES ... war_barracks_ready=258 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=` (the new baseline).
- The frozen 4187 build was made from `7bdfe0d` (before the AI-072..080 merge). Selection behaviour is identical on the merged tree, but a Web build of the merged HEAD has not been made or served.

## AI-084 replay of AI-070/048 on the frozen candidate 4188 (Playtester, 2026-12-05)

Layer: Unity Web desktop (mouse) and Unity Web emulated mobile (Pixel 7 UA, touch via CDP, DPR 2.625). Not a device. Source `28956a1`, `Web.wasm.gz` SHA-256 `EADB5E31778E37BBA22F55A87632565757CE78D6199F4664D649F97487490FAA` (re-hashed from the served port, matches the freeze), `http://127.0.0.1:4188/`, Playwright Chromium on Windows 10.0.19045, fresh context per run, normal input only, state read with `readWebMatch`. Driver `.tmp/ai084-sel.mjs`; evidence `unity/Logs/ai084/{mouse-420x740,mouse-412x915,touch-412x915}-sel.json` (every step with its log lines and the order of each own unit before/after) plus screenshots of the same prefix. Console errors: 0 in all three runs. n=1 per viewport.

### Results (expected / actual)

| Step | Mouse 420x740 | Mouse 412x915 | Touch 412x915 |
| --- | --- | --- | --- |
| 1 IDLE cycle: picks 2,3,4,2 (wrap); key I picks the next | PASS (2,3,4,2; I picks 3) | PASS (same) | PASS taps 2,3,4,2; key I not applicable |
| 2 DESELECT button and Escape clear the selection, no order | PASS (`mode=deselect`, both) | PASS | PASS button; Escape n/a |
| 3 WORKERS selects 3; SELECT ARMY selects 2 | PASS (`units=3`, `GROUP_SELECT units=2`) | PASS | PASS |
| 4a SELECT ON, box selects units inside | PASS `box units=5` (all 3 Peasants + 2 Footmen) | PASS `units=5` | Box works but selected 1 unit: the driver anchored the box on the wrong worker (Unity log flush delay), so the five-unit box on touch is **Unverified** |
| 4b tap on own unit removes it | PASS `toggle-unit unit=5 units=4` | PASS | Unverified (same driver miss; tap landed on HUD-covered land) |
| 4c SELECT ON, tap ground and tap Grunt: reject, no order | PASS: `AI023_REJECT "SELECT is on..."`, own orders unchanged; Grunt tap at tick 1720/1740 | PASS | PASS (two rejects, orders unchanged); whether the Grunt tap hit the sprite is not proven, reject text is the same for ground |
| 5 mixed group (3 Peasants + 2 Footmen) GOLD: Gather to workers only | PASS: orders after `2,3,4 Gather`, Footmen `Idle`, one `AI023_ORDER Gather` | PASS (same) | Partial: Gather reached the 1 selected worker only, mixed group not built |
| 6 SELECT off: drag pan issues 0 orders | PASS (no log line, orders unchanged) | PASS | PASS |
| 6 pinch issues 0 orders | not applicable with a mouse | n/a | PASS (two-finger CDP pinch: no log line, no order; the Footman went to `Defend` only after the first Orc raid, AI-076, not an order) |
| 7 Shift-box appends | PASS `box units=1 append=1` after selecting Footman 5 | PASS | n/a (no Shift) |
| 7 Shift-click removes | PASS `toggle-unit unit=5 units=1` | PASS | n/a |

Camera: IDLE centres on the picked worker; the minimap jump was used for steps 7 and the Grunt tap. At 412x915 the driver needed a +3.2 row offset to find the Footmen after a minimap jump (calibration only; the camera, not the game, is the variable).

### Layout, clipping and 48 dp (measured from screenshots at DPR 1, `hud-start`)

- Button heights: 48 px in all five rows at both viewports (rows at y 468-723 on 420x740 and 644-898 on 412x915). Narrowest button 61-62 px wide. No control under 48 dp. At touch DPR 2.625 CSS px equal dp, so the same.
- Row order and content match the design table: orders, select (IDLE n / SELECT / DESELECT only with a selection), group (SELECT ARMY, WORKERS, RETREAT), build, system.
- **Clipping: TRAIN FOOTMAN is clipped on both sides at 412x915** (crop `unity/Logs/ai084/build-row-crops.png`, upper strip; BARRACKS and CANCEL (0) touch their edges). At 420x740 it fits tightly. This is the known item from the design doc, now confirmed visibly clipped. No other clipped text seen in the rows or the panel.
- Land strip with five rows: about 288 px at 420x740. Everything selectable was reachable by IDLE or the minimap; Footmen sit under the HUD at 412x915 after IDLE centring on worker 3 (not a defect, a camera fact: a box is clipped to the strip, so a Footman below the strip cannot be boxed).

### Findings
1. Low (cosmetic, repeat): TRAIN FOOTMAN text clipped at 412x915 (also likely tighter at Pixel 3 393 dp width). Proposal: smaller label or "TRAIN" with the cost, Game Coder. Reproducible 3/3 at 412x915.
2. Info: after IDLE centres on a worker, the two opening Footmen may be below the land strip, so a one-gesture "all five" box needs a pan first. Not a bug; note for the touch feel review.
3. Driver: the touch five-unit box and the mixed-group step on touch need one more run with the anchor read from the camera, not from the log (logs flush late).

### Pending / unverified
Physical Pixel 3 touch (box, tap toggle, pinch), Shift on a real keyboard (mouse Shift verified), five-unit box on touch.

### Checkpoint (AI-084 Part 1)
- Status: replay done on 4188 for mouse (2 viewports, all 7 steps PASS) and emulated touch (steps 1, 2, 3, 6 PASS; step 4 and 5 partial). No gameplay file touched.
- Files: this section, `.tmp/ai084-sel.mjs`, `unity/Logs/ai084/*sel.json` and screenshots.
- Exact next action: Part 2 chain on 4188 (`.tmp/ai084-chain.sh`), results into `ai-069-victory-replay.md`.
