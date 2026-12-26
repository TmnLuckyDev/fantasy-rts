# AI-458 and AI-457: quick wins (proposals 1, 2, 3 and 5 of score-improvement-plan.md)

Branch `c/ai-458-quick-wins` from b7d984be, worktree `.tmp/ai-424`. Code commit 4818d0e9. Not pushed, not released.

## Checkpoint 2026-12-26: all four items done

1. RECRUIT: soldiers cheapest first, then siege, then worker, scout and ships, heroes last. A row that cannot be trained is greyed with one line (needs or finish a building, hall level, one hero, queue full, not enough gold or wood, population full). Archer is row 2.
2. A player with no stored difficulty starts on EASY. A stored choice is kept. Waves unchanged. `check-web`, `ai092` and `ai106` scripts now tap NORMAL first.
3. Solo MENU pauses: RESUME, SOUND ON/OFF, HOW TO PLAY, SAVE, MAIN MENU (one tap; the match is saved and kept). Online menu unchanged. New HOW TO PLAY with a four-line opening order. LATER boxes removed from SETTINGS.
4. End screen: match time, best win per map and difficulty (local), PLAY AGAIN ON NORMAL/EASY after a solo loss. Online: time only. Matches with changed settings show the time only and set no best.

## Evidence

- `RunOpeningEconomy` green (`unity/Logs/ai458-fix.log`); new keys `recruit_order easy_default match_menu result_best`.
- Pins 836 (baseline 841): two `AI092_SETUP action=play` lines now say `difficulty=easy`; five `AI106_SETTINGS` lines (three `later`, one `open`, one `step`) are gone with the removed LATER boxes. List: `.tmp-lab/ai458/pins.txt`.
- Web build `unity/Builds/Web`, bytes=22509808; SHA-256 `Web.wasm.unityweb` 8761be7501b0cd8b15359446ea53df8caa85447046695f608cf4f69dc5a05177, `Web.data.unityweb` cd228fe8de49f8f98e2f58df3c06ccb4281c1559beb36d503cb2d58dab342dbc.
- Touch check, Chromium emulation, port 4293 (server stopped): pictures in `.tmp-lab/ai458/` (`01` to `10`, `20-win`, `21-loss`, `sheet-412.png`). 9 s under MENU moved the saved tick 140 to 180 (running it would be about 320). The end screens used a staged save with a hall removed; the easier button logged `AI457_EASIER difficulty=easy` and started an Easy match.

## Not verified / weak

- No real phone; sound itself not heard; online menu only by fixture.
- Ashford starts at POP 9/10, so after one trained worker RECRUIT says "Population full" (no farm hint, by user rule).
- HOW TO PLAY has uneven gaps between its one-line entries.
- MAIN MENU also offers BACK TO MATCH on the lobby, as NEW did before.
- Merge: AI-459 changes the race card area of `FirstMatchFlow.cs`; this branch changes other parts of that file.

## Exact next action

Coordinator: merge `c/ai-458-quick-wins` after AI-455 and AI-459 are settled, run `RunOpeningEconomy` once on the merged tree and update `.tmp/pins-current.txt`.
