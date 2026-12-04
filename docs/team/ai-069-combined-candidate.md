# AI-069 Combined candidate

## Checkpoint 2026-12-04, Step 1 (Game Coder, Sonnet)

- Status: Step 1 done. Candidate frozen on port 4184.
- Source: `9e65f15` (AI-068 `c0c8b52` + AI-029 phase 2 `536babd`, `9e65f15`), clean worktree `.tmp/combined-unity-20261204`, Library copied from `.tmp/ai029b-unity-20261204`.
- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with 100 keys all `=1`, no compile errors. Milestones unchanged: `war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794`. No merge fix needed.
- Build: `FirstMatchWebBuild.BuildWeb` exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6422374`.
- SHA-256 `Build/Web.wasm.gz` = `7B586EF78E1060EF2CE78AA4F9072DF009B8F16F80BDC2618D8573AD78DF4BAC`; `Build/Web.data.gz` = `EC096B2FB7D34158A504B9A486F589B27EB6466393F3EA5C13180D48CBA10C47`.
- Serve: `node scripts/serve-web.mjs 4184` from `.tmp/combined-unity-20261204/unity`. `check-web.mjs http://127.0.0.1:4184/ --mobile`: Pixel 7 emulation PASS (14536 ms).
- Environment: Unity 6000.6.5f1, WebGL, Windows 10. Note: with `Start-Process` the `-projectPath` and `-logFile` arguments must be wrapped in literal quotes because the path contains spaces; otherwise Unity exits 1 with no log.
- Next: AI-067 on port 4185 (new staging dir), then AI-066.

## Codex takeover

- Status: combined build verified. The Unity source on the branch matches `9e65f15`. The detached staging HEAD `3fd69a5` adds documentation. The staging checkout contains Unity-generated local changes.
- Checks: `unity/Logs/fx.log` records 100 passing keys and the required Orc milestone ticks 258, 1601, 1905 and 2794. `unity/Logs/web.log` records the successful build. Port 4184 returned HTTP 200 and the raw served gzip SHA-256 matched the report.
- Exact next action: Game Playtester runs all four AI-065 lines three times each on 4184 before the next Runtime change. Preserve the frozen artifact.

## Checkpoint 2026-12-04, Steps 2 and 3 (Game Coder, Sonnet)

- Status: AI-067 and AI-066 done, frozen on port 4185 from `.tmp/ai067-unity-20261204`.
- AI-067 (commit `60133e6` code): after the outcome a world tap says "Match ended. Tap NEW to start another match." (checked before the paused notice, so it never selects) and the orders and group rows are not drawn. A ground tap with a group selected near a friendly unit now issues the group Move and keeps the group (selection rule changed: the group wins over single re-select; to change the selected unit, clear the group first by tapping a unit while no group exists, or NEW). Font policy: 14 layout units, `FirstMatchHud.FontUnits(scale)` raises layout size below scale 1 so text is at least 14 CSS px. New fixtures: `terminal_hud`, `group_tap_near_friendly`, `font_px_policy`, `wood_deposit_reject` (Move to all six deposit cells, including wood (9,18), is rejected with the blocked notice and changes nothing).
- AI-066: `Assets/WebGLTemplates/AshIron/index.html` (fixed 100vw x 100dvh canvas, no footer, viewport-fit=cover, hidden fullscreen-button element kept for `check-web.mjs`); `FirstMatchWebBuild` selects `PROJECT:AshIron`. Fixture `web_template`. The HUD scale is min(w/420,h/740), so 420x740 and 412x915 are scaled, not cropped. Screenshots at both sizes were not captured (not done); the Playtester should capture a selected worker, a selected Footman and the reject toast.
- Fixtures: exit 0, 105 keys `=1` (100 + the 5 new). Milestones unchanged: `war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794`.
- Build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6405620`. `Web.wasm.gz` SHA-256 `5F6FB1A748C996849F243AB6BCD1205436D22418532C36A54BD9EEBFBB6E8051`; `Web.data.gz` `CE5F5B2999BEBEC853622BB0E16583B750E7301694DF6969AF255B0EE37926EC`. `check-web.mjs` on 4185: mobile PASS, desktop PASS. (A first build without the fullscreen-button element failed the smoke; fixed.)
- Next: game-playtester replay on 4185 (terminal taps, group tap near a Footman, 420x740 and 412x915 crop check) and on 4184 for the AI-065 lines.
