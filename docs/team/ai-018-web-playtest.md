# AI-018: Browser playtest

**Owner** Game Playtester

**Status** Local browser gameplay and save/reopen verified. Terminal state persistence follow-up and remote host verification remain open.

## Scope and evidence boundary

This report covers the Unity `FirstMatch` WebGL/WebAssembly build only. Existing Chromium/WebKit results in AI-005 are Phaser reference evidence and do not satisfy AI-018. No Unity runtime or game files were changed by this playtest owner.

## Preflight

- Repository: `C:\projects\Ash and Iron`; Unity project: `unity/`.
- Scene enabled in `unity/ProjectSettings/EditorBuildSettings.asset`: `Assets/Scenes/FirstMatch.unity`.
- Runtime currently saves through `Application.persistentDataPath` (`FirstMatchRuntime.cs`); browser persistence and reload behavior must be verified in the served build.
- Existing verified Android artifact is from the Unity 6000.6.5f1 line, but Android evidence is not browser evidence.
- No WebGL/WebAssembly output or local server URL was present at preflight. Therefore no claim is made for startup, controls, save/reload, WebAssembly MIME/headers, or HQ victory.

## First served-build evidence (2026-12-01)

Tested `http://127.0.0.1:4174/` in desktop Chromium and Pixel 7 emulation. Both loaded one canvas and `Build/Web.wasm.gz` with HTTP 200, `application/wasm`, and gzip encoding, but remained on the Unity loader after 45 seconds. Mobile additionally logged `MeshCollider` missing and a null shader exception. Desktop logged only GPU ReadPixels warnings. No gameplay claim is made; mouse/touch and reload were not reached. Screenshots and JSON are in ignored `unity/Logs/ai018-web/`.

## Collider-fixed retest

Desktop and Pixel 7 emulation reached the match in under 8 seconds with no page errors, failed requests, or collider errors; only WebGL `ReadPixels` performance warnings and Unity's persistent-data-path deprecation warning remained. A desktop mouse click sequence reached the HUD and saved. IndexedDB reported `/idbfs` and `UnityCache`; after same-origin reload the game displayed **“Saved match ready. Tap Resume.”**, proving the save/reload checkpoint path. Screenshots: `unity/Logs/ai018-web-final/desktop-order-save.png` and `desktop-reload-resume.png`. World selection/order and HQ victory were not conclusively measured in this bounded run; the save state used a previously persisted match with “War Barracks complete.”

Final mobile touch smoke: Pixel 7 emulation canvas was `412x839`; real touchscreen taps and a drag/pan gesture completed with zero console errors. Screenshot: `unity/Logs/ai018-web-final/mobile-touch.png`. This confirms touch delivery and clean startup, but not a specific worker order or combat result.

## Storage recovery probe

The Playtester confirmed `/idbfs` and the `FILE_DATA` store in a disposable Playwright context. The coordinator then created two real save generations in a fresh context and changed their serialized revisions from 1 to 0 without changing record lengths. On reload both invalid generations remained unchanged. Clicking **NEW** created a valid save and retained the archived bad generations. Evidence is in `invalid-save-recovery.png`. Browser storage permission failures were outside this test.

## Corrected-artifact retest

The player eventually reached the match (about 15 seconds). Desktop screenshot `desktop-final.png` shows portrait map, Human units, HUD resources and GOLD/WOOD/STONE/MOVE/ATTACK/BARRACKS/FARM/TRAIN FOOTMAN/PAUSE/SAVE/NEW controls. A real mouse click on SAVE completed without navigation. Reload returned to the match, but `localStorage` was empty (Unity IDBFS persistence is not exposed there); save continuity is not yet proven. The run logged approximately 213 repeated `BoxCollider`/`SphereCollider`/`CapsuleCollider` missing-component errors, so world raycast selection/orders cannot be credited. Pixel 7 likewise logged collider errors. No HQ outcome was attempted because world input is blocked.

## Local test matrix

The local server listens at `http://127.0.0.1:4174/`. Startup evidence includes HTTP responses, WebAssembly loading, JavaScript and Unity console output, and a screenshot. Gameplay used real desktop mouse input and inspected saved matches from an isolated Chromium profile.

| Case | Check | Result |
|---|---|---|
| D-01 | Desktop Chromium launches the match with clean runtime startup | Passed on the final input build. The startup harness waits for the Unity instance and checks console errors and WASM. |
| D-02 | Mouse selects workers and troops, issues commands and pans across the battlefield | Passed. Saved state showed the accepted worker gathering order and attacks on the guard and enemy HQ. |
| D-03 | Gather, build and recruit | Passed. Resources reached 75 gold, 90 wood, 45 stone. A completed Barracks and a third Footman appeared in the save. |
| D-04 | Destroy the enemy HQ and verify the outcome | A mouse run showed **Victory · HQ destroyed**. At that point the stored state still had an empty outcome at tick 2160. Fix `e553d79` saves on the terminal tick and passed the Unity build and save fixtures. The subsequent browser runs did not reach victory. See `desktop-real-blocker.png` for the first run. |
| D-05 | Save, reload on the same origin and recover match progress | Passed for a progressed match with a completed Barracks and third Footman. Two invalid generations were preserved and explicit recovery created a fresh save. |
| M-01 | Portrait startup and emulated touch | Passed in the Pixel 7 Chromium profile for startup, taps and drag/pan. Physical device and pinch checks remain pending. |
| M-02 | Mobile reload/save and orientation changes | Pending physical device or additional emulation. |
| H-01 | WebAssembly MIME and compression headers, remote HTTPS | Local WASM was served as `application/wasm` with gzip encoding. Remote host and HTTPS remain pending. |

## Current checkpoint

- **Assignment/status** AI-018 In Progress. Local browser match verified through combat with keyboard-independent mouse controls.
- **Evidence** Build `cf9ee3f`. Startup reports under `unity/Logs/ai018-web-script/`. Gameplay and reload screenshots under `unity/Logs/ai018-web-final/`.
- **Remaining work** Verify terminal save, confirm the hosting target, and test on a physical Android browser.
- **Exact next action** Repeat the HQ-victory run on the terminal checkpoint fix. Confirm the outcome is stored and visible after a same-origin reload.
