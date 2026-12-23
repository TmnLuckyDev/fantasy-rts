# AI-379 Live-build playtest (Unity Web, phone portrait)

Role: Game Playtester. Date: 2026-12-22. Evidence: `.tmp/ai-379/*.png` (uncommitted, 133 screenshots; driver `.tmp/ai-379/lib.mjs`, `srv.mjs`, `st.mjs`, `poll.mjs`).

## Build and environment

| Item | Value |
| --- | --- |
| Layer | Unity Web emulated mobile (live Render deploy). Not a physical Pixel 3, so no AI-011 gate is passed or failed here. |
| URL | `https://ash-and-iron-unity.onrender.com/?art=atlas` |
| Source SHA | Assignment says main `400d2f56`. The deploy exposes no SHA marker, so this is **Unverified**. `origin/main` was `ca513a80` (docs/tests only on top of 400d2f56). |
| Artifact hash | `Build/Web.wasm.unityweb` SHA-256 `09ab527154b5ba3a383705795a4db05c76a663af77b0ac8d998e6277d533d066` (fetched 2026-12-22 17:4x UTC) |
| OS / browser | Windows 10.0.19045, Playwright Chromium headless, SwiftShader (software GL) |
| Viewport | 412x839 CSS px, DPR 2, `isMobile`, `hasTouch` (Pixel 7 style, same setup as `check-web.mjs`) |
| Input | Emulated touch only: `touchscreen.tap`, CDP `Input.dispatchTouchEvent` for drag, two-finger pan and pinch. No fixtures, no save edits. |
| Server | None local (live URL). Driver listened on 127.0.0.1:4261 (inside 4260-4269) and was stopped afterwards. |
| State reads | `readWebMatch` through the same-origin IndexedDB snapshot (positions, bank, stats, `computerMemory`). |
| Matches | Match 1: Human vs Orc, Normal, lost at ~tick 7000 (my own build order, no defence). Match 2: ran to tick 27300 (22.7 game minutes at 20 ticks/s), lost to a raid on a 19%-HP Town Hall I never repaired. Match 3: short, for worker and menu checks. |

Caveats: SwiftShader gives a low and uneven frame rate, so screenshots lag the game by up to a second or two and some fights finished between shots. Frame-time p50/p95/p99 was **not measured** (needs the Pixel 3). Tap precision on overlapping units was affected by that lag; items where it matters are marked.

## PASS / FAIL table

