# AI-110 Mobile touch controls (and AI-087c)

- **Owner:** Game Coder (Opus). Held the Runtime writer lock from 2026-12-06 until hand-back.
- **Branch:** `ai-004-first-unity-match`. Staging worktree `.tmp/ai110-unity-20261206`, started on `87ba9d5` (267 keys).
- **Port:** 4197.
- **User decision (2026-12-06), mobile:** one finger taps and box-selects, a tap on ground or an enemy orders the selection as in Phaser, two fingers pan and pinch and never select or order.

## 1. Touch contract

The reference is Phaser `src/client/input.ts` (`BattlefieldInput`) and `battle.ts` (`click` with `touch`, `selectSameKind`, `selectBox`). The pure arbiter is `FirstMatchTouch` in `Runtime/FirstMatchGesture.cs`; the Runtime entry points are `TouchFrame`, `TouchBox`, `TryWorldTap` and `WorldTapAt` → `TouchWork` / `TouchTap`.

A **contact sequence** runs from the first finger down until every finger is up.

### One finger (the whole sequence had one finger)

| Gesture | Result |
|---|---|
| Tap (inside the 24 px slop, under 0.6 s, not started on the HUD) | A world tap, resolved in the order below |
| Drag past 24 px | A selection box, drawn while dragging. On release it replaces the selection (`AI070_SELECT mode=box`). With SELECT on it adds. An empty box keeps the selection. It never pans. |
| Drag while the placement ghost is up | Cancels the placement at no cost (`AI110_PLACE_DRAG_CANCEL`, `AI075_PLACE_CANCEL`), as Phaser's "Drag to cancel". No box is drawn and the selection is kept. |
| Hold over 0.6 s without moving | Nothing |
| Any touch that starts on the HUD | Only the HUD button (OnGUI); never a world tap or a box |

A world tap is resolved in this order (`WorldTapAt`):

1. An open MENU sheet: the tap closes it.
2. Match ended or paused: reject notice.
3. Placement ghost up: the tap moves the ghost; a tap on the ghost's cell builds (AI-075, unchanged). CONFIRM builds too.
4. An armed card command (MOVE, ATTACK, ATTACK MOVE, REPAIR) takes the tap (AI-087, unchanged, plus the two AI-087c changes in section 3).
5. **Workers selected** (`TouchWork`): the PC right-click resolver decides. An own deposit → Gather (workers only). An own foundation → resume. A damaged own building or Hall → Repair. An own unit nearer than the building wins and is selected instead (as `TrySelectSite`).
6. An own building under the tap → it is selected (AI-077).
7. SELECT on → the tap adds or removes an own unit (AI-070).
8. **An own unit → it is selected** (`PickOwn`), also with a group selected. A second tap on the same unit within 0.32 s and 24 px selects every own unit of that kind in view (`AI110_SELECT mode=same-kind`). The Town Hall never selects by kind.
9. Nothing selected: a visible enemy is shown for information; ground with a building or enemy shown clears it; bare ground shows "Select a unit first".
10. **Otherwise the selection is ordered through `FirstMatchPointer.Resolve`**, the same resolver as the PC right click: a visible enemy → Attack by the combat units (a Peasant is left alone); ground → Move (one unit `Issue`, a group `IssueGroup`, as before, `AI029_GROUP_ORDER`). Fogged enemies are invisible to it, so a tap on one is a Move.

Every resolver tap logs `AI110_TAP kind=… units=… target=…`.

### Two fingers (any second finger at any time)

- The midpoint pans the camera; the span zooms it. Zoom starts only once the span changed by 9 px or 7% (Phaser `updateGesture`), so a two-finger pan does not jitter the zoom. Zoom is clamped to orthographic size 6..19, the same as the wheel.
- Nothing in that sequence ever taps, boxes, selects or orders. **If one finger lifts first, the other does nothing** until it lifts too (Phaser: `down` is null after the second pointer). A quick two-finger tap is nothing.
- A finger that starts on the HUD stops the camera gesture (AI-087 Playwright step 15: a pinch with a finger on the card cancels).
- A fast second tap that begins in the frame the first one lifts is a second one-finger tap (so a double-tap works), not a two-finger gesture.

