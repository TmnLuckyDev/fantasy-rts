# AI-270: online match menu and identity

Branch `c/ai-270-online-menu` (worktree `.tmp/ai-270`), not pushed. Includes the local `ai-004-first-unity-match` up to AI-399.

## Checkpoint 2026-12-23

**Status: In Progress.** Code complete, fixtures green, Web build made and screenshots checked at 412x915 and 360x640. World parity, skirmish goldens and the two-client run have not been run; parity and goldens wait until AI-408 is in main (coordinator), so the goldens are rewritten once.

The screenshots found one bug, fixed in `f72f4e5d`: the local Quantum session (`?backend=quantum`, developer path only) is also an `IRoomSession`, so it was treated as an online match, and the `olshow=won|left|lost|hall` showcase never ran. Only a session adopted from the lobby is online now. The normal offline game (oracle) was never affected.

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

- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` on the `f72f4e5d` tree (`unity/Logs/ai270-fix2.log`, 21:23): `AI004_OPENING_FIXTURES_SUCCEEDED` with `online_menu=1`, `online_lobby=1`, `online_fog=1`, no compile errors.
- Pins: 689 lines, no differences from `.tmp/pins-current.txt` (`ms=` values masked).
- Web build on `f72f4e5d` (`unity/Logs/ai270-web2.log`): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18796301`. SHA-256: `Web.wasm.unityweb` `557c2bc04d9cc2a35207ca9ab7e8d25c644c91d174bf02ef4df7637f64445da6`, `Web.data.unityweb` `b5351cab4d0ea46064dce1a170c38a8b97e7bad45ceebdf7d2134bb8aebcf1f9`.
- Screenshots (`node unity/scripts/shot-ai270.mjs http://127.0.0.1:4260/`, `AI270_SHOTS failed=0`, headless Chromium, mouse clicks): `.tmp/ai-270-shots/412x915/` and `360x640/`. All looked at: opponent line, menu, menu 5 s later (clock 00:07 to 00:12), confirmation, and the results "You surrendered.", "Your opponent surrendered.", "Your opponent left the match.", "Connection lost. The match has no result." and "The Great Hall has fallen.". Nothing clipped or overlapping. The loser's "Your <Hall> has fallen." is checked in the fixture only.
- `online_menu` covers: the four surrender scripts give the same outcome, reason and tick offline and in the Quantum world, seen from both seats; a real Runtime on an emulated room (both seats) where the opponent plays on under the open menu, PAUSE does nothing, the double tap keeps playing and YES ends the match through the real command sink; opponent left and connection lost; First Land not offered; menu geometry at four screen sizes.
- Oracle runner (dotnet) on the new scripts: `-surrender` Victory/surrender tick 21; `-surrender-both` Draw/surrender tick 21; `-surrender-hall-winner` Draw/surrender tick 242; `-surrender-hall-loser` Victory/headquarters tick 242.

## Developer showcase

`?backend=quantum&olshow=menu` shows the online menu over a local Quantum session (PLAY from the start menu); `olshow=won|left|lost|hall` ends it after 2 s with that reason (the result is forced in the showcase, not produced by the rules). It does nothing in a real room. Used by `unity/scripts/shot-ai270.mjs`.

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

- **World parity** (`world-parity.ps1`, expected `WORLD_PARITY_OK scripts=38` (34 old plus 4 surrender scripts), more if AI-408 adds scripts). Not run.
- **Skirmish goldens.** `WSurrender` adds 4 bytes to the Quantum frame, so the six `QuantumSim/Parity/skirmish-*.golden` checksum files are expected to fail until rewritten. Write and verify them with `WorldSkirmishTest.Run -skirmishPhase golden -writeGolden 1`, then once without `-writeGolden`. This needs doing before merge.
- Two real clients (including AI-251 fog), a physical device, touch.

Exact commands for both, from `.tmp/ai-270` in Git Bash:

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
- The online result card is short and sits at the top of the screen with the menu art below it.

## Exact next action

When AI-408 is in main: merge it, run world parity and rewrite and verify the six goldens on this branch (commands above), then merge; after that the two-client run.