| # | Item | Result | Evidence |
| --- | --- | --- | --- |
| 1a | Soldiers appear at the Barracks door and stand on separate cells | PASS (end state) | `48-spawn-4.png`, `85-spawn-3.png`, `86-after.png`. Batch of 4: cells (7,11) (7,10) (6,11) (8,11). Batch of 7: all 7 on distinct cells (7,11) (7,10) (6,11) (8,11) (7,12) (6,10) (8,10), 2-4 cells east of the Barracks at (4,11). |
| 1b | They walk ~3 cells out | UNVERIFIED | Spawn burst finished between screenshots; only the end cells were recorded (2-4 cells from the building). |
| 1c | One move order to the group ends spread out, not as a ball | **FAIL** | `53-after-move.png`: 6 footmen ended inside a 3x3 cell block (state: (8,9) (7,8) (7,9) (6,9) (7,10) (6,8)); sprites overlap into one blob. Same blob in `47`/`86` at spawn. Cells are distinct but sprites are wider than a cell. n=1 order (the 7-unit order was lost to the double-tap issue, item 3c). |
| 1d | A fight is readable | PARTIAL | `61-fight-2.png`, `30-fight-train.png`, `85-spawn-3.png`: HP bars and damage numbers show, but melee piles overlap into one cluster, so you cannot tell which unit is hurt. Sprite side (blue vs red) is clear. |
| 2a | Damage numbers legible at default zoom, clear of HP bars | PASS with caveat | "10", "12", "18", "26" readable at NORMAL zoom (`30`, `60`, `85`, `83`). They sit on top of the unit sprite and sometimes touch the bar (`30`, `83`). No contrast outline on a light sprite. |
| 2b | Order ripple on move | PARTIAL | A small orange chevron marks the target (`52-move-ripple-0.png`, `56-army.png`). It is a marker, not an expanding ripple, and is easy to miss. |
| 2c | Order ripple on attack | UNVERIFIED | No attack order issued while a screenshot was timed. |
| 2d | Edge arrow when an owned building is attacked off-screen | PARTIAL / FAIL on shape | `121-edge-live-2.png`, `-5.png`: with the camera east of the base and the Town Hall attacked on the west, a solid **orange square** (no arrow shape) appears at the left edge, direction is correct. A red banner "BASE UNDER ATTACK TAP TO VIEW" and red outlines on both minimaps also appear. n=1 clean capture (3 earlier waves were over before the shot). |
| 2e | Tapping it jumps the camera | PARTIAL | The `LAST ATTACK` button jumps to the last fight (`103-last-attack-jump.png`, PASS). Tapping the banner/arrow itself is UNVERIFIED (the match ended during the tap, `122`). |
| 3a | Pick a building, then tap the map: each tap places one building until STOP BUILDING | PASS with defects | `73`, `74`: two taps placed two Farms, HUD "Placing Farm · 1 placed", "Stop Building" stays. Defects: see issue 1 (menu covers the map, first tap is eaten) and the hint text below. Mode ended on its own when wood ran out. |
| 3b | No double-tap confirm to start placing | **FAIL** | Menu text still says "Tap a building to see what it does. Tap it again to place it." First tap only describes; the second tap enters placing mode (`14`, `67`, `23`). |
| 3c | Double-tap a unit selects same-kind units on screen | **FAIL (inconsistent)** | 1 success in 5 tries. Success: `51-dbltap.png` (6 footmen selected). Failures: `90`, `91`, `92` (250 ms gap, isolated unit, still 1 selected) and one more at ~tick 16000. Not a timing artifact of my 90 ms gap alone: 250 ms also failed. |
| 3d | Tapping a unit while a building menu is open closes the menu | PARTIAL / FAIL | Menu closes (`135`), but the unit is **not** selected, and the selected worker gets a **move order** to the tapped spot. Taps inside the menu area (y > 268 px) hit menu cards instead. |
| 4a | Workers hammer while building | UNVERIFIED | Stills show the worker beside the site (`43`, `74`) but a hammer swing was not captured. |
| 4b | Progress bar shows while building | PASS | `43-placed.png`, `73`, `74` (orange fill on dark bar over the site). Buildings finish in a few seconds. |
| 4c | New workers auto-gather | PASS (2/2) | Match 3: both new Peasants went to `Gather` (stone, gold) within 8 s (state `#15`, `#16`, `132`). |
| 4d | SPLIT is on the MORE page | **FAIL** | Worker MORE page = Repair / Dismiss / Back (`94`, `97`). The footman and army panels show no MORE button at all (`95`). No SPLIT found anywhere. |
| 5a | Computer Normal: waves arrive | PASS | Raid waves left at ticks ~5800, 7800, 9800, 12000, 14000, 16000-27000 (about every 1500-2000 ticks). First "Enemy force approaching from the east" at ~tick 3000. |
| 5b | Waves grow | **FAIL** | Every wave in 27,000 ticks was exactly 2 Grunts (plus 1 Guard). Orc eco stayed at 3 Peons and 1 Barracks (stats: Orc trained 24, built 1). AI-373 doc says Normal waves of 7, 9, 11, 13. |
| 5c | A scout comes near my base from the second wave on | **FAIL** | None seen in 27,000 ticks. `computerMemory` stayed `{"version":0,"sectors":[],"scoutId":0,"scoutAt":0}` the whole match (read at tick 10k, 18k). |
| 5d | A wave hits a weaker part of my base | UNVERIFIED | All waves walked to the Town Hall from the east. I had no second building cluster to compare, and no memory sectors were ever written, so there was no target choice to observe. |
| 6a | FAR zoom | PASS | ZOOM button cycles NORMAL, a closer level, FAR, NORMAL (`110`, `111`, `112`). |
| 6b | Pinch | PASS (n=2) | Pinch-in zooms out (`115`), pinch-out from FAR returns to NORMAL (`116`). One pinch-out from NORMAL showed no zoom-in (`113`); the closer level may only be on the button (unclear). |

