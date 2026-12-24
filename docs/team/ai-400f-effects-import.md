# AI-400f with AI-045: painted effects and visible abilities in Unity

Branch `c/ai-400f-effects-import`, worktree `.tmp/ai-400f`, base `c5a1b236`. Status: **In Progress** (imported and compiling; full fixture, Web build and screenshots not done).

## Checkpoint 2026-12-24 (computer turned off)

Done and committed:
- Atlas in `unity/Assets/AshAndIron/Art/Wave2/Fx/Resources/`, provenance row A2-0413, `ai-400e-effects.md`.
- Code changes 1 to 6: `FirstMatchFxArt.cs` (loader, projectile and impact mapping), painted paths in `FirstMatchCombatFx.cs`, corpses, carried loads. Painted projectiles are drawn only over cells the player sees; painted bursts and muzzle puffs only for seen units. `?art=classic` takes the old paths.
- AI-045 (separate commit): `FirstMatchCombatFx.Abilities.cs`: ring, marks, heal, raise, chill, magic bursts, War Cry, Arrow Storm.
- Painted buildings burn only at 35 % HP or less (1 small flame), 2 flames at 20 %; no fire puffs.
- Towers of all races throw stones at 1.5x (no painted tower shows archers on top). Not yet judged on screenshots.
- Melee spark at 0.8; `?fxspark=100` shows 1.0 for comparison. Not yet judged.
- Developer captures `?fxshow=1..4` (`FirstMatchFxShowcase.cs`, development builds only).

Evidence:
- `RunFxArt`: `AI400F_FX_ART_SUCCEEDED painted_fx=1 painted_fx_abilities=1`.
- `FXCOST classic us_per_tick=520 ... painted us_per_tick=292` (40 archers against 40 grunts, pool 128 both; editor batch mode).
- Full fixture `RunOpeningEconomy` at `f40fa2db`: `AI004_OPENING_FIXTURES_SUCCEEDED` with `painted_fx=1 painted_fx_abilities=1` (log `unity/Logs/full.log`). Pins: 0 changed, 689 of 689 equal to `.tmp/pins-current.txt.bak-ai416` (the pins of this base). Against today's `pins-current.txt` 43 lines differ because it includes AI-416 and later, which this base lacks. Simulation files are unchanged.

Not done or weak:
- No Web build, no screenshots: nothing has been seen in the game. A Web build had started from the queued command and was stopped by process id before the computer was turned off.
- Online matches copy no missiles into the view (older behaviour), so no projectiles are drawn there; abilities are read from the copied timers but are not tested online.
- `?art=classic` still draws arrows from shooters in the fog, as before.
- `c/ai-400d-import` (which has merged `ai-004-first-unity-match`) conflicts with this branch: the fixture's `autoKeys` line (keep both, add `VerifyFxArt(autoKeys)`), the `Track` fields in `FirstMatchCombatFx.cs` (`raising` and `painted`) and the provenance table.

Exact next action: make the development Web build (`ASH_DEV_BUILD=1 bash .tmp/unity-run.sh <worktree>/unity Logs/web.log -executeMethod FirstMatchWebBuild.BuildWeb`), serve `unity/Builds/Web`, run `node .tmp/ai-400f-shots.mjs <url> <out>` and look at the bursts.
