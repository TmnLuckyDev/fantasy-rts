# AI-472 A reason to play again

## What the player gets
- Offline end screen as an ending: the result word, the player's own hero (match art), one line on what decided the match, matchup and time, up to three medals (new ones marked NEW), one next goal, the buttons, and a small statistics table below. The entry fades in unless `FirstMatchCombatFx.ReducedMotion` is set. Online results look as before and give no medals.
- 23 medals: per race a win on Easy, Normal, Hard (a higher win counts for the lower ones); First victory, Swift victory (under 8 minutes), Hero stands (hero alive at the end), Nothing lost (no building lost), Razer (5 buildings razed), Great army (30 soldiers trained), Wayfarer (3 maps), Every land (all 6 maps).
- Next goal: after a loss one step easier (the existing easier button starts it); after a win a button that starts that race/level or map on standard rules; otherwise a short text.
- Menu: a small medal mark on each race card for the highest level won, and a medal button beside HOW TO PLAY that opens the full list.
- Store: `PlayerPrefs` key `AshAndIron.Medals` (version 1). Damaged text is kept in `AshAndIron.Medals.corrupt`; a newer version is never overwritten. Old best times count as map wins (and a fast win), never as race medals. Matches with changed rules give no medals.

## Bug fixed on the way
Since AI-459 every match has a starting hero in its settings, so `MatchSettingsForm.IsCustom` read every match as custom and no best time was ever stored. The heroes are now ignored in that comparison. The fixture starts matches through `LaunchSettings` to cover it.

## Checks
Fixture `VerifyMedals`, key `medals=1`.

## Evidence (2026-12-27)
- Full `RunOpeningEconomy` on 490950c8 plus the button move (committed right after): marker with `medals=1`; pins 1046 lines, identical to `.tmp/pins-current.txt`. After it only the end-screen line heights and the card mark's position changed; `VerifyMedals` was rerun green.
- Web build `AI018_WEBGL_BUILD_SUCCEEDED bytes=19214539`, served on 127.0.0.1:4291. Staged ends in real matches (the stored save's other headquarters moved to the winning seat, then RESUME), 360x640 and 412x915: win, loss, menu, list. Pictures in `.tmp-lab/ai472/shots/` (not committed).

## Not verified / weak
- The end of a match fought to the finish, the goal button tapped in the browser (fixture only), 320x568 in the browser, a real phone, classic art, online result (code path unchanged in layout).
- "Easy" in the list's column heading loses a little of its descender. On tall phones the card medal covers part of the soldier's picture.
- First Land (the easy legacy script) counts like every map. "Hero stands" also counts a hero trained again.
- No setting switches reduced motion on yet; the entry reads `FirstMatchCombatFx.ReducedMotion`.

## Next action
game-playtester: win one Easy match and lose one Hard match by play on a phone and check the end screen, the card mark and the list.