## Ranked issues

Severity: High = blocks or misleads a normal player; Medium = frequent friction; Low = polish. Class for all: actual-played unless noted.

### 1. High. First map tap with a build menu open is eaten and leaks a move order
Repro (n=4/4): select a Peasant, BUILD, tap a card twice (placing mode), then tap the visible map strip (y 105-268 px). Expected: place. Actual: the menu collapses, nothing is placed, and the selected worker walks to the tapped point (`17`, `19`, `22`, `72`). The menu covers ~75 percent of the map, the ghost starts at screen centre hidden under it, and a tap inside the menu hits another card ("Too close to another building", `40`). New players will not find the way to place a building. Same leak when tapping a unit with the menu open (3d).
Suggested card: **AI-380 Build menu: collapse on card pick, never leak the tap.** Collapse the menu as soon as the second tap enters placing mode (or show a one-row mini bar), keep the ghost at the last tap, and swallow the collapse tap. Pin: zero move orders issued by a menu-collapse tap.

### 2. High. Normal computer is flat: 2 Grunts per wave, no growth, no scout
Repro (n=1 long match, 10 waves): start Human vs Orc, Normal, defend. Waves of 2 Grunts every ~1500 ticks to tick 27,000; Orc kept 3 Peons; `computerMemory` empty; no scout. Contradicts `ai-373-computer-escalation.md` (waves 7/9/11/13, 9-10 workers). Possible cause (unconfirmed): the live computer always has a Raid unit out, which blocks the scout gate (`army.Exists(u => u.order == "Raid")` in `FirstMatchComputer.cs`), and reserve never reaches the wave threshold. Also the first raid (2 Grunts at ~tick 5800) killed an undefended 1500 HP Town Hall in ~1 minute, and two Footmen die early, so a first-time player loses in about 6 minutes without a clear warning beyond the banner.
Suggested card: **AI-381 Computer Normal live audit.** Replay the same seed offline, log wave size, worker count and scout state per minute, find why the AI-373 numbers do not reach the live match, fix, and add a pin for wave size at wave 3 and for `scoutAt > 0` by tick ~9000.

### 3. Medium-high. Group move ends as a tight blob, fights are one pile
Repro (n=2): 6-7 Footmen selected, one move order. They end within a 3x3 block, sprites overlap (`53`, `89`, `86`). The AI-378 spread keeps cells distinct but at the default zoom the sprites are wider than a cell. Combat feedback (numbers, bars) then stacks on one spot (`30`, `85`).
Suggested card: **AI-382 Group formation spacing.** Spread a group move target in a loose ring/grid with at least 1.5 cells of spacing for 5+ units, and offset damage numbers per attacker so they do not stack. Pin: max 2 units within 1 cell of any other after a group move of 6.

### 4. Medium-high. Double-tap "select same kind" is unreliable
Repro (n=5): double-tap a Footman. 1/5 selected the group (`51`), 4/5 selected one unit (`90`-`92`). The failing case used a 250 ms gap on an isolated unit with other Footmen on screen. Possible cause: the second tap is treated as a new tap when frame rate is low, or the rule ignores a unit that was already selected.
Suggested card: **AI-383 Double-tap select-kind reliability.** Detect the double tap by time and distance in the input layer rather than per frame, accept an already-selected unit, and add a touch fixture at 20 fps and 60 fps.

