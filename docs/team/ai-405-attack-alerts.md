# AI-405: one attack alert, and short messages that say one thing

Date: 2026-12-23. Status: implemented, fixtures green, Web build and emulated-phone screenshots done. Presentation and input only; no simulation change. Branch `c/ai-405-attack-alerts` (from `d5179faf`), not pushed. Physical phone: unverified.

## What changed, per point

1. **One attack alert.** The edge arrow now carries the words ("Base under attack!") and the whole of it takes the tap. The TAP TO VIEW button and the red frames round both minimaps are gone; the top line no longer turns into a banner. The mark is a red square with a white edge on each minimap (the big one had none). Nothing at all, banner or mark, while the hit is on screen. LAST ATTACK is not shown beside a live alert. Where the arrow cannot be drawn (a sheet, a pause, the large map), the top line is the one tappable alert, so an attack is not silent there.
2. **Late tap.** A tap in the alert's area within 0.7 s of its last drawn frame is dropped.
3. **Mixed messages** are two short lines, neutral above red: "Barracks x2 placed" / "Need 90 wood and 15 stone.", "3 of 5 Footmen queued" / "Not enough gold", and the same for a partly full Transport.
4. **Zoom button** names the current level.
5. **One copy of a message.** The label at the ghost comes first, then the toast, then the top line.
6. **Hall ring** (painted art) goes round the base, under the picture; its front arc shows below. Applies to every painted building, since they share the path.

Wall instructions, wall CONFIRM and worker behaviour are unchanged. No new HUD element.

## Follow-up: the wave warning is removed

The coordinator confirmed that "Enemy force approaching from the ..." (AI-373) goes against the user decision of 2026-12-15. `FirstMatchWaveNotice.cs` and its call in `Tick` are deleted; `VerifyNoWaveWarning` checks that a leaving wave says nothing and that the alert still appears on a hit. A search of the player-facing strings in Runtime, Simulation, View and Shared found no other text that announces an attack before it happens. One pin changes: `AI373_HOME_GUARD` loses its ` direction=east` tail, which described the removed notice. No new Web build; the screenshots above still show the old line in `10-attack-offscreen.png`.

## Changed files

- `unity/Assets/AshAndIron/Runtime/`: `FirstMatchCombatHud.cs`, `FirstMatchRuntime.CombatHud.cs`, `FirstMatchRuntime.Awareness.cs`, `FirstMatchRuntime.cs`, `FirstMatchRuntime.TrainingHud.cs`, `FirstMatchHud.cs`, `FirstMatchAttackAlert.cs`, `AshAndIronPresentation.cs` (building ring only; no unit drawing).
- `unity/Assets/AshAndIron/Editor/`: new `FirstMatchFixtureVerifier.AlertTexts.cs` (+ meta); `FirstMatchFixtureVerifier.cs` and `.BaseAlert.cs` (source-text checks follow the new wiring).

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with all earlier keys and the new `alerts_405=1`.
- Pins: 689 against 689 in `.tmp/pins-current.txt`, none missing or extra (atlas `ms=` masked).
- Web: `FirstMatchWebBuild.BuildWeb` on `cdaff092` (`AI018_WEBGL_BUILD_SUCCEEDED`; `Web.wasm.unityweb` SHA-256 `830e20803bdbcced1af94224bec1ee7a359b8194825bec3b57a087af42b10301`, `Web.data.unityweb` `9c080c5a6020f75dcdaf4f6ce9aea5e76ccc87c23d21905a473d9ec7bea74a07`); emulated phone 412x915, DPR 2, touch, Normal, Ashford Classic, served on 4265.
- Screenshots in `.tmp/ai-405-shots/`: `01-start.png` (zoom), `02-hall-selected.png` and `ring-final.png` (ring), `06-refused-unexplored.png`, `08-mixed.png`, `10-attack-offscreen.png`, `11-attack-onscreen.png`. `02`, `06` to `11` are from the build of `e8450118`; `cdaff092` only lowers the building ring, checked in `ring-final.png`.

## Still weak or left alone

- With the Build sheet open and nothing picked, the sheet's hint and the top line say the same sentence (existing, noted by AI-395).
- The ghost label near the top of the screen covers the big minimap (existing).
- Unit selection rings are unchanged.
- The late-tap grace and the alert's size need a real thumb.

## Exact next action

game-playtester: replay an off-screen attack on a phone build of this branch, including a tap on the alert just as it disappears.
