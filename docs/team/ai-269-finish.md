# AI-269 / AI-307 Claude finish (phone awareness pack)

- Branch `c/ai-269-finish` (not pushed), base main fdd0c4a + `origin/codex/ai-269-phone-awareness` 757c574. Runtime/HUD only; no rule change, 0 changed pins.
- Conflicts: `FirstMatchRuntime.cs` DrawMinimap (kept Codex's `DrawMinimapCamera` rectangle plus drag, dropped main's single camera dot; main's AI-273 `rect.Contains` full-target press, AI-319 seat dots and AI-330 dark edge are untouched and kept); `codex-outbox.md` (kept all entries). AI-273 layout (48 dp IDLE/minimap, strip SELECT, MORE) untouched; the awareness row (MAP, ZOOM, FOLLOW, CENTRE, 48 dp ControlH) sits above the bottom block.
- Stale fixture assertion fixed: Runtime boundary `IsHud` source check now expects `AwarenessIsHud(p)||`. Run 1 failed on it, run 2 green.
- Fixture: `AI004_OPENING_FIXTURES_SUCCEEDED` (run 2 of 3). Pins: 602/602 match `.tmp/pins-current.txt`, in order, 0 diff.
- Web: dev build `AI018_WEBGL_BUILD_SUCCEEDED bytes=61468892`, port 4266, `check-web --mobile` Pixel 7 PASS.
- Walkthrough 390x844 touch (Playwright, emulation only, `unity/Logs/ai269-shots/`, uncommitted): default zoom shows the base at about 14 cells wide; MAP opens a whole-map overview (terrain, black unexplored fog, pins, white camera rectangle); tap in overview moves the camera and rectangle; minimap tap and drag move the camera; ZOOM cycles CLOSE, NORMAL, FAR, CLOSE; FOLLOW ON centres the selected unit; a minimap tap cancels follow; CENTRE returns to the unit and says "Select a unit or building first." with no selection.
- Weak spots: online fog needs AI-251 (Quantum grid; enemy pins hidden without it); the awareness row costs one control row of battlefield; no pan-cancel-follow capture (two-finger pan not scripted); no before build (before = ai-273 captures); the 48 dp minimap is small, the overview is the usable map; no physical phone.
- Next action: game-playtester on a phone against a dev build, then merge `c/ai-269-finish`.
