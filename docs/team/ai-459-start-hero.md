# AI-459: every match starts with a hero

Branch `c/ai-459-start-hero` (worktree `.tmp/ai-400d`), from b7d984be. User decision 2026-12-26: all matches, offline and online, no setting; a dead hero is replaced at full price; one at a time. Added the same day: a "PICK FOR ME" choice.

## Rules (step 1)

- `MatchSettings.heroes` / `RuntimeConfig.WorldHeroes`: `[seat0, seat1]`, 0 = first hero, 1 = second; empty = no starting hero. The menu and the room always set it; old saves, replays, fixtures and the Phaser reference have it empty, so they play as before. Replays and parity scripts name it with a `heroes a,b` row.
- The hero is spawned after the roster (ids 21 and 22 on a map, 12 and 13 on First Land): on a map 3 cells beside the Hall on the soldiers' side and 2 toward the camera, on First Land at (7,11) and (28,11).
- Population limit starts at 14 instead of 10 (a hero takes 1): used 10 of 14 on a map, 6 and 5 of 14 on First Land. Farms add 10 as before.
- The computer takes the hero it would recruit and buys no second.
