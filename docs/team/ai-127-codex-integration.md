# AI-127 Codex branch integration and PC mouse controls

- **Owner:** Game Coder (Opus). Held the Runtime writer lock from 2026-12-06 until hand-back.
- **Branch:** `ai-004-first-unity-match`.
- **Staging:** `.tmp/ai127-unity-20261206`. It was started on `7c6768e` (its `unity/` tree is identical to `39f76b0`) and rebased onto `f00d777`, which includes AI-093 step 2 (`d792ee0`).
- **Port:** 4196.
- **Codex record:** [ai-127-desktop-mouse-controls.md](ai-127-desktop-mouse-controls.md), renamed from Codex's `ai-100-desktop-mouse-controls.md`.

## 1. What was taken from each Codex commit

The branch is `playtest/desktop-controls-20261205`. It has seven commits on `66d67f1`; `git log HEAD..playtest/desktop-controls-20261205` lists them.

| Commit | Content | Decision |
|---|---|---|
| `d4a7b8f` feat(ai-089) | combat FX | **Kept ours.** Its `FirstMatchCombatFx.cs` is byte-identical to HEAD. Its `AshAndIronPresentation.cs` is older: it still has hardcoded sprite keys from before AI-093 and AI-095 and no HP-bar height by kind. Nothing in it is missing from HEAD. |
| `02ba875` feat(ai-090) | CallDefenders | **Kept ours.** Codex's version hardcodes `kind != "Grunt"` and team `0` or `1`. HEAD has the reviewed race-generic version (AI-090 delta review, AI-093 step 1). Nothing is missing. |
| `98f1a36` feat(ai-092) | menu, result screen | **Kept ours** (`0769473` → `15dbced` → `e0e53c7`). The [AI-092 report](ai-092-match-setup-screen.md#compared-with-codex-commit-98f1a36-branch-playtestdesktop-controls-20261205-not-merged) lists what 98f1a36 lacks, such as the replace confirm, the double-tap lock and Esc. `MatchSetup.cs` is identical. Nothing is missing from ours. |
| `ad07327` fix(ai-018) | adds one missing `}` to the placement fixture | **Not needed.** It repaired a brace lost in Codex's own merge. The HEAD verifier compiles and passes. |
| `16d8f61` docs(ai-018) | Claude preview record (4193) in the backlog and checkpoint | **Not applied** (coordinator files). See section 6 for its facts. |
| `964ab23` feat | desktop RTS controls, melee swings, template | **Ported, not taken.** Details are below the table. |
| `1165029` docs | checkpoint | Doc facts were folded in as described in section 6. |

What was ported from `964ab23`:

- **Melee swings (`FirstMatchCombatFx.cs`): taken as is.** The diff applied cleanly to the landed AI-089 file. The strike-tick timing is unchanged (see section 4). It is recorded in [the AI-089 report](ai-089-combat-animations.md#footman-and-grunt-weapon-swings-codex-964ab23-integrated-by-ai-127-2026-12-06).
- **WebGL template: taken.** The canvas suppresses the context menu and middle-click autoscroll.
- **HUD: `ClipWorldBox` taken.** The Runtime and fixture edits were rewritten for the AI-087 card. Each item of the AI-087 clash list was resolved as follows.
  1. **`Update` mouse block.** This became `UpdateMouse`. It keeps one gesture per button: left is `mouseGesture`, right is `mouseOrderGesture` and middle is `mousePanGesture`. The AI-087 keys (Esc, I, A, S) and the `SelectionKey` disarm are untouched.
  2. **`FirstMatchHud.Compute(..., desktop)`: dropped.** It only narrowed the old SELECT row. The card keeps SELECT as a fallback (user decision), so the card layout is the same on PC and touch. Only `ClipWorldBox`, `DesktopMissNotice` and `EmptySelection(desktop, selectMode)` were added.
  3. **`TryWorldTap(point, append, mouse)`.** This was taken as a signature and rebuilt around the AI-087 order of checks:
     1. menu close;
     2. world-cell ray miss;
     3. ended and paused gates;
     4. placement;
     5. armed command;
     6. own-site selection;
     7. then, for a mouse click, `LeftClick`, or for touch, the unchanged touch rules.

     The enemy branch uses AI-087 `SelectEnemy`. `SelectUnit` is the Codex refactor, and the touch rule now calls it.
  4. **OnGUI row edits: dropped.** The rows are now the card.
  5. **`touchControls` hiding SELECT: dropped.** SELECT stays on the card as the PC fallback. A `desktopInput` flag changes only the empty-panel text and the miss toast.
  6. **`flow` hooks.** AI-092's `RequestNewMatch()` → `NewMatch()` → flow path is untouched. AI-127 only cancels mouse gestures while `flow.Blocking`.
  7. **Shared paths.** Right click and the armed command both go through `FirstMatchCommandCard.Execute`, by way of `Order()`.
- **Codex fixture `desktop_mouse_controls`: not taken.** Its reflection approach was reused as `InputProbe`, which drives `WorldTapAt` and `MouseOrderAt`. It is replaced by the nine AI-127 keys in section 4.

## 2. PC control contract

Phaser `src/client/input.ts` and `battle.ts` (`click`, `orderAt`, `workOnBuilding`) are the reference. The pure resolver is `Runtime/FirstMatchPointer.cs` and the Runtime entry points are `UpdateMouse`, `TryWorldTap(…, mouse: true)` → `LeftClick` and `TryMouseOrder` → `MouseOrderAt`.

### Left button

A clean click is a press and release within the 14 px slop and 0.6 s.

1. If the MENU sheet is open, the click closes it.
2. While placing, the click moves or confirms the ghost (AI-075).
3. If a command is armed, the click is its target (AI-087, unchanged).
4. If the click is on one of your buildings, it selects the building.
5. If it is on one of your units, it selects the unit. Shift or SELECT toggles the unit instead, but never the Hall.
6. If it is on a visible enemy, the enemy is shown for information only.
7. If it is on empty ground, the selection is cleared, as in Phaser `click`.

A left click never orders.

A **left drag** draws and commits a box (`AI070_SELECT mode=box`) without SELECT, and Shift adds to the selection. The box is clipped to the land. During placement a left drag pans instead.

### Right button

The order is sent only on a clean release. A **right drag** past the slop does nothing: it draws no box, selects nothing and orders nothing. It logs `AI127_RIGHT kind=Drag`.

Before the selection is considered:

- an open MENU sheet is closed;
- an active placement is cancelled (Phaser `orderAt`);
- a click on the HUD is ignored;
- a match that is paused or ended rejects the click.

With nothing selected the right click is a **no-op** (`kind=None reason=no_selection`). An enemy shown for information does not count as a selection. Otherwise these rules are checked in order:

| Under the cursor | Sent to | Order |
|---|---|---|
| your gold mine, forest or quarry (deposit cell ±1 in x, −1..+2 in y, to cover the painted prop) | the selected workers only | Gather |
| your foundation | the selected workers only | resume building (`IssueGroup Build`, no second charge) |
| your damaged, completed building or Hall | the selected workers only | Repair |
| a visible enemy unit or building | the combat units only. With no combat unit, the whole selection, which the Simulation rejects | Attack |
| ground while ATTACK MOVE is armed | the combat units | Advance (Phaser `advanceMode`) |
| ground or anything else | the whole selection | Move (`IssueGroup` for two or more units) |

- Each unit does what fits it, as in Phaser: in a mixed selection, Gather, resume and Repair leave the soldiers alone, and Attack leaves the workers alone.
- Fogged enemies are invisible to the resolver, so a click on one is a Move and leaks no fog.
- A right click on an enemy building other than the Hall resolves to Attack, as in Phaser. The Unity Simulation then rejects it with "That target cannot be attacked." because only units and the Hall are attack targets today. That is a parity gap (see section 5).
- An armed command is cleared by a right click.

### Other input

- **Middle drag** pans the camera.
- **Arrow keys** pan the camera.
- **The wheel** zooms in the same 6 to 19 range as the pinch, while the pointer is over the land.
- **Keys:** A is ATTACK MOVE, S is STOP, Esc disarms, closes or deselects, and I selects an idle worker. All are unchanged from AI-087.
- **Card buttons** respond to the left button only. OnGUI swallows other mouse buttons, and the minimap needs button 0.

### Touch

Touch is unchanged:

- a tap selects;
- a tap on the ground or an enemy orders;
- a one-finger drag pans;
- SELECT plus a drag draws a box;
- a pinch zooms.

A touch clears `desktopInput` and cancels the mouse gestures.

### Hook for AI-110

AI-110 should feed a one-finger drag into `CommitBox` through the same box intent that left drag uses. A two-finger drag should go to `Pan`. `FirstMatchPointer` does not depend on the input device.

## 3. Files

- `unity/Assets/AshAndIron/Runtime/FirstMatchPointer.cs` (new, with `.meta`): the contract and `Resolve`.
- `Runtime/FirstMatchRuntime.cs`:
  - `UpdateMouse`, `DesktopCamera`, `CancelMouseGestures`, `OnApplicationFocus`;
  - `WorldCell`, `NearestAt`, `WorldTapAt`, `LeftClick`, `SelectUnit`, `TryMouseOrder`, `MouseOrderAt`;
  - OnGUI button filter, box clip, panel text.
- `Runtime/FirstMatchHud.cs`: `ClipWorldBox`, `DesktopMissNotice`, `EmptySelection`.
- `Runtime/FirstMatchCommandCard.cs`: the `OrderNotice` text for Gather.
- `Runtime/FirstMatchGesture.cs`: comment only.
- `Runtime/FirstMatchCombatFx.cs`: the Codex swings.
- `Assets/WebGLTemplates/AshIron/index.html`: the canvas context menu and middle-click guard.
- `Editor/FirstMatchFixtureVerifier.cs`, with these changes:
  - nine new keys;
  - `InputProbe`;
  - two pins updated for the moved source lines (`group_tap_near_friendly`: `SelectUnit(nearest)`; `box_select`: the new `mouseGesture.Down`);
  - `attack_anim_timed_to_strike` now asserts the planted Footman;
  - `web_template` pins the context-menu guard.
- Docs:
  - this file;
  - `ai-127-desktop-mouse-controls.md` (the renamed Codex doc);
  - the AI-089 report section on swings.

No Simulation, save-format, `src/`, root `package.json`, `render.yaml`, `android/`, `ios/` or `.github/` change.

## 4. Evidence

### Fixtures

`FirstMatchFixtureVerifier.RunOpeningEconomy`, Unity 6000.6.5f1 batch:

- **Before the rebase, at `ae3e5f2`:** exit 0, 257 keys (the 248 existing keys plus 9).
- **After the rebase onto AI-093 step 2, at `78293c2`, and again at `6482ba6` on `be1d190`:** exit 0, **267 keys**. These are the 258 keys at `f00d777` (248 plus 10 from AI-093 step 2) plus the 9 AI-127 keys. None were dropped or duplicated.
- The only rebase conflict was the call list and marker line in the verifier. Both sides were kept.

The baselines are unchanged in both runs:

```
AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954
AI083_PASSIVE end_tick=3742 outcome=Defeat
AI093_STATE_MOVE sha=7a5a44cb840e142b3017f05b9a53fbd73a385025e32f878d98b8936197ab05a3 bytes=5441
```

The new keys:

- `mouse_left_select`:
  - a left click selects; on the ground it clears and orders nothing;
  - Shift adds and removes;
  - a click on an enemy shows information only;
  - a click on a building selects it;
  - an armed MOVE takes the left click and disarms;
  - source order: placement, then armed, then `LeftClick`.
- `mouse_left_box`:
  - a left drag never pans and commits a box without SELECT, selecting four units;
  - the match is unchanged;
  - a drag during placement pans;
  - `ClipWorldBox` keeps the box off both bars.
- `mouse_right_move`:
  - a single Move, and a mixed group Move whose JSON equals the direct `Issue` and `IssueGroup` calls;
  - ATTACK MOVE armed plus a right click gives Advance and disarms.
- `mouse_right_attack`:
  - a visible Grunt is attacked by both Footmen, and the selected Peasant is left alone;
  - a Grunt in fog gives a Move;
  - an enemy building and the enemy Hall resolve to Attack.
- `mouse_right_gather`:
  - a Peasant on the gold;
  - a three-worker group on the wood;
  - a mixed selection on the stone: the workers go and the Footman stays;
  - the three own deposits are Simulation deposits; the Orc mine is not;
  - without workers, a right click by the mine is a Move.
- `mouse_right_drag_noop`:
  - a right drag is no box and no order;
  - a right click starting on the HUD is no order;
  - source pins: release only, no Pan, no box or selection path, OnGUI left-only, placement drop.
- `mouse_right_no_selection`:
  - nothing selected: ground, enemy and mine leave the JSON unchanged;
  - an enemy shown for information is a no-op;
  - paused and Defeat reject the click;
  - `Resolve` returns None with `no_selection`.
- `mouse_right_resume_repair`:
  - a mixed selection resumes a foundation with its workers only;
  - a damaged Barracks is repaired.
- `melee_swing_timing`: see the [AI-089 report](ai-089-combat-animations.md#footman-and-grunt-weapon-swings-codex-964ab23-integrated-by-ai-127-2026-12-06).

### Candidate

- **Frozen candidate:** `FirstMatchWebBuild.BuildWeb` from the rebased source `78293c2`. After the final rebase onto `be1d190` that commit is `3e19013` on the branch, and `git diff 78293c2 3e19013 -- unity` is empty. Exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6540526`.
- `Build/Web.wasm.gz` SHA-256 `D8FDA9F3A3FC5062CF7D035C4BAC8D228F4EC411C5C625457AA4D20DF3366331`. The same hash was read back over HTTP.
- `Build/Web.data.gz` SHA-256 `03386277A86282318F1F67E3BCCDCF5591ACE1D72561483ADB324103FB828686`.
- Served on **http://127.0.0.1:4196/** from `.tmp/ai127-unity-20261206/unity`. The docs and comment commit after it changes nothing compiled.
- `check-web.mjs` on this build: Pixel 7 emulation PASS, desktop Chromium 1440x900 PASS.
- **First candidate, superseded:** the pre-rebase build from `ae3e5f2` (wasm `C7C287F2…6623`, 6538995 bytes) passed every check below first. After the rebase the desktop pass (`Logs/ai127/desktop3/`), the touch smoke (`Logs/ai127/touch2/`) and the menu replay (`menu2-*.txt`) were repeated on the frozen build.

### Desktop Playwright, real mouse

- Setup: 1440x900, DPR 1, `hasTouch: false`, headless Chromium on Windows 10.
- Driver: `.tmp/ai127-desktop.mjs`, which is not committed.
- Logs and frames: `.tmp/ai127-unity-20261206/unity/Logs/ai127/desktop2/` (pre-rebase build) and `desktop3/` (frozen build). All 12 checks pass on both builds, with 0 page errors. A first run failed only at step 7b and exposed driver setup slips in steps 7b and 10, which were fixed.

| Step | Result | Log |
|---|---|---|
| PLAY from the AI-092 menu | PASS | `AI087_CARD state=empty … screen=1440x900` |
| left click Footman 5 | PASS | `AI023_SELECT unit=5`, no order |
| left click ground | PASS | `AI070_SELECT mode=deselect`, no order |
| left drag box over the base | PASS | `AI070_SELECT mode=box units=5`; the box is drawn mid-drag (`03-left-box-drawing.jpg`) |
| right drag | PASS | `AI127_RIGHT kind=Drag`, no box (`04-right-drag-midway.jpg`), no order or selection |
| right click with nothing selected | PASS | `AI127_RIGHT kind=None … reason=no_selection`, no order |
| right click ground with Footman 5 | PASS | `AI023_ORDER order=Move unit=5 x=12 y=12` |
| right click gold mine with Peasant 2 | PASS | `AI087_ORDER order=Gather units=1 accepted=1 x=0` |
| WORKERS (left click on the card), right click forest | PASS | `AI087_ORDER order=Gather units=3 accepted=3 x=1` |
| Footman 6, ATTACK MOVE card button (left), ground (left) | PASS | `AI087_ARM armed=advance`, `AI087_ORDER order=Advance accepted=1` |
| wheel zoom out to the clamp | PASS (visual) | `09-zoomed-out.jpg` |
| SELECT ARMY, then right click a live raider at tick 1792 | PASS | `AI127_RIGHT kind=Attack … target=13`, `AI023_ORDER order=Attack unit=6 target=13` (`10-right-attack-raider.jpg`) |

### Touch smoke

- Setup: Pixel 7 emulation at 412x915, `touchscreen.tap` plus CDP touch drags.
- Driver: `.tmp/ai127-touch.mjs`.
- Logs and frames: `Logs/ai127/touch/` (pre-rebase build) and `touch2/` (frozen build). Both pass.

| Step | Result | Log |
|---|---|---|
| PLAY by touch | PASS | |
| tap Footman | PASS | selects it |
| tap ground | PASS | `AI023_ORDER order=Move unit=5 x=8 y=10`. The touch default order is unchanged. |
| one-finger drag | PASS | pans, with no box and no order |
| SELECT, then drag | PASS | `AI070_SELECT mode=box units=5` |
| SELECT off | PASS | |
| no `AI127_RIGHT` in the session | PASS | |
| panel text | PASS | still "Tap a friendly actor" |

Page errors: 0. The first run failed two steps, both from driver mistakes: a tap at an off-screen cell, and a too-fast toggle tap.

### AI-092 menu replay

`node scripts/ai092-menu-playtest.mjs 4196 <w> <h> --result` was run at two sizes; the outputs are in `Logs/ai127/menu-*.txt`.

- **420x740 and 1440x900: all seven checks PASS at both sizes, exit 0.** This holds on the pre-rebase build (`menu-*.txt`) and on the frozen build (`menu2-*.txt`). The checks are:
  - the locked Orc card starts nothing;
  - PLAY starts a match;
  - RESUME continues the saved match (tick 120 to 140);
  - a double tap on RESUME resumes once;
  - Esc on the replace dialog keeps the save;
  - the passive match reaches Defeat;
  - no page errors.
- The script then presses BACK TO MENU without asserting it. The 420x740 frame `Logs/ai092/menu-after-result-420x740.png` shows the menu with PLAY.

### Environment

Windows 10.0.19045, Unity 6000.6.5f1, headless Chromium (Playwright). Not tested on a physical device.

## 5. Findings and open items

1. **Parity gap.** Right click (and armed ATTACK) on an enemy building other than the Hall is rejected by the Simulation ("That target cannot be attacked."). Phaser attacks any enemy structure. This needs a Simulation card; the resolver already sends Attack.
2. **Low, PC wording.** Some notices still say "Tap": the box notice "Tap the ground to move.", the SELECT ARMY notice and the card hints. Only the empty panel and the miss toast have PC text.
3. **Deviation from Phaser.** Phaser orders on right *press*. Unity orders on a clean right *release*, so a right drag can do nothing (the user's decision).
4. **Not done:**
   - Shift-queued orders, which need a Simulation queue;
   - a rally point on a right click with a production building selected (Phaser `placeRally`; Unity has no rally);
   - double-click to select the same kind (Phaser `selectSameKind`);
   - edge scrolling.
5. **Observation, not caused by AI-127.** With three Peasants on the wood from tick 406, WOOD read 2435 at tick about 1790. The wood stand is about two cells from the Hall, so each worker delivers 35 wood about every 40 ticks. The card WOOD button gives the same result (same `IssueGroup Gather`). Worth checking against the Phaser income in AI-128 or AI-097.
6. **Not tested:**
   - a physical mouse on a real browser window (only Playwright);
   - a touchpad;
   - a physical phone;
   - the opposite-side swing capture.

## 6. Codex doc facts folded in

The coordinator owns the backlog and checkpoint, so these are listed here rather than applied there.

- **Still true:**
  - The Codex branch had a frozen 4194 preview (source `964ab23`, WASM gzip `644604BC…6DB9`, 213 keys). It is superseded by this candidate on 4196.
  - The earlier 4193 preview (source `ad07327`, `playtest/claude-20261205`) is superseded by the landed AI-089, AI-090 and AI-092.
- **No longer true, not carried:**
  - "AI-100 Done (Web preview 4194)" and the backlog row `AI-100 | P0 | Drag-select with left mouse…`. The card is AI-127, and AI-100 is the stutter card.
  - The `desktop_mouse_controls` key.
  - Codex's desktop HUD row layout.
- **Unverified:** the README line about a local Codex `$ash-iron-lean-handoffs` skill. No such skill is in the repository. It is left to the coordinator.

## Checkpoint 2026-12-06 (Game Coder)

- **Status:** Done. These commits are cherry-picked into `ai-004-first-unity-match` on top of `be1d190` and not pushed. `be1d190` adds only docs after `f00d777`, so the `unity/` tree is the frozen build's source, and `RunOpeningEconomy` was re-run on it:
  - `78293c2` feat(ai-127);
  - the docs(ai-127) commit after it (comment and docs only).
- **Results:** see section 4. Before the pick, `.git/CHERRY_PICK_HEAD` was confirmed absent.
- **Open:** section 5.
- **Exact next action:** the game-playtester replays the PC contract by hand on http://127.0.0.1:4196/ in a desktop browser with a real mouse, including a right click on a raider and a right drag. The coordinator then releases the Runtime writer lock to AI-110 (mobile one-finger box and two-finger pan).
