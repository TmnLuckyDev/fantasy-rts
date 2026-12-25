# AI-306 slice: tap a portrait to keep only that kind

## Checkpoint 2026-12-25

- **Status:** this slice is done on branch `c/ai-306-kind-tap` (base aabb1165). AI-306 stays open (target preview, replenish, group rally).
- **Player:** with a mixed selection, a tap on a portrait in the selection card keeps only that kind (from the current selection). The group buttons 1 to 4 save it as before. A press that slides off does nothing. It works with SELECT on. Selection is local; no rule or Quantum change.
- **Whole army back:** DESELECT, then SELECT ARMY (two taps). SELECT ARMY exists only on the card with nothing selected, and no button was added.
- **Layout (360x640):** the "Tap to move" line under the portraits is gone and each portrait takes the full height of the card (about 48 CSS px; the press area is the whole card height). Up to 4 kinds show with the "N units" total; 5 kinds drop the total; more show 4 kinds and a "+N" cell that turns the page and comes round again. A tap was chosen over drag paging: the cell already existed, it needs no new gesture, and it cannot be confused with a slide-off.
- **Dead units:** the kind is fixed at the press. If units die before the release the survivors of that kind are kept; if none survive, the selection stays.
- **Not done:** no portrait tap while paused (the usual "Paused" notice), while placing a building, or with the menu or a sheet open. The Codex draft in `.tmp/codex-ai-306-unity` was read; its popup chips add buttons and were not used.
- **Files:** `FirstMatchHudTidy.cs`, `FirstMatchRuntime.HudTidy.cs`, `FirstMatchRuntime.GroupButtons.cs`, `FirstMatchRuntime.HudTouch.cs`, `FirstMatchRuntime.cs`, `FirstMatchFixtureVerifier.HudTidy.cs`, `FirstMatchFixtureVerifier.cs`.
- **Fixture:** `RunOpeningEconomy` exit 0, `kind_tap=1 army_tiles=1`, pins 801 against .tmp/pins-current.txt, none added or removed (`unity/Logs/ai306-fix2.log`). The first run failed on a 320 px wide page (portrait narrower than a button); fixed. `uncalled.py` lists only the older `VerifyAi095UnknownKindFallback`.
- **Web:** `AI018_WEBGL_BUILD_SUCCEEDED` bytes=22454312, built from the source committed as d1b343ba (`unity/Logs/ai306-web.log`), SHA-256 `Web.wasm.unityweb` 14e2f0cebb1256f23ca0d154d8624dd50ac07086ad9ab4c12326469c07ad5ec0, `Web.data.unityweb` 7821d719df429b58be71969cc9296d26465e13d66a1e366f0fd84c440e669013. Not released.
- **Touch check:** Chromium touch emulation, 360x640 DPR 2, port 4293, staged saves. Scripts `.tmp-lab/ai451/kind.mjs` and `kind2.mjs`, pictures `kt-*.png` and `kt2-*.png` beside them (not committed). No page errors.
- **Not verified:** a physical phone, an online match, desktop mouse and native Android touch, 320 px wide pictures.
- **Exact next action:** the coordinator merges `c/ai-306-kind-tap` and decides whether getting the whole army back needs to be one tap (proposal: a second tap on the portrait of the narrowed card restores the previous selection).
