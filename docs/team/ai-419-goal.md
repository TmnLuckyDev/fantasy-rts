# AI-419: state the goal and the direction

Date: 2026-12-23. Branch `c/ai-419-goal` (from `ai-004-first-unity-match` `3442b9a4`), not pushed. Presentation only; no simulation change. Physical phone: unverified.

## What changed

1. **Goal line and arrow.** At match start a line under the top bar says "Destroy the Great Hall" (the opponent race's headquarters; "Destroy the enemy Town Hall" in a mirror match), with two pale chevrons on the screen edge toward it. Both fade after 7 s or at the first order given through the order sink, and come back once for a match loaded from a save. The 7 s do not run under a pause, the menu, a sheet or the large map. HOW TO PLAY has the line "Goal: destroy the enemy headquarters."
2. **Enemy headquarters bar.** While our units damage the enemy headquarters its name and HP bar show in the same slot, until 4 s (80 ticks) after the last hit. HP is read only while the seat sees the headquarters (`TeamSees`); out of sight hides it at once, and a loss that happened out of sight is not counted as a hit. Offline and online use the same code.
3. **Direction.** The arrow points at the same cell as the red enemy square the minimaps have drawn since AI-376 (`FirstMatchGoal.EnemyStart`, now shared by both). That square is drawn from the start on every map, under the fog, and online from either seat, so no map needed the arrow removed.
4. **Attack mark.** A pulsing hollow yellow ring on both minimaps instead of the red square.

The goal arrow is hidden while the headquarters is on screen and while the "Base under attack!" alert is live. The slot is left of the big minimap and, online, one line lower to leave room for the AI-270 opponent line. Nothing new takes a tap; nothing was added to the top bar.

## Changed files

- `unity/Assets/AshAndIron/Runtime/`: new `FirstMatchGoal.cs`, `FirstMatchRuntime.Goal.cs`; `FirstMatchRuntime.cs` (sink wrapper, two calls), `FirstMatchRuntime.Awareness.cs` (shared enemy start, ring mark), `FirstMatchCombatHud.cs` (`Raster` public), `FirstMatchSetupScreen.cs` (HOW TO PLAY line).
- `unity/Assets/AshAndIron/Editor/`: new `FirstMatchFixtureVerifier.Goal.cs`; `FirstMatchFixtureVerifier.cs` (call).

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy` on `13fb9fa1`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with all earlier keys and the new `goal_419=1`.
- Pins: 689 against 689 in `.tmp/pins-current.txt`, 0 changed (atlas `ms=` masked).
- Web: `FirstMatchWebBuild.BuildWeb` on `13fb9fa1` (`AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18795378`). SHA-256 `Web.wasm.unityweb` `61fefa83b9a088c3b4b72cfc43a3dd878b13bd80581ea53cb6814ab1d38b4551`, `Web.data.unityweb` `415f4c2e69da35cd0ed1ea39c8c34f6a4ce9c685e032c6a3ee495410a8d54c29`. Served on 4281 (server stopped).
- After the run `ai-004-first-unity-match` (`10e74f7d`) had gained only `backlog.md` and `checkpoint.md`; merged, no code change, not rerun.
- Screenshots in `.tmp/ai-419-shots/` (headless Chromium, emulated touch, DPR 2, Human against Orc, Normal, Ashford Classic), 360x640 and 412x915 each: `-1-start` (goal line and arrow), `-2-start-faded`, `-3-resumed` (goal back), `-4-attack-away` (attack alert, goal arrow gone, ring on both minimaps), `-6-hitting` (enemy headquarters bar); `360-howto.png`.
- The attack and hitting scenes were staged by moving units in the saved match and tapping RESUME (`shots.mjs`); they are not played-through matches.

## Not verified and weak

- Not looked at in a picture: an online match (the slot's extra line and a guest's arrow are covered only by the fixture's layout and both-seats checks), First Land, mirror match, a physical phone.
- The goal line and the bar take no taps, so a tap on them goes to the map under them.
- When the headquarters bar shows, other code's messages are unaffected, but the slot covers a strip of the land left of the minimap.
- After the AI-270 merge, check that its opponent line and this slot do not overlap in an online match.

## Exact next action

game-playtester: replay the three scenes on a phone, with one online match to check the slot below the opponent line.
