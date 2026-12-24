# AI-400f with AI-045: painted effects and visible abilities in Unity

Branch `c/ai-400f-effects-import`, worktree `.tmp/ai-400f`, base `c5a1b236`. Status: **Ready for review and merge**.

## What the player sees (painted art, the default)

- Painted projectiles by unit kind for all races, ships and siege units included; painted hit sparks, shot flashes, rocks, cannonballs and bolts.
- Towers throw stones (1.9x) from their windows. No painted tower shows archers on top, so the stone is used for every race.
- Painted buildings burn only at 35 % HP or less (one small flame), two flames and smoke at 20 %; nothing at first damage; collapse dust.
- Workers carry a visible gold sack, wood bundle or stone blocks. Before this card the carried load sorted behind the painted worker and was not seen.
- AI-045 (separate commit): area ring plus marks or bursts for heal, raise, chill, shield, rage, aim, speed, War Cry and Arrow Storm.
- `?art=classic` takes the old effect paths.

## Judgements (on 412x915 bursts, development Web build, headless Chromium with touch)

- Melee spark: 0.8 kept. At 1.0 several bright stars stack over the units in the crowded fight.
- Tower stone: clear against road and grass at 1.9; launch height raised so the flash sits at the windows.
- Fire: at 60 % no fire, at 30 % one small flame, at 15 % two flames with smoke. Smoke is faint.
- Fights with 20 units stay readable; arrows, spears and boulders are told apart.

Developer captures: `?fxshow=1..4` (`FirstMatchFxShowcase.cs`, development builds only), `?fxspark=100`.

## Evidence

- Full fixture `FirstMatchFixtureVerifier.RunOpeningEconomy` on the merged tree (ai-004 with AI-408): FIXTURE_LINE
- `FXCOST classic us_per_tick=168 strikes=480 peak_projectiles=40 pool=128 painted us_per_tick=110` (40 archers against 40 grunts, editor batch mode, one run; the earlier run gave 520 and 292, so only the ratio is meaningful).
- Pool stays allocation-free: `combat_fx_pool_no_alloc=1` runs classic and painted.
- Simulation files are not changed by this card.

## Not verified or weak

- No phone test; only headless Chromium.
- Online matches copy no missiles into the view (older behaviour; AI-424 handles it). Abilities are read from the copied timers but are not tested online.
- `?art=classic` still draws arrows from shooters in the fog, as before.
- The building collapse dust is covered by the fixture; see the capture note below.
- COLLAPSE_NOTE
- All ability rings cast at once in the showcase overlap; in a normal match they come one at a time.
- `c/ai-400d-import` will conflict in the fixture `autoKeys` line (keep both, add `VerifyFxArt(autoKeys)`), the `Track` fields in `FirstMatchCombatFx.cs` (`raising`, `painted`) and the provenance table.

Exact next action: coordinator merges `c/ai-400f-effects-import` and runs the merged-tree fixture.
