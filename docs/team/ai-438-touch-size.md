# AI-438 buttons as large as they should be, AI-413 ground taps beside a crowd

Date: 2026-12-24. Branch `c/ai-438-touch-size`, base 99f14402. Presentation only; no simulation rule, no button added or removed.
Everything below is a fixture or a headless Chromium with emulated touch. A browser is not a phone.

## AI-438: the cause

The Web canvas is sized in device pixels (CSS px x devicePixelRatio). `FirstMatchHud.Compute` takes `scale = min(W/420, H/740)` from those
pixels and keeps controls at `max(48, 48/scale)` layout units. On a DPR 2 page the scale is above 1, so the floor is 48 units, but one unit is
only `cssWidth/420` CSS px: 41 CSS px at 360 wide, 47 at 412. At DPR 1 the floor works, which is why the fixtures did not see it.

## The change

- `Compute` takes `pxPerCss` (the browser's ratio from `AshAndIronPixelRatio` in `FirstMatchCardTouch.jslib`; 1 in the editor and on Android,
  where the layout is exactly as before).
- Target: 44 CSS px at 360 wide, 48 from 412, linear between. Capped at 51.4 layout units.
- Where the controls grow, the same height is given back: bottom block margins 8 to 4 and 3, strip minimum 62 to 60, top bar 104 to 97.
  The notice starts 3 units higher so both lines stay whole (the first build showed the descenders touching the bar edge).

## Result (share of the page height the HUD covers, from the fixture's ART438 lines)

"idle" is top bar, bottom block and the button row; "selected" adds DESELECT; "training" adds the training strip.

| page (DPR) | control CSS px, before to after | idle | selected | training |
|---|---|---|---|---|
| 360x640 (2, 3) | 41.1 to 44.0 | 45.3 to 44.3% | 52.2 to 51.7% | 59.2 to 59.1% |
| 390x844 (3) | 44.6 to 46.3 | 37.2 to 35.8% | 42.9 to 41.8% | 48.6 to 47.7% |
| 412x915 (2, 2.625) | 47.1 to 48.0 | 36.2 to 34.6% | 41.8 to 40.3% | 47.4 to 46.0% |
| 430x932 (3) | 49.1, unchanged | 37.1% | 42.8% | 48.6% |
| 320x568 (2) | 36.6 to 39.2 | 45.3 to 44.4% | 52.3 to 51.9% | 59.3 to 59.3% |
| 360x560 (2) | 36.3 to 38.9 | 45.7 to 44.8% | 52.7 to 52.2% | 59.7 to 59.7% |

The goal is met at 360x640 and larger. It is **not** met on a 320 wide page or a short page (360x560, a phone with a large browser bar):
44 CSS px there would cover more land than before, so the controls grow only as far as the height given back pays for.

## AI-413

With own units selected, a touch tap picks an own soldier by its drawing, its finger-sized box or its own cell. The 1.6 cell foot radius
applies only with nothing selected. Mouse, SELECT ON, armed orders and enemy taps are unchanged.

Dense group of 12, bare-ground taps that take a soldier instead of ordering (fixture, ART413): painted 1321 to 301 of 3048, classic
1545 to 359 of 2631. Every tap on a drawn soldier still selects (1321 of 1321, 849 of 849). The rest of the grabs are inside a finger box.

## Evidence

- `RunOpeningEconomy` on the committed code: exit 0, marker with `touch_size=1 crowd_ground=1`; 737 pins, no difference from `.tmp/pins-current.txt`.
- Two earlier runs failed and were fixed: the fixture that asserts the HUD boundary depends only on the screen (now allows the pixel ratio,
  which belongs to the screen), and `hud_polish`, whose injected layout my new ratio field overwrote (it now starts at 1).
- Web build (release) `AI018_WEBGL_BUILD_SUCCEEDED bytes=22315149`; SHA-256 `Web.wasm.unityweb` 0650bf3c4f5a11f874d8f49e13682eddd7b83d15b6bfcc5989d2dac99ad0ec58,
  `Web.data.unityweb` d6dc22a82174b80f37d3cd78e91c7903611fc4d67667d9872704beade0ab91fc.
- Screenshots at DPR 2 in `.tmp/ai-438-shots` of the main checkout: 360x640, 412x915 and 320x568 (menu, idle, army, build list, information,
  placing). `412-03-move-beside.png`: army selected, tap between two columns, "Group move accepted (6 units)".

## Not verified, and weak

- No real phone, no iOS Safari, no browser run at DPR 3, no safe-area insets, no Android build.
- Text is still 14 layout units, about 12 CSS px at 360 wide: the same device-pixel cause. Not changed (labels would need new fitting).
- The lower card row is now 3 units (2.6 CSS px) from the canvas edge; only reported safe-area insets keep it off a home indicator.
- `unity/scripts/menu-geometry.mjs` does not know the pixel ratio; menu buttons moved by a few px and taps still land.
