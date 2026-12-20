# AI-298 Mobile UI review: public build, iPhone Safari readiness

Reviewer: Mobile UI Expert. Date: 2026-12-20. Target: https://ash-and-iron-unity.onrender.com (public build; SHA not exposed by the page, record it from Render deploy log).

## Layer and method (read this first)

All evidence is **browser emulation on Windows, not a physical iPhone**:

- Playwright Chromium (hasTouch, isMobile, DSF 3) at 390x844 and 430x932, SwiftShader GL.
- Playwright WebKit 2388 (hasTouch, DSF 3, 390x844). This is the WebKit engine but not iOS Safari: no address bar, no notch, no `env(safe-area-inset-*)` values, no iOS gesture system.
- Real Safari behaviours (collapsing toolbar, home-indicator swipe, `gesturestart` page zoom, memory kills) are therefore **inferred from the code, not observed**.
- Flow exercised with `touchscreen.tap`: lobby, Play Now, Workers group, Build sheet, wall ghost placement (Confirm/Cancel card), Town Hall select, BASE jump. Pan and pinch were sent through CDP touch events on Chromium only (WebKit has no CDP). Army select-and-move and the actual Confirm of a building were not exercised.
- Screenshots: `c:\projects\Ash and Iron\.tmp\ai-298\` (prefix `cr390`, `cr430`, `wk390`).
- Tap sizes below are measured from 3x screenshots (px / 3 = CSS px, treated as dp, the project convention from AI-023).

## Summary of measurements

| Item | Result |
|---|---|
| Viewport after load | innerHeight 844 / 932, visualViewport scale 1, scrollY 0, document height equals viewport (no page scroll) |
| Double-tap on canvas | page scale stayed 1 (Chromium and WebKit emulation) |
| CDP pan and two-finger pinch (Chromium) | scale stayed 1, scrollY 0, no page scroll |
| Load to hide of loading bar | Chromium 5.7 s / 6.4 s, WebKit 10.5 s (fast desktop link, cold cache, SwiftShader) |
| Transfer | about 15.4 MB (`Content-Length` sum) |
| Compression | Console warns on all three `.unityweb` files: server does not send `Content-Encoding`, so Unity uses the slow JS decompression fallback |
| JS heap after start (Chromium) | about 60 MB (WASM heap is separate and not measured; WebKit exposes no `performance.memory`) |
| Console errors | none |

## Findings, ranked

### F1 (High) Bottom controls sit flush with the screen edge and ignore the home indicator
- Repro: start match at 390x844 (`wk390-10-play-10s.png`, `wk390-30-build.png`). The bottom button row (Army/Workers, Gold/Wood/Stone/Build, Confirm/Cancel) ends at y=2510 of 2532 px, so 7 CSS px from the bottom. The top bar starts at y=0.
- On an iPhone the home-indicator zone is 34 dp and the notch/Dynamic Island 47-59 dp. Emulation reports no insets, so this is predicted, not observed. The HUD reads `Screen.safeArea` (`FirstMatchRuntime.cs` line 309), but Unity WebGL returns the full canvas for `safeArea` on Safari, and the template never feeds the CSS insets in. `viewport-fit=cover` is set, which makes this worse because content really is drawn under the notch.
- Risk: Menu, Base and the resource strip under the Dynamic Island; Confirm/Cancel taps near the home-indicator swipe zone trigger the system gesture or are lost.
- Fix (template, `unity/Assets/WebGLTemplates/AshIron/index.html`): read insets with a hidden probe element using `padding: env(safe-area-inset-top) ... ` (or `getComputedStyle` on a `position:fixed` div), and push them to Unity after load with `instance.SendMessage("<runtime GameObject>", "SetSafeInsets", "top,right,bottom,left")`. In the runtime, `FirstMatchHud.Compute` should use those values instead of `Screen.safeArea` on WebGL. Alternative: set the canvas itself inside the insets (`top: env(safe-area-inset-top)` etc.) and draw the page background colour `#0d1a1c` in the margins. Fixture sets already include (412x915, 48/34) and (390x844, 47/34), so only the plumbing is missing. Likely covered by Codex AI-265 slice 6 if it owns safe-area; confirm.
- Acceptance: on a physical iPhone 13 or later, top bar text starts below the island, bottom row has at least 34 dp clear below it.