### Placement drag rule (decision)

A one-finger drag while the ghost is up **cancels the placement** and spends nothing (Phaser parity: the tip reads "Drag to cancel", and `selectBox` while placing calls `deselect`). The selection is kept, so BUILD is one tap away. The card hint says it: "Tap the land to move the ghost, then CONFIRM. Drag cancels." Nothing is placed by accident because:

- a drag is never a tap, so it can never reach `PlacementTap` (which moves or confirms);
- a two-finger pan or pinch over the ghost is never a tap either, and leaves the ghost where it was;
- the ghost follows the pointer only for a real mouse (`desktopInput`), so the browser's mouse copy of a lifted finger can no longer move the ghost under a later tap and make that tap confirm.

To look around while placing, use two fingers. On PC a left drag during placement still pans (AI-127, unchanged) and a right click drops the ghost.

### SELECT card slot (decision: kept)

SELECT stays as the touch **add/remove mode**: with it on, a tap adds or removes one unit and a box adds to the selection. It is the only touch path to build a selection from parts (touch has no Shift), and it guards against an accidental order while a player hand-picks units, because a tap with it on never orders. Its texts now say that ("SELECT is on: tap units to add or remove them, or drag a box to add."). On PC it remains the fallback for Shift (AI-127). Its slot cost is unchanged: slot 3 on unit cards.

### Device wording (AI-127 finding 2)

`FirstMatchHud.Say(text, desktop)` turns the touch text into the PC text at draw time for the notice, the card hint, the toast, the armed banner and the ghost label. An unarmed order reads "right-click" on PC ("Right-click the ground to move."); a selection, a card button, an armed command and the placement ghost read "click". The start notice reads "Tap a unit or drag a box to select. Two fingers pan and pinch." on touch and "Click a unit or drag a box to select. Arrows pan, the wheel zooms." on PC. Log lines keep the touch text, so existing drivers still match.

## 2. Files

- `unity/Assets/AshAndIron/Runtime/FirstMatchGesture.cs`: `TouchSample`, `FirstMatchTouch` (the pure arbiter), `FirstMatchDoubleTap`, `FirstMatchGroup.Panel2(desktop)`.
- `Runtime/FirstMatchRuntime.cs`: `TouchFrame`, `TouchBox`, `SelectionUpkeep`, `TouchTap`, `TouchWork`, `PickOwn`, `SelectSameKind`, `ExecutePointer` (shared by right click and touch), `NearestAt(…, attackReach)`, the MENU-press guard, the mouse-after-touch quiet time, `Say` at draw time.
- `Runtime/FirstMatchHud.cs`: `StartNotice`, `Say`, `SheetGuard`, touch texts for the empty panel.
- `Runtime/FirstMatchSelection.cs`: `SelectOnNotice`, `SelectOffNotice`, `AttackTapCells`, `SameKind`.
- `Runtime/FirstMatchCommandCard.cs`: `FriendlyAttackNotice`, `PlacingHint`.
- `Editor/FirstMatchFixtureVerifier.cs`: 14 new keys, `InputProbe.Touch`/`TouchAt`/`LeftAt` and a tap clock, 8 moved source pins.

No Simulation, save-format, `AshAndIronPresentation.cs`, `FirstMatchCombatFx.cs`, `FirstMatchKindArt.cs`, `src/`, root `package.json`, `render.yaml`, `android/`, `ios/` or `.github/` change. Nothing new is serialized.

## 3. Evidence

Source: staging branch rebased on main `f6756fc` (AI-117a, AI-093 step 3, AI-094, AI-129, AI-137 and AI-138 included). The two AI-110 commits are `417dbbc` (feature) and `7f90340` (same-frame double-tap fix). The candidate below was built from `7f90340`; the doc commit only adds this file.

### Fixtures

