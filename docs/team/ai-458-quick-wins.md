# AI-458 and AI-457: quick wins (proposals 1, 2, 3 and 5 of score-improvement-plan.md)

Branch `c/ai-458-quick-wins` from b7d984be, worktree `.tmp/ai-424`.

## Checkpoint 2026-12-26 (code written, fixtures running)

- Done in code: RECRUIT order and greyed rows; Easy for new players; solo MENU (paused; RESUME, SOUND, HOW TO PLAY, SAVE, MAIN MENU); new HOW TO PLAY; LATER boxes removed; match time, best win and one-step-easier on the end screen.
- New verifier: `FirstMatchFixtureVerifier.QuickWins.cs` (`recruit_order easy_default match_menu result_best`).
- Not yet done: fixture run, pin comparison, Web build, touch check.
- Next action: run `RunOpeningEconomy` through `.tmp/unity-run.sh` (log `unity/Logs/ai458-fix.log`).
