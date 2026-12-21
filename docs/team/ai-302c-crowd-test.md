# AI-302c-playtest: Human atlas art, kind check and 30-tap crowd test

Role: Game Playtester. Date: 2026-12-21. Not committed. Gameplay code untouched.

## Build and environment

- Layer: **Unity Web, emulated mobile, headless Chromium with software GL (SwiftShader)**. Not a device. Nothing here counts toward the Pixel 3 gates (AI-011 touch, performance, thermal), which stay **Pending**.
- Source: commit `c3b4d92`, branch `c/ai-302b-unity`, served at http://127.0.0.1:4259/ from `.tmp/ai-292-web/unity/Builds/Web`.
- `Build/Web.wasm.unityweb` SHA-256: `3318d4c13ad4e4bd59db7c62a94eed582e7fd8aedffee9fc2a64c1078ddb9f43` (this build has no `.gz`).
- Windows 10.0.19045, Playwright Chromium 159.0.8154.6, viewport 412x839 CSS, DPR 2, touch input (`touchscreen.tap`), default camera (zoom and tilt not changed).
- Candidate: `?art=atlas&artstats=1`. Baseline: same URL without `art=atlas`.
- Scale fixed at 1.1 by D-302-07. Scale is not flagged for any unit.
- Drivers: `.tmp/ai302c-repl.mjs`, `.tmp/ai302c-crowd.mjs`, `.tmp/c.sh`. Evidence: `.tmp/ai-302c-shots/` (177 PNG, plus `on/result.json`, `off/result.json`).

## 1. Normal match, mixed army (atlas ON, actual-played)

Two normal matches (Human Valorian vs Orc, Normal, First Land) were played with taps only. Both reached Footman, Peasant, Archer, Pikeman, Crossbowman, Knight, Scout, Siege Engine and the hero Aldren the Warden. Both ended in Victory about 12 s after the army attack-moved on the Orc base, with 0 Human losses in the second match.

Consequences:

- The Orc computer never produced a crowded fight. Sustained crowd work used the `?d20=1&foot=1` dense-passage fixture (40 Footmen, both sides drawn with the Footman atlas, Orc side red). Layer: Unity Web emulated mobile, fixture.
- No Human atlas unit died in the observed captures except in the D20 fixture. Death clips are therefore **Unverified** for every kind except Footman, and even Footman was not frame-checked (see below).
- The second hero (Nera) was queued twice and never appeared (hero button tapped at the Town Hall). Not reached, **Unverified**. It may be a one-hero rule; no source read.

### Per-unit result

Crops are in `.tmp/ai-302c-shots/kind-*.png` (one close crop per kind, 3x nearest-neighbour from DPR-2 screenshots at gameplay zoom). Sources: `c-w1.png` (fight at the Orc base), `c-b6hall.png`, `c-t1.png`. Facing while moving was checked from burst sequences `mvW/mvN/mvS/mvE*.png` and the attack-move burst `ft*.png`.

| Unit | Facing while moving | Pivot at foot | HP bar height | Attack clip | Death clip | Verdict |
|---|---|---|---|---|---|---|
| Footman | Shield-on-back when moving up-screen, side view when moving across, front when idle. Matches direction of travel. | Feet sit on the ring top edge, no float or sink | Bar clears the helmet, no overlap with the plume | Strike flash seen in `ft*` and D20 frames | Unverified | **PASS** (death unverified) |
| Peasant | Chops, carries wood and picks consistently at tree, mine and quarry. | OK | OK | n/a (gather clip seen) | Unverified | **PASS** (gather only) |
| Archer | Hood and bow, faces the target when shooting (`kind-archer-attack.png`). | OK | OK | Draw and release seen | Unverified | **PASS** (death unverified) |
| Pikeman | Spear points along travel, cream cap reads clearly. | OK | OK | Not isolated, spear thrust not confirmed | Unverified | **PASS** on facing, pivot, bar; attack Unverified |
| Crossbowman | Spiked helm, crossbow raised toward the target. | OK | OK | Aim pose seen | Unverified | **PASS** (death unverified) |
| Knight | Armoured, shield and mace. Could not be told apart from the hero by eye in the crowd (no HUD text captured next to the crop). | Looks OK | OK | Unverified | Unverified | **Unverified** (identity not confirmed) |
| Scout | Horse unit with bow rider (`kind-scout.png`). Faces left or right correctly in the stills. | Horse hooves on the shadow, OK | Bar sits on the rider's cap, slightly high but readable | Unverified | Unverified | **PASS** on still frames, clips Unverified |
| Siege Engine | Large blue box with hammer arm. Shows the same side when moving E and W; rear view moving N. Needs one confirmation of front and rear on a single engine. | Wheels on the shadow | Bar clears the frame | Unverified (no structure siege captured) | Unverified | **Unverified** (orientation not isolated) |
| Hero Aldren | Winged-helm figure, shield and mace. Identity matches the Town Hall hero card. | OK | OK | Unverified | Unverified | **PASS** on still, clips Unverified |
| Hero Nera | Not reached | - | - | - | - | **Unverified** |