### 5. Medium. Combat alerts are weak: edge arrow is a square, ripple is a tiny chevron
`121-edge-live-*.png`: the edge marker is a solid orange block, no arrow shape; `52`/`56`: the move marker is a small chevron, not a ripple. Direction is right, and the banner plus LAST ATTACK work, so the information gets through, but the polish target of AI-305 is not met in this build. Attack-order ripple and tap-on-arrow jump are unverified.
Suggested card: **AI-384 Alert visuals check.** Compare the Web atlas build against the Editor shot for the arrow sprite (likely a missing sprite or atlas entry in `?art=atlas`), then re-playtest tap-to-jump and attack ripple on a Pixel 7 emulation.

### 6. Medium. SPLIT is not on any MORE page
Worker MORE = Repair / Dismiss / Back; army panels have no MORE. Either SPLIT is gated to some selection size I did not reach (box select of 5 Footmen showed none) or it is not wired.
Suggested card: **AI-385 Locate SPLIT.** Confirm where SPLIT lives, add it to the army MORE page, show MORE for army selections.

### 7. Medium. Idle units steal taps from buildings
Peasants that finish building idle on the Barracks door and win the tap, so the Barracks could not be selected for ~10 attempts (`77`-`83`, selected only at `84`). Starting workers are also idle at the beginning, and builders go idle after a build instead of returning to their previous job (`44`, `74`).
Suggested card: **AI-386 Building tap priority and builder resume.** Prefer the building when the tap lands on its body and the unit is idle behind it, and send a builder back to its last gather job.

### 8. Low-medium. Camera
The camera can be panned fully into black void (`100`). PLAY AGAIN keeps the old camera and the new match starts on a black screen (`130`).
Suggested card: **AI-387 Camera bounds and match start recentre.**

### 9. Low. Smaller items
- Build menu text still says "Tap it again to place it" (matches behavior, conflicts with the AI-370 intent).
- Wall mode "Stop Building" label is overlapped by the Wall icon (`59`).
- ZOOM button label is the next level, but at FAR it reads CLOSE and the cycle includes an unlabelled closer level (`110`-`112`).
- "Base under attack!" banner hides the status line and HQ bar text for several seconds (`30`, `31`).

## Timing and counters (match 2)

| Metric | Value |
| --- | --- |
| Time to first order | ~20 s of play (menu to first Peasant order) |
| Time to first recruit | ~3.5 game minutes (tick 2100; limited by wood/gold set-up, my own order) |
| Accidental taps / unintended orders | 4 of 4 menu-collapse taps leaked a move order; 2 mis-selects from idle units on the door |
| Faction/unit confusion | None: blue vs red/green sprites always clear |
| Frame-time, memory | Not measured (SwiftShader, no device) |
| Economy note | Gold reached 8,000+ unspent because pop cap (10, then 30) and farms gate units, not gold. Not logged as a defect. |

## Pending / unverified

- Attack-order ripple, tap on the edge arrow itself, worker hammer animation, walking out of the door, wave target choice.
- All Pixel 3 gates (touch p95 100 ms, 48 dp targets, fps, thermal): **Pending**, no device attached.
- Deployed SHA: **Unverified** (hash recorded above).

## Exact next action

Open AI-380 (build menu tap leak) first, then AI-381 (computer Normal audit); retest both on the live URL with this driver before the next device session.

## AI-384 checkpoint (2026-12-23, Game Coder)

Issue 5: fixed on branch `c/ai-384-alert-visuals`. The orange square was the arrow button background; the arrow itself was rotated with `GUIUtility.RotateAroundPivot` under a scaled `GUI.matrix`, which pivots at the unscaled point, so it was drawn off the button behind the top bar. The arrow is now a generated texture per direction. Ripple is an expanding ring; damage numbers sit above the HP bar. `RunOpeningEconomy` exit 0, `combat_fx=1`, 0 changed pins. Live WebGL, tap-on-arrow on a touch device: not verified.

Exact next action: build Web and replay rows 2a-2e of this report at 412x839.