`FirstMatchFixtureVerifier.RunOpeningEconomy`, Unity 6000.6.5f1 batch mode, exit 0, **317 keys** (303 on main `f6756fc` plus 14 new), log `unity/Logs/ai110-fixtures-4.log`. These lines are byte-identical to the runs before the rebase and to the Normal baseline in the AI-094 report: `AI027_ORC_MILESTONES`, `AI036_ORC_MILESTONES` and `AI093_STATE_MOVE sha=7a5a44cb840e142b3017f05b9a53fbd73a385025e32f878d98b8936197ab05a3 bytes=5441`.

New keys: `touch_one_finger_box`, `touch_tap_selects`, `touch_tap_orders`, `touch_two_finger_pan_no_order`, `touch_two_finger_lift_no_order`, `touch_pinch_zoom_limits`, `touch_double_tap_same_kind`, `touch_placement_drag_cancels`, `ai087c_panel_hint_fits`, `device_wording_pc`, `armed_attack_friendly_toast`, `armed_attack_tap_reach`, `selection_emptied_reason`, `menu_same_frame_guard`.

What they prove:

- `touch_tap_orders`: a touch tap and a PC right click on the same ground, enemy and deposit give byte-identical `MatchState` JSON. One resolver serves both devices.
- `touch_tap_selects`: a fast second tap that begins in the frame the first one lifts counts as two taps.
- `touch_two_finger_lift_no_order`: when one finger lifts first, the remaining finger neither taps nor boxes.
- `touch_placement_drag_cancels`: a drag never builds, and the bank is unchanged.

### Candidate

| Item | Value |
|---|---|
| Build | `FirstMatchWebBuild.BuildWeb`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6584793`, exit 0 |
| `Build/Web.wasm.gz` SHA-256 | `e5931e4bc8115abd015bd3165d90ad4738c79bb0f7e6659ea26d11b4e4fe9082` (the served file matches) |
| `Build/Web.data.gz` SHA-256 | `94bd84b9db6f02770703348a7c96e5765da50ac5b53fe7997cfc05bfad92931e` |
| Served at | `http://127.0.0.1:4197/` from `.tmp/ai110-unity-20261206/unity` |
| `check-web` | Pixel 7 emulation PASS (15.4 s); desktop Chromium 1440x900 PASS (12.7 s) |

### Playwright touch pass

`.tmp/ai110-touch.mjs` (driver kept in `.tmp`) runs Chromium with the Pixel 7 descriptor, `hasTouch` and touch input only. Two-finger gestures are real CDP `Input.dispatchTouchEvent` events with two touch points. Results: **412x915 PASS 17/17** and **420x740 PASS 17/17**.

| Step | What happens and what the log shows |
|---|---|
| 01 | A tap selects a Footman. |
| 02 | A double-tap gives `AI110_SELECT mode=same-kind kind=Footman units=2`. |
| 03 | A ground tap gives `AI110_TAP kind=Move` and `AI029_GROUP_ORDER reason=ok units=2 at=10,12`. |
| 04 | A one-finger drag draws a box and gives `AI070_SELECT mode=box units=5`, with no pan. |
| 05 | A tap on the gold mine gives `AI110_TAP kind=Gather` with `accepted=3`. |
| 06 | X gives `AI110_SELECTION_EMPTIED reason=deselected`. |
| 07 | Armed ATTACK, then a tap on the own Hall: a toast reads "That is your unit. Tap an enemy. ATTACK stays armed." The command stays armed. |
| 08 | MENU then SAVE in the same frame, five times: never an order. |
| 09 | Placement, then a one-finger drag: `AI075_PLACE_CANCEL` and `AI110_PLACE_DRAG_CANCEL`. No box and no build. |
| 10 | A two-finger pan over the ghost: no placement line at all. CANCEL then cancels. |
| 11 | A two-finger pan with an army selected: no select and no order; the card stays `combat`. |
| 12 | The first finger lifts and the other keeps moving: nothing. |
| 13 | Pinch in, then out to the limit: no select and no order. |
| 14 | There are no `AI127_RIGHT` mouse paths in the touch session, and there are no page errors. |

Screenshots and JSON are in `.tmp/ai110-out/t412/` and `.tmp/ai110-out/t420/`:

