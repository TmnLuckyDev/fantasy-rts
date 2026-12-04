# AI-023 Unambiguous touch orders (ST-01)

Owner: Game Coder. Depends on KA-01. Related: AI-005 P-02/P-03, AI-016 replay.

## Ambiguities found in d264ea7 (by reading `FirstMatchRuntime.Update`)

1. Only `GetTouch(0)` was tracked. A second finger that landed while finger 0 stayed inside the slop still produced a world order when finger 0 lifted (pinch with one stationary finger, extra finger tap).
2. After one finger of a pinch lifted, the remaining finger became index 0 and could pan the world.
3. Zoom and one-finger pan ran in the same frame, so a pinch could also pan.
4. `TouchPhase.Canceled` was not handled; stale drag state survived until the next `Began`.
5. No hold limit: a long press ordered on release. AI-005 P-02 requires frozen slop and long-press rules.
6. Rejected taps were silent when paused, with nothing selected, or on an invalid target. Selection only changed a ring (0.72 scale) and a text line.
7. Frequent HUD buttons were 42 layout units high (about 41 dp on a 412 dp phone). Below the 48 dp target.
8. No command log, so single registration of an accepted order could not be shown.

## Change

- New pure `Runtime/FirstMatchGesture.cs`: one-pointer classifier. Frozen rules: tap = stays within slop (touch 24 px, mouse 14 px), released within 0.6 s, began off the HUD, no second finger, no cancel. Any second finger or cancel poisons the gesture until it ends. Pan only after the slop and only when valid.
- `FirstMatchRuntime`: touch loop follows the primary `fingerId`, invalidates on extra finger or cancel, cancels on a missing touch. HUD hit area and buttons use `ControlHeight(scale)`: at least 48 dp-equivalent (1 CSS px = 1 dp assumed; Screen.dpi is not trusted in WebGL), so panel height is derived.
- Acknowledgements: accepted order logs `AI023_ORDER seq=N order unit x y target tick` once and shows a pulsing move/attack marker. Every rejection (paused, nothing selected, wrong unit type, hidden or invalid target, match ended) logs `AI023_REJECT`, sets the notice and shows a purple marker at the tap. Selecting logs `AI023_SELECT` and shows a pale marker; selection ring enlarged to 0.95.
- Simulation untouched.

## Validation (editor 6000.6.5f1, WebGL, Playwright Chromium Pixel 7 emulation 412x915 touch, CDP touch events)

- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` printed `AI004_OPENING_FIXTURES_SUCCEEDED ... save_resume=1 recovery=1 gesture_tap=1 gesture_pan=1 gesture_extra_finger=1 gesture_cancel=1 gesture_hud=1 gesture_long_hold=1 hud_48dp=1`.
- Build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6388422`; `check-web.mjs --mobile` PASS.
- Script `.tmp/ai023-touch-matrix.mjs` (port 4179, fresh context): no-selection tap gave 1 reject; select gave 1 SELECT; 5 valid taps including two fast direction changes (about 8-10 ticks apart) gave 5 ORDER lines, seq 1-5 once each. Zero ORDER lines for fast pan, slow pan, pinch, pinch with one stationary finger, extra-finger tap, touchCancel, 900 ms hold, HUD panel tap, top bar tap, drag started on HUD, release on HUD. A normal tap afterwards gave order seq 6.
- Layout screenshot at 412x915: three button rows of 48 units, panel fits.

## Not covered

Physical device response (GR-04), edge/system gestures, mouse parity in browser, screen recording, left-hand reach (P-03). The 48 dp claim assumes 1 CSS px = 1 dp; confirm on the binding device. The MOVE and ATTACK HUD buttons still only change the notice text.

## Checkpoint 2026-12-04

Status: candidate frozen, ready for AI-016 replay on port 4179. Next action: Game Playtester replays P-02 on the 4179 candidate with screen recording.