Summary: no unit FAILS. Five PASS on facing, pivot and HP bar. Knight, Siege Engine and Nera stay Unverified. Attack and death clips are mostly Unverified because the AI collapses too fast.

## 2. 30-tap crowd test (D20 fixture, live fight, emulated touch)

Method (`.tmp/ai302c-crowd.mjs`, same seed for both arms): warm 12 s, a 30 s no-input frame window, then 30 taps. Each tap: a quick JPEG screenshot, pick a random blue (friendly) body pixel in the crowd band (x 165-270 CSS), tap it, screenshot, locate the yellow selection ring, then arm Move and tap open ground, screenshot, check that the ring moved. Screenshots, the 400 ms or more of capture latency and moving units add noise, so this is a proxy for "right unit selected", not a human test.

"Selection under finger" = ring centroid within 16 px horizontally and -6..+40 px below the tap point.

| Arm | Selected the unit under the finger | Selected another unit | No selection | Ordered unit moved | Result (select and move) |
|---|---|---|---|---|---|
| Art ON (`?art=atlas`) | 15 / 30 | 8 | 7 | 21 of 22 selected | 13 / 30 |
| Art OFF (baseline) | 13 / 30 | 13 | 4 | 23 of 26 selected | 12 / 30 |

- Tap accuracy ON: **15/30 intended selections**, 13/30 full select-and-order. Baseline is 13/30 and 12/30. Art ON is not worse than OFF on this proxy.
- Both arms are far below the "0 unintended orders in 30" gate. This is **not** a pass and not a fail of that gate: headless latency, moving overlapping units and a pixel-based ring detector make the number unreliable. The gate is **Pending physical Pixel 3**.
- Observed failure pattern (both arms): two overlapping bodies in a column, tap on the edge of the rear one selects the neighbour (see `dbg3.png`, ring under the right-hand unit of a pair). Selection looks like nearest ground position, not sprite hit, so the art does not change it.
- An earlier unpaused run used a wider target band and scored worse in both arms (ON 5/30, OFF 0/30 under the same criteria). The band was narrowed to the crowd and the numbers above are from that run. All three runs are in the logs.
- Pause blocks selection and orders ("Paused. Tap Resume to select or command"), so a frozen crowd test is not possible.

### Frame times (software GL, ratio only, SwiftShader at 8-10 fps)

No-input 30 s window in the D20 fight, render-to-render interval in ms (frames that issued draws only):

| Run | Arm | n | p50 | p95 | p99 | max | Draw calls median / max |
|---|---|---|---|---|---|---|---|
| A (third run, quiet CPU) | ON | 243 | 116.7 | 133.4 | 133.4 | 133.4 | 132 / 151 |
| A | OFF | 260 | 116.7 | 133.4 | 133.4 | 133.4 | 119 / 130 |
| B (second run, quiet CPU) | ON | 279 | 100.0 | 116.8 | 133.4 | 133.4 | 133 / 154 |
| B | OFF | 290 | 100.0 | 116.7 | 116.8 | 133.4 | 119 / 130 |

