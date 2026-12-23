# AI-270: online match menu and identity

Branch `c/ai-270-online-menu` (worktree `.tmp/ai-270`), not pushed. Includes `origin/main` up to AI-405 and AI-397 (tested at `1c5bfaa7`); not AI-399.

## Checkpoint 2026-12-23

**Status: In Progress.** Code complete and fixtures green. World parity, skirmish goldens, the Web build with screenshots and the two-client run have not been run.

## What the player gets online

- **MENU** opens a panel over the running match: title, match time, "The match keeps running.", RESUME and SURRENDER. No SAVE, NEW or PAUSE. Nothing pauses the session.
- **SURRENDER** asks once ("You lose the match. This cannot be undone."). YES, SURRENDER takes the top slot and KEEP PLAYING takes the slot SURRENDER had, so a double tap keeps playing.
- **Opponent line** under the top bar: a swatch in the opponent's seat colour (as drawn on your own screen), their race and the clock. The room has no player names, so none are shown. No accounts, nothing collected.
- **Result screen** says why: "The <Hall> has fallen." / "Your <Hall> has fallen." / "Your opponent surrendered." / "You surrendered." / "Both players surrendered." / "Your opponent left the match." / "Connection lost. The match has no result." (headline NO RESULT).
- Online results have one BACK TO MENU button. PLAY AGAIN (it started a computer match) and the statistics table (the session does not count statistics, so it showed zeros) are gone from online results.
- A room never uses First Land: with First Land chosen in the menu, the room uses Ashford Classic and the online screen says so.

Offline is unchanged.

## Rules

- New command `Surrender` (`MatchCommandKind` / `SimKind` 21, no unit ids). The command only sets a bit per seat; the step that follows decides. A seat is out if it surrendered or has no headquarters; both out is a draw, so command order inside one tick does not matter.
- Reason is `surrender` when a seat with a standing headquarters is out, else `headquarters`. So a surrender on the tick your own Hall falls changes nothing; a surrender on the tick the enemy Hall falls makes it a draw.
- New Frame global `WSurrender`. New `MatchState.surrendered` is `[NonSerialized]` (saves unchanged; offline never issues it) and hashed only when non-zero.
- The match result is now read from the **verified** frame, not the predicted one, so a predicted surrender or Hall fall that the server does not confirm is never shown.

## Also fixed

- A player whose own connection dropped would have seen "opponent left" and a victory (the room looks empty from their side). The driver now checks its own connection first and reports `connection_lost`. This is not from AI-275; it was found while reading the driver.

## AI-275 (f42b8198)

Not merged. Its HUD rework moved the top bar and used fixed blue/red seat colours that no longer match the race colours (AI-319). Only the idea (opponent race plus clock) was reused, as a line that does not change any HUD geometry.

## Evidence

- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` on `1c5bfaa7` (run finished 20:10, `unity/Logs/ai270-fix.log`): `AI004_OPENING_FIXTURES_SUCCEEDED` with `online_menu=1`, `online_lobby=1`, `online_fog=1`, no compile errors. The only later change is this report.
- Pins: 689 lines, **0 differences** from `.tmp/pins-current.txt.bak-ai399` (the baseline before AI-399). Against today's `.tmp/pins-current.txt` there is one line, `AI302B_ATLAS_LOADED kind=dwarf_hall` atlas 640x780 here and 640x888 there: AI-399's new art, which this branch does not contain. AI-270 changes no pin.
- `online_menu` covers: the four surrender scripts give the same outcome, reason and tick offline and in the Quantum world, seen from both seats; a real Runtime on an emulated room (both seats) where the opponent plays on under the open menu, PAUSE does nothing, the double tap keeps playing and YES ends the match through the real command sink; opponent left and connection lost; First Land not offered; menu geometry at four screen sizes.
- Oracle runner (dotnet) on the new scripts: `-surrender` Victory/surrender tick 21; `-surrender-both` Draw/surrender tick 21; `-surrender-hall-winner` Draw/surrender tick 242; `-surrender-hall-loser` Victory/headquarters tick 242.

## Developer showcase

`?backend=quantum&olshow=menu` shows the online menu over a local Quantum session (PLAY from the start menu); `olshow=won|left|lost|hall` ends it after 2 s with that reason. It does nothing in a real room. Used by `unity/scripts/shot-ai270.mjs`.

## Two-client run (for the coordinator; not run, needs the game servers)

Run after this branch is merged and deployed (or against a local build that serves `photon-config.json`). Git Bash, from a checkout that contains the script, inside the project folder so `playwright` resolves:

```
cd "/c/projects/Ash and Iron/.tmp/ai-270"
node unity/scripts/two-clients-ai270.mjs https://ash-and-iron-unity.onrender.com/ surrender
node unity/scripts/two-clients-ai270.mjs https://ash-and-iron-unity.onrender.com/ both
node unity/scripts/two-clients-ai270.mjs https://ash-and-iron-unity.onrender.com/ leave
node unity/scripts/two-clients-ai270.mjs https://ash-and-iron-unity.onrender.com/ offline
node unity/scripts/two-clients-ai270.mjs https://ash-and-iron-unity.onrender.com/ fog
```

With no scenario argument it runs all five. A deployed build without AI-270 fails at the `AI270_MENU_UI` wait.

Output in `.tmp/ai-270-live/`: `<scenario>-summary.json` (`ok`, ticks, checksums, console errors) and screenshots. `fog` is the AI-251 check (scouting, hidden units, minimap) and is judged by eye. `offline` depends on Chromium cutting the open socket; if it does not, turn the network off by hand on one of two real devices. The script reads no AppId.

## Not verified

- **World parity** (`world-parity.ps1`, expected `WORLD_PARITY_OK scripts=38`: the 34 old plus 4 surrender scripts). Not run.
- **Skirmish goldens.** `WSurrender` adds 4 bytes to the Quantum frame, so the six `QuantumSim/Parity/skirmish-*.golden` checksum files are expected to fail until rewritten. Write and verify them with `WorldSkirmishTest.Run -skirmishPhase golden -writeGolden 1`, then once without `-writeGolden`. This needs doing before merge.
- **Web build and phone screenshots.** Not built, so the menu, confirmation, opponent line and result texts have never been seen rendered. Build with `FirstMatchWebBuild.BuildWeb` through `.tmp/unity-run.sh`, then `node unity/scripts/serve-web.mjs 4260` and `node unity/scripts/shot-ai270.mjs http://127.0.0.1:4260/` (never run; its syntax is checked).
- Two real clients (including AI-251 fog), a physical device, touch.

Exact commands for the first two, from `.tmp/ai-270` in Git Bash:

```
powershell -File unity/QuantumSim/Tools/world-parity.ps1
bash "/c/projects/Ash and Iron/.tmp/unity-run.sh" "$PWD/unity" Logs/ai270-golden-write.log -executeMethod AshAndIron.QuantumSpike.Editor.WorldSkirmishTest.Run -skirmishPhase golden -writeGolden 1
bash "/c/projects/Ash and Iron/.tmp/unity-run.sh" "$PWD/unity" Logs/ai270-golden.log -executeMethod AshAndIron.QuantumSpike.Editor.WorldSkirmishTest.Run -skirmishPhase golden
```

`world-parity.ps1` starts Unity itself: wait until fewer than two main Unity processes run.

## Weak points

- "Connection lost" depends on Photon noticing the drop (several seconds); the screen stays on the running match until then.
- A surrender shows its result only after the server confirms it; the menu says "Surrendering..." meanwhile.
- The opponent line is drawn over the map and does not block taps.
- An online result has no statistics until the session counts them.

## Exact next action

Run world parity and rewrite and verify the six goldens on this branch (commands above), then merge; after that the Web build, screenshots and the two-client run.