- `t04-box-drawing.jpg` shows the box being drawn;
- `t02-panel-hint.jpg` shows "2 Footmen / Tap to move" fitting at 420x740, which is the AI-087c clipped hint;
- `t13-*` show the zoom range.

**Environment note:** run the touch drivers with `GFX=gpu`, which launches Chromium with `--use-angle=d3d11 --ignore-gpu-blocklist --enable-gpu` as AI-100 did.

- Plain headless SwiftShader renders this build at about **3 fps**, measured with rAF in `.tmp/ai110-dt-probe.mjs`.
- At 3 fps each Playwright tap takes more than 1 s. That breaks the 0.32 s double-tap and the 0.6 s tap limit, so the first SwiftShader run failed steps 02 and 03.
- With the GPU flags it runs at about 53 fps. At that rate a double-tap works with the same finger ID and with a new one, with gaps of 0 and 120 ms.
- This is a test-environment limit, not a game change.

Before step 09 the driver sends the workers to wood. It then retries WORKERS → BUILD → FARM, with BACK and a 2.5 s wait between tries, until `AI075_PLACE_BEGIN` (2 tries in both runs). Never run the touch driver alongside other browser runs: during two concurrent SwiftShader menu playtests the frame rate fell and step 02 failed for the timing reason above. Rerun alone, it passed.

### Desktop regression (1440x900, mouse, `GFX=gpu`)

- **`.tmp/ai127-desktop.mjs`, the AI-127 mouse contract:** PASS 12/12. It covers left select, left ground clears, left box, right-drag no-op, right with nothing selected, right move, right gather gold, right gather wood with a group, armed card with a left click, and right attack on a raider.
- **`.tmp/ai110-desktop.mjs`:** PASS 6/6.
  - A double click gives same-kind.
  - A right click moves the group.
  - A left click on the ground never orders.
  - There are no `AI110_TAP` or touch paths.
  - The start notice and panel use PC wording ("Click a unit…", "Right-click: move").
- **`unity/scripts/ai092-menu-playtest.mjs 4197 <w> <h> --result`, at 420x740 and 1440x900 (SwiftShader, mouse):** 7/7 PASS each, exit 0. The checks cover:
  - the locked Orc card;
  - PLAY;
  - RESUME after a reload;
  - a double-tap on RESUME resumes once;
  - Esc keeps the save;
  - the match reaches Defeat;
  - no page errors.

## 4. Open items and findings

- **Not covered by automation:**
  - a physical Android or iOS device (only Chromium CDP touch was used);
  - long-press, which does nothing today;
  - a three-finger gesture, which is treated as two-finger (multi) and is therefore inert.
- **Edge-scroll and keys are unchanged.** Shift, H and Q remain PC-only (AI-127). Touch has no equivalent of the AI-127 Shift append other than SELECT mode.
- **The double-tap needs a normal frame rate.** At the same-kind window (0.32 s) and tap limit (0.6 s), a phone rendering under about 5 fps would miss double-taps. That is the same as Phaser, which uses real time.
- **`AI110_SELECTION_EMPTIED reason=died`** is logged when the last selected unit dies. When a group loses one unit, the selection key is kept, so an armed command does not disarm.
- **The staging Unity editor rewrites two ProjectSettings files.** `ProjectSettings.asset` and `ProjectAuditorSettings.asset` are rewritten in staging; they were not committed.

## 5. Checkpoint (2026-12-06)

- **Assignment:** AI-110.
- **Status:** Done, pending the playtester replay.
- **Commits:** `417dbbc` and `7f90340` rebased on `f6756fc`, plus this doc, cherry-picked to `ai-004-first-unity-match` and not pushed.
- **Candidate:**
  - `Web.wasm.gz` `e5931e4b…e9082`
  - `Web.data.gz` `94bd84b9…2931e`
  - served on port 4197
- **Next action:** game-playtester replays the touch contract (section 1) on a real phone or in Chromium with `GFX=gpu`, at `http://127.0.0.1:4197/`, at 412x915 and 420x740.
