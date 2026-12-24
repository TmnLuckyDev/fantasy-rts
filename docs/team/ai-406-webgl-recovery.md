# AI-406 Recover from a lost WebGL context (with AI-104 Back closes the map)

Role: Game Coder. Date: 2026-12-23. Branch `c/ai-406-webgl-recovery`. Status: done, ready to merge.

## What the player gets

- When the browser takes the graphics away, an HTML message covers the canvas: "Graphics were lost" and one large RELOAD button (288 x 56 CSS px).
- With an unfinished saved match it says "Your match is saved. Press RELOAD, then RESUME." The reloaded lobby shows RESUME as the primary button (unchanged lobby).
- Without one it says "Press RELOAD to bring it back." In a room match it says "This online match cannot be resumed."
- A second loss within a minute also offers RELOAD WITH SIMPLE GRAPHICS (`?art=classic`, other query parameters kept). Not offered when already classic.
- AI-104: Back (Escape) with the MAP overview open closes the map and nothing else. Order: sheet, armed command, menu, map, build, worker queue, deselect.

## Decisions

- **Reload, never wait for a restored context.** Unity does not rebuild textures and shaders in a restored context. The page does not call `preventDefault()` on `webglcontextlost`, so the browser does not restore it and the message stays. The generated Unity framework and loader register no listener of their own (checked in the AI-411 build).
- **No automatic reload**, so there is no reload loop. The time of the last loss is kept in `sessionStorage`.
- **Saving.** Offline the match is saved every 20 ticks (once a second) and after each order. `OnApplicationPause` also saves. On loss the page sends `GraphicsLost`: the runtime saves once more, stops its clock for good and reports which message applies (`FirstMatchRecovery.jslib`). No `visibilitychange` or `pagehide` save was added: the loss-time save works after the context is gone, and at most one second is otherwise at stake.

## Files

- `unity/Assets/WebGLTemplates/AshIron/index.html` (the published page is this template with the four file names filled in; the AI-411 build output matched it line for line)
- `unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.Recovery.cs`, `FirstMatchRecovery.jslib` (new)
- `unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs` (two lines: Update early return, EscapeKey)
- `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.Recovery.cs` (new; keys `back_map=1 webgl_recovery=1`)

## Evidence

### Fixture (merged tree with AI-405, `unity/Logs/fixture-merged.log`)

- `AI004_OPENING_FIXTURES_SUCCEEDED` present, with `back_map=1 webgl_recovery=1`.
- Pins against `.tmp/pins-current.txt` (20:22, includes AI-399): 689 lines each, one line differs, `AI302B_ATLAS_LOADED kind=dwarf_hall atlas=640x888` in the baseline against `640x780` here. That is AI-399, which reached main after this branch's last merge. None of the differences come from this card. AI-399 and this branch change no common file.

### Web build and browser

Build at 45223293 (`AI018_WEBGL_BUILD_SUCCEEDED bytes=18797163`), `Web.wasm.unityweb` SHA-256 `de9004a06b38e024b230e68a9f75b850b1deb6e2e9cdbf13861ad4c03dbeaf90`, `Web.data.unityweb` `08605e2594c9ff1306e06fe50659f0c6bee79699b84f34075cfd424d695ffdab`. The template changed after that build (commit 59fbcef0); `index.html` was regenerated from the template by filling in the four file names (C# unchanged since the build). Before the change the built `index.html` matched the template exactly.

Served on 4271, headless Chromium (D3D11), Pixel 7 emulation with touch, `WEBGL_lose_context.loseContext()`, state read from IndexedDB. Drivers and screenshots (uncommitted): `.tmp/ai-406-tpl/` (`loss.mjs`, `map.mjs`, `shots-new/`).

| Case | Result |
| --- | --- |
| Normal start | No message, match runs, no console errors |
| Loss in the menu | kind 0, reload returns to the lobby |
| Loss early in a match (412 and 320 wide) | Saved at tick 73 (not a 20-tick autosave, so the save after the loss reached storage); unchanged for 4 s and identical after reload; RESUME continues it |
| Loss during a fight | Saved at tick 2148; identical after reload; RESUME continues it (units then die in the ongoing fight) |
| Twice within a minute | Second message offers simple graphics; the URL gets `?art=classic`, the save is identical and RESUME works; a third loss there offers only RELOAD |
| AI-104 | With 6 units selected and the map open, Escape closes the map and keeps the selection |

### Found and fixed during the check

The page sent `GraphicsLost` to `Ash & Iron First Match`. In the real scene the runtime sits on `First Match Runtime Entry`, so the message never arrived: no loss-time save and the generic text. The page now tries the scene object first, and the fixture checks that name against the scene file. The same wrong name is in `unity/scripts/capture-measurement.mjs` (`MeasureCommand`); not changed here.

Also: the message sat at the bottom of the screen when only RELOAD was shown; it is now centred.

## Not verified

- A real phone, and a context loss caused by low memory. The extension takes the context away cleanly while memory is free.
- iOS Safari.
- The room-match text in a browser (the pure rule that selects it is in the fixture).
- Android Back in the native app (Escape was sent from a keyboard). In the Web page the phone's Back button is browser navigation and is not affected.

## Weak points

- If the tab itself is killed for memory, no event fires; the player gets the browser's reload and the lobby with RESUME, at most one second behind.
- With Unity's main loop stopped or crashed before the event, the game cannot answer and the message makes no promise about the save.

## Next action

Merge `c/ai-406-webgl-recovery` into main, then have the playtester force one loss on a physical phone on the next release build.