- Frame time is identical ON versus OFF in this environment. Absolute values are meaningless for the Pixel 3 budget (30 fps, p95 ≤ 36.7 ms, p99 ≤ 50 ms, worst ≤ 100 ms), which stays **Pending**.
- During the tap window (screenshots included) the numbers are inflated by capture: ON p50 116.7, p95 250, p99 433; OFF p50 116.7, p95 267, p99 533. Do not use these as performance data. A first run with a second Unity instance running gave p50 167 ms ON, which is contention, discarded.
- Draw calls: ON +13 median (+11 percent) and +24 max in a 40-unit fight (132 vs 119).
- Texture memory (`AI302B_STATS`): D20, ON 3,415,397 B, OFF 2,020,705 B, so +1.39 MB (+69 percent). Normal match with Peasant and Human atlases loaded: 5,956,425 B (5 units). Atlas load: peasant 512x288, human 512x340, cell 96, Point filter, 4-7 ms each.
- JS heap and GC: GC memory 2.4-2.9 MB in both arms, no growth over 5 min.

## 3. Readability at gameplay zoom (observation, not interpretation)

- Seats (Human cobalt vs Orc vermilion in D20) are separable at a glance. Friendly selection rings and HP bars are clear.
- Kinds: Crossbowman (spiked helm) vs Archer (hooded bow) and Pikeman (cream cap and spear) read apart from Footman. Footman is a grey-faced tower-shield "capsule" that looks the same facing away or toward the camera.
- In tight blobs (18 units) bodies overlap so much that individual kinds are lost and bars and rings hide each other. This follows from 1.1 scale and tile spacing, not from art defects. Art Director to interpret.
- Cosmetics: no unit gets a competitive visual advantage from the atlas (same footprint and seat tint). Not verified against hit boxes.

## Findings

1. **Crowd selection ambiguity (Medium, both arms).** Tapping the edge of an overlapping unit selects the neighbour. Same rate with art ON and OFF, so not an atlas regression, but it is the most likely cause of unintended orders on the Pixel 3. Repro: D20 fixture, tap the left edge of the rear body in a column pair; about 8 of 30 with art on.
2. **Atlas cost (Low until measured on device).** +13 draw calls and +1.4 MB texture in a 40-unit fight. Software GL cannot show a frame-time difference; needs the Pixel 3.
3. **Coverage gap (Process).** The Orc computer loses in about 12 s, so attack and death clips for Human kinds, the second hero and Knight identity could not be verified in a normal match.

Incidental, outside atlas scope: queueing several buildings in a row with one Peasant leaves earlier foundations at 41-99 percent ("No builder", needs Resume); only the last placement is built. The tap at (395,690) on the minimap jumps the camera.

## Concrete fixes

1. Dev: add a tap-hit test that prefers the unit whose body sprite covers the touch point and use feet distance only as a tie-break, then re-run this 30-tap script (`.tmp/ai302c-crowd.mjs on '&art=atlas' 7`). Owner: gameplay or input.
2. Dev or Art: give the Footman a front-facing cue (face or helm slit on the shield side) so back and front differ at 1.1 scale. Art Director decides.
3. Test: add a way to hold a stable crowd (a pause that still accepts selection, or a per-unit order log read by `readWebMatch`) so tap accuracy can be counted from state, not pixels.
4. Test: extend the dense fixture to a mixed-kind variant (Pikeman, Archer, Crossbowman, Knight, Siege, hero) so attack and death clips for every kind can be captured in one run.
5. Dev: make multiple pending foundations auto-resume or queue builders, or show a warning when a placement loses its builder.

## Pending and unverified

- Pixel 3: frame times, thermal, touch-to-feedback p95 ≤ 100 ms, 48 dp targets, zero unintended orders in 30. All **Pending**.
- Android emulator smoke: not run.
- Death clips for all Human kinds, attack clips for Pikeman, Knight, Scout, Siege, hero. Knight identity, Siege front and rear, Nera. All **Unverified**.
- Phaser reference: not run.

## Exact next action

Run `node .tmp/ai302c-crowd.mjs on '&art=atlas' 7` again after fix 1 and 3 land, and run the same scenario on the Pixel 3 with a physical touch log (`?art=atlas&artstats=1`, D20 `foot=1`) to close the touch and frame-time gates.
