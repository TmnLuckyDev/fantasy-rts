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
- Damaged and collapsing building: a small flame with smoke, then rubble and a dust burst.

Developer captures: `?fxshow=1..4` (`FirstMatchFxShowcase.cs`, development builds only), `?fxspark=100`. In scene 3 the staged grunts attack the doomed farm at tick 600.

## Evidence

- Full fixture `FirstMatchFixtureVerifier.RunOpeningEconomy` at the final code commit (ai-004 merged through AI-424): `AI004_OPENING_FIXTURES_SUCCEEDED` with `painted_fx=1 painted_fx_abilities=1 combat_fx_pool_no_alloc=1 art_ships=1 online_shots=1` (log `unity/Logs/fixture-final3.log`).
- Pins: 732 of 732 equal to `.tmp/pins-current.txt.bak-ai428`, the baseline of the merged commit. The current `pins-current.txt` (758) includes AI-125, AI-420 and AI-428, merged after this branch's last merge. An earlier run before AI-424 matched the 732-line file then current.
- One fixture expectation changed: `art_ships` expected 3 flames on a badly damaged Hall; painted buildings now show 2 at most.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=64905856` (development, before the AI-424 merge). Screenshots in `.tmp/ai-400f-shots/` (main checkout, not committed): `c/` fight and abilities, `c100/` spark at 1.0, `d/` towers, `e/` buildings and loaded workers, `f/` collapse.
- `FXCOST` (40 archers against 40 grunts, editor batch mode): classic 168 and painted 110 us per tick in one run, 118 and 111 in another. Painted is not more expensive; pool 128 in both.
- Pool stays allocation-free: `combat_fx_pool_no_alloc` runs classic and painted.
- No simulation file is changed by this card.

## Not verified or weak

- No phone test; only headless Chromium with software rendering.
- After the merge with AI-424 there is no new Web build or screenshot: online matches with painted effects have not been looked at, and abilities are not tested online. Ability cast detection now accepts the ticks a view-fed state skips.
- `?art=classic` still draws arrows from shooters in the fog offline, as before.
- Smoke is faint. All ability rings cast at once in the showcase overlap; in a match they come one at a time.
- Only Human against Orc was captured; other races' projectiles and impacts are covered by the mapping and the fixture only.
- The carried load is fixed only for painted art; it is moved along the view axis, which moves nothing on screen.

Exact next action: coordinator merges `c/ai-400f-effects-import` with the newest `ai-004-first-unity-match` and runs the merged-tree fixture.