### F2 (High) Frequent HUD buttons are about 43 dp high, below the 48 dp target
- Measured: MENU and BASE 43 dp high (55 dp wide); Select, Move, Stop, Dismiss, Gold/Wood/Stone/Build, Army, Workers, Peasant/Scout/Aldren/Nera, Confirm, Cancel all about 43 dp (130 px / 3). Lobby buttons: HOW TO PLAY, Easy/Normal/Hard, Map, Settings, Opponent, Play Online about 44 dp; Play Now about 52 dp. Build sheet rows are about 59 dp (OK). The "X" close in the selection card is a small glyph, about 20 dp visible target (`wk390-22-tap2.png`).
- AI-023 claimed 48 units, but the layout is scaled to the screen (rows are 48 layout units scaled by 0.9 at 390 wide). So the 48 dp rule fails at 390 and probably at 360. Impact: missed taps on the most-used controls, worst for Stop/Dismiss next to each other (Dismiss destroys units).
- Fix: in `FirstMatchHud.Compute`/`ControlHeight(scale)` clamp the rendered height to `max(48 * dpPerLayoutUnit, ...)` after the scale, or lower the layout scale floor. The panel then grows about 6 dp per row (three rows, about 18 dp), which the map letterbox can absorb (the map area is 570 dp tall). Also give "X" a 48x48 hit rectangle. Codex slice 6 likely covers button sizing; verify with the same measurement.
- Acceptance: automated check that every interactive rect is at least 48x48 CSS px at 390x844 and 360x800.

### F3 (High) Dismiss is destructive and adjacent to Stop/Select with no confirmation (accidental tap)
- `wk390-20-workers.png`: Stop and Dismiss (red) sit side by side in the second row, 43 dp high, gap about 5 dp. A mis-tap at thumb speed dismisses all selected workers (the log shows `DISMISS` is a single-tap slot).
- Fix: move Dismiss away from Stop (own row or inside a "More" slot), or require a second tap (button turns "Confirm dismiss" for 2 s). File: the card slot layout that emits `AI087_CARD` (in `FirstMatchRuntime.cs`; coordinate with the owner, do not edit while it is owned elsewhere).

### F4 (Medium) Loading: 15 MB and 6-10 s warm, no gzip/brotli header, bare loading UI
- Console: "reduce startup time if you configure your web server to add Content-Encoding" for framework, data and wasm. Unity falls back to JS decompression, which costs main-thread time on a phone (WebKit took 10.5 s here versus 5.7 s in Chromium). Cold cellular load of 15 MB is the biggest first-minute risk for iPhone players.
- Fix (server, not template): on Render serve `Build/*.unityweb` with the right `Content-Encoding` (gz or br; the file kind depends on the Unity compression setting), via the static server config or headers file. If the files are Brotli, Safari only accepts `br` over HTTPS (fine here). Then re-measure.
- Template: `#unity-loading` has no `env(safe-area-inset-*)` padding and shows no percentage or retry text; add "Loading n%" and a failure message instead of `alert(message)` (line 54), since `alert` is poor UX in Safari and blocks the page.
- Memory: Unity WebGL on iOS Safari is killed around 300-400 MB of total tab memory; nothing observed here, but record `performance.memory`-like data on a real device (use Safari Web Inspector, Timelines/Memory). Not verified.

### F5 (Medium) Safari-specific gesture and viewport guards are missing from the template
- Emulation showed no page zoom or scroll (good: `touch-action:none`, `overflow:hidden`, `overscroll-behavior:none`, `user-scalable=no`). But iOS Safari ignores `user-scalable=no` since iOS 10 and fires `gesturestart/gesturechange` on pinch; `touch-action:none` on the canvas covers touches that start on it, but not touches that start on `body`, the loading div or the warning banner. Also double-tap on the loading/warning areas and long-press text selection/callout are not disabled.
- Fix in `index.html` `<style>`/`<script>`: add `-webkit-touch-callout:none; -webkit-user-select:none; user-select:none; -webkit-tap-highlight-color:transparent;` on `html, body, #unity-canvas`; `document.addEventListener('gesturestart', e => e.preventDefault(), {passive:false})` (also `gesturechange`, `gestureend`); `touchmove` listener with `preventDefault` on `document` for non-canvas targets; `touch-action:none` on `body`.
- Viewport height: `height:100dvh` on the canvas is correct and was stable (844 equals innerHeight). Keep `100vh` as the fallback (already there). Add a `resize` and `orientationchange` handler to confirm the canvas follows `visualViewport` when the Safari toolbar collapses; not verifiable in emulation. Real-device check required.
- Fullscreen button element exists but is `hidden`, which is right: iPhone Safari does not support the Fullscreen API on non-video elements. Suggest an "Add to Home Screen" hint plus `<meta name="apple-mobile-web-app-capable" content="yes">` and `apple-mobile-web-app-status-bar-style="black-translucent"` so a standalone launch gives full height (these also make F1 insets important).

