# AI-270: online match menu and identity

Branch `c/ai-270-online-menu` (worktree `.tmp/ai-270`), not pushed. Includes the local `ai-004-first-unity-match` up to AI-399.

## Checkpoint 2026-12-24

**Status: code and local gates done; ready for merge.** Open: the two-client run (coordinator, after release) and the private ID check on the build.

Tested commit `e71e0f3f` (includes `ai-004-first-unity-match` up to `68b13601`, with AI-408, AI-419, AI-396, AI-426 and AI-400d). The branch has since gained AI-424, AI-423 and AI-414; a trial merge (aborted) conflicts only on the `autoKeys` line of `FirstMatchFixtureVerifier.cs`. That merge has not been built or tested.

- World parity: 38 of 38 `PARITY_EQUAL` on `4bf77f51` (run by the coordinator on this worktree's outputs). Later merges changed no rule file under `Assets/QuantumSim/Simulation`.
- Skirmish goldens: all six rewritten (`unity/Logs/ai270-golden-write.log`, `AI248A_SKIRMISH_OK checks=4200`) and verified without `-writeGolden` (`ai270-golden.log`, `AI248A_GOLDEN scripts=6 runs=2 flushed=1 checksumsEqual=1`, `checks=4206`).
- Strict fixture (`unity/Logs/ai270-fix3.log`): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `online_menu=1 online_lobby=1 online_fog=1 goal_419=1 seat_fairness=1 soft_fog=1`, no compile errors.
- Pins: 732 lines, **no differences** from `.tmp/pins-current.txt` (`ms=` masked).
- Web build (`unity/Logs/ai270-web3.log`): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22180978`, in `.tmp/ai-270/unity/Builds/Web`; gzip intact. SHA-256 `Web.wasm.unityweb` `5bf07fa2d35b6d28c1d981e53dd430fd0a07909a7a876119046712fdcae11aee`, `Web.data.unityweb` `bec401b9a2c936dfb108ac59f46761bf881b18e04f9c3a2fd0061bdf0d7c145b`.
- Screenshots (`shot-ai270.mjs`, `AI270_SHOTS failed=0`, 412x915 and 360x640): the opponent line and the AI-419 goal line stack without overlap; menu, confirmation and result texts are readable.
- **Private ID check: not run.** `.tmp/coordinator/buildcheck.sh` reads the ID from a file under `C:\projects\_sdk\`, which this agent must not open. Run `bash "/c/projects/Ash and Iron/.tmp/coordinator/buildcheck.sh" ai-270` (expected 0 hits).
- Seen, not from this card: at 360x640 the two-line start hint under the top bar is slightly cut at the bottom. `FirstMatchRuntime.Recovery.cs` still treats any `IRoomSession` as a room match, which includes the `?backend=quantum` developer session.

The sections below describe the card; where they say something has not been run, this checkpoint replaces it.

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

- Two real clients (including AI-251 fog), a physical device, touch.
- The merge with AI-424, AI-423 and AI-414.

## Weak points

- "Connection lost" depends on Photon noticing the drop (several seconds); the screen stays on the running match until then.
- A surrender shows its result only after the server confirms it; the menu says "Surrendering..." meanwhile.
- The opponent line is drawn over the map and does not block taps.
- An online result has no statistics until the session counts them.
- The online result card is short and sits at the top of the screen with the menu art below it.

## Exact next action

Coordinator: merge `c/ai-270-online-menu` (keep both sides of the `autoKeys` line), run the fixture on the merged tree, build and release with the private ID check, then run the two-client script.
