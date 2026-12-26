# AI-459: every match starts with a hero

Branch `c/ai-459-start-hero` (worktree `.tmp/ai-400d`), from b7d984be. User decision 2026-12-26: all matches, offline and online, no setting; a dead hero is replaced at full price; one at a time. Added the same day: a "PICK FOR ME" choice.

## Rules (step 1)

- `MatchSettings.heroes` / `RuntimeConfig.WorldHeroes`: `[seat0, seat1]`, 0 = first hero, 1 = second; empty = no starting hero. The menu and the room always set it; old saves, replays, fixtures and the Phaser reference have it empty, so they play as before. Replays and parity scripts name it with a `heroes a,b` row.
- The hero is spawned after the roster (ids 21 and 22 on a map, 12 and 13 on First Land): on a map 3 cells beside the Hall on the soldiers' side and 2 toward the camera, on First Land at (7,11) and (28,11).
- Population limit starts at 14 instead of 10 (a hero takes 1): used 10 of 14 on a map, 6 and 5 of 14 on First Land. Farms add 10 as before.
- The computer takes the hero it would recruit and buys no second.

## Measurements (dotnet lab, copy of the AI-052 OpeningsLab; nothing retuned)

| Measure | No hero | First hero both (0,0) | Second hero both (1,1) |
|---|---|---|---|
| Rush wins against economy, of 128 | 2 | 9 | 6 |
| Median match, rush against economy | 3.2 to 3.4 min | 3.0 to 3.1 min | 2.9 to 3.1 min |
| Same plan both seats, west - east wins (human; orc) | 16-18; 18-17 | 17-18; 18-17 | 20-15; 21-14 |
| Passive player on Easy, Ashford, ticks to defeat (human) | 5257 | 11575 | 7287 |
| Passive on Normal, Ashford (human; dwarf, elf, undead) | 3805; 2778 to 3814 | 3690; 2716 to 2772 | 2715; 2626 to 2713 |
| Passive on Hard, Ashford | 2220 to 2381 | 2208 to 3581 | 2213 to 2415 |

- First fight (start armies meet in open ground, 24 meeting points): equal heroes give the winner about one fighter more and end about 10% sooner. Unequal kinds are not equal: the melee hero (Vanguard) beats the ranged one (Pathfinder) clearly (Human vs Orc: 14-0 and 12-2 by seat).
- Easy is not harder with a hero; a passive player lasts longer (Human, Orc, Elf) or about the same.
- Normal is harder for a passive Dwarf, Elf or Undead player (about 2.3 minutes instead of 3.2), and for every race with the second hero. The wave is the same size (7 fighters); the computer's own hero stays home.
- First Land (not the default map): a passive player with a hero is often never beaten (Hard with the first hero; every difficulty with the second): its old raid script cannot get past the hero.

## Menu and online (steps 2 and 3)

- The free sixth card place shows "YOUR HERO" and the choice; it opens three equal rows (PICK FOR ME and the two heroes, each with portrait, name, one line). Three readable choices do not fit that place at 360x640 (about 162x47 css px), and another row would move PLAY NOW.
- PICK FOR ME is the start value and is rolled once per new match in `FirstMatchFlow.LaunchSettings`; PLAY AGAIN and rematch roll again, RESUME does not. Stored per race (`AshAndIron.Setup.Hero.<race>`).
- The match's first notice line names the hero.
- Online: each player sends `hero` as a player property; the creator is seat 0. `RoomSetup.Version` is now `ai459-1`, so old and new builds refuse each other's rooms with "made by a different version". The joining player gets their stored choice for the race the room gives them.

## Evidence (2026-12-26)

- Commits: 23bcb238 (step 1), f39fa29c (steps 2 and 3).
- dotnet OracleRunner: builds with 0 errors; the five `p1-hero-start-*.replay` scripts run. `world-parity.ps1`: `WORLD_PARITY_OK scripts=50 areas=match,units,bank,buildings`.
- `RunOpeningEconomy`: exit 0 with `hero_start=1 hero_pick=1 hero_room=1` (`unity/Logs/ai459-fixtures4.log`).
- Pins: one changed value, `AI216_COMMAND_DATA` (first_land 6b03526455a93095 to 2294cd4acf324e79, skirmish 9dd74c0f484bc115 to c09871ce9d142349, accepted counts unchanged): it hashes the whole state JSON, which now has `settings.heroes`. The other new lines are log output of the new tests.
- Goldens unchanged: `AI248A_GOLDEN scripts=6 ... checksumsEqual=1`, `AI248A_SKIRMISH_OK checks=4206`.
- `uncalled.py`: one name, `VerifyAi095UnknownKindFallback`, not from this card.
- Fixture expectations changed: AI-105 pinned settings JSON ends with `"heroes":[]`; the AI-106 runtime tests expect the hero start and POP n/14.
- A compact lobby card is now at least 44 layout px high (43.6 at 640x360 before), found by the new layout check.
- Web build in the browser at 360x640 (port 4292, headless, SwiftShader): menu with PICK FOR ME, the picker, a tapped hero, PLAY NOW with no hero tap, the notice "Aldren the Warden leads your army", POP 10/14.

## Status

Done in the branch; not released, not pushed. Not verified: an online match with two clients, a real phone, PLAY AGAIN and RESUME in the browser (fixtures only).

## Open questions

- First Land: a passive player with a hero is often never beaten. Accept, or strengthen its raid script?
- Normal is harsher for a passive Dwarf, Elf or Undead player. Retune?
- Should the joining player be able to choose a hero inside the online room?

Exact next action: the coordinator merges `c/ai-459-start-hero` with `c/ai-458-quick-wins`, then runs one two-client online match from a release worktree (UpdateFPS 20) and checks that each side has its chosen hero.