### F6 (Medium) Orientation not handled
- No orientation lock or rotate prompt. Landscape was not rendered in this pass (not tested, not claimed). Portrait HUD is the only designed layout (AI-005); landscape on iPhone has insets on the left and right too, and the same plumbing in F1 must cover them.
- Fix: either a CSS overlay "Rotate your phone" when `(orientation: landscape) and (max-height: 500px)`, or confirm landscape HUD with the existing fixture (1280x720 profile exists, but not 844x390).

### F7 (Low) Text legibility and HUD density
- Body text in the top hint line and bottom hint line is 14-15 dp equivalent (about 45 px at 3x), legible. Cost labels "460g 80w" in red on dark are legible but the contrast of the lilac "Stop"/"Dismiss" text on the maroon (`wk390-20-workers.png`) is about 4:1; raise lightness.
- The top hint "Tap a unit or drag a box to select. Drag empty ground to pan. Pinch to zoom." wraps to two lines and the strip below the top bar is about 90 dp, so the HUD takes about 96 dp top and about 170 dp bottom of 844 (32 percent). Acceptable, but the Build sheet (`wk390-30-build.png`) hides the whole lower map, including the town hall, so the player cannot see where the building will go until they pick one (the sheet then closes, `wk390-32-place2.png`, which is good).
- Wall placement toast "WALL site is clear. Tap again or CONFIRM." overlays the map centre (about 40 dp tall) and may cover the ghost; low impact.
- Lobby (`cr390-01-start.png`): fits 844 dp without scroll but the bottom caption "Solo vs Orc computer" ends at about 5 dp from the bottom edge (see F1); on a 667 dp phone (iPhone SE) the lobby will not fit; no scroll was tested (SE size not in scope).

### F8 (Low) No visible touch feedback latency data
- Not measured (AI-024 touch-to-feedback needs a device or recorded video; emulation timings are not representative). Log lines (`AI087_TAP`, `AI023_SELECT`) carry sim ticks only, no wall-clock. Suggest adding `performance.now()` to those logs so the Playtester can compute feedback latency in the same run.

## What looked fine
- No page scroll, no page zoom on double-tap, pinch and pan in emulation; canvas resizes to 100dvh; DSF 3 renders sharply (canvas 1170x2532 buffer).
- Selection, Workers group, Build sheet (rows about 59 dp), wall ghost with Confirm/Cancel, BASE jump and Town Hall select all registered on first tap in both engines with the expected log lines.
- Same behaviour in Chromium and WebKit; no console errors.

## Likely covered by Codex AI-265 slice 6 (HUD frame rework)
F1 safe-area use inside HUD layout, F2 button sizing, F3 slot layout (Dismiss placement), F7 density and contrast. Re-run this review's tap-size measurement against its candidate before accepting.

## Not covered by slice 6 (template / server work)
F4 compression headers and loader UI, F5 gesture guards, apple meta tags, F6 orientation prompt, F1 insets bridge from the page into Unity (the template half), F8 log timestamps.

## Acceptance scenario for the Playtester (physical iPhone, Safari, public URL)
1. iPhone with notch/island, portrait, Safari tab (not standalone). Record device, iOS version, build SHA, layer = physical.
2. Cold load on cellular or throttled 4G: time from tap to interactive lobby; target at most 15 s, record the Safari memory graph.
3. Play Now, then within 60 s: tap Workers, tap Gold, open Build, place Barracks, tap Army, move it, pan and pinch.
4. Pass if: no element inside the notch or home-indicator zone, every button at least 48 x 48 dp, zero accidental Dismiss in 20 attempts at normal speed, no page zoom/scroll/pull-to-refresh, no address-bar jump, and rotating the phone gives a rotate prompt or a usable landscape HUD.
5. Screen record at 60 fps and count frames from touch to first visual feedback (AI-024).

## AI-298a checkpoint (2026-12-21, Game Coder)
Template-only fix for F1 (safe-area padding, 100dvh), F4 (progress bar with percent, in-page error instead of alert) and F5 (gesture guards, touch/callout/select CSS, apple/theme meta), plus F6 rotate-to-portrait overlay (landscape, max-height 500px, coarse pointer). Verified only against a stub createUnityInstance in Playwright WebKit and Chromium at 390x844 DSF 3 (progress 42%, error message, overlay flex in landscape and none on desktop; safe-area padding is 0 in headless, so env() insets are not exercised). The real Web build was NOT made: bootstrap failed twice (SDK import timeout 1800 s, then Unity Package Manager IPC timeout 30 s in the install step) while other Unity builds ran. Needs a real build plus a physical iPhone check.
