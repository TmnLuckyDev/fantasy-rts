# AI-454: soldiers return to their order after a short chase

Branch `c/ai-454-chase` (worktree `.tmp/ai-400f`), from main 0376c4f3.

## Reproduced: yes

Scripted on Ashford Classic (a free straight run), one Grunt walking west past Footmen. Distance is cells away from where the soldier started.

| Case | Before | After |
| --- | --- | --- |
| Attack-move (1 or 6 Footmen) | follows 48 to 49 cells (the whole run), no limit | 6 cells back, then arrives at the destination |
| Idle, one Footman | 16 cells, ends 7 away | 7 cells, back on its cell |
| Idle, 6 Footmen, 1 or 3 raiders | 27 to 28 cells, end 16 to 19 away | 10 cells, back on their cells |
| Direct attack order | 48 | 48 (unchanged) |

Causes: attack-move takes any enemy within 3 cells each tick, so an enemy walking the same way is followed without end. Idle soldiers had an 8-cell leash, but being hit turned them to Defend, which forgot where they stood and moved its own anchor with every new hit. The player's observation fits both. Phaser (`src/server/match.ts`, read only) has the same two behaviours.

## The rule

- Attack-move: where a soldier leaves its route is its anchor. It goes only for enemies it already reaches, or that stand within 8 cells (the existing idle leash) of the anchor. The anchor is dropped when the soldier is closer to its destination than the anchor, and by every new order.
- Idle: an answer to a hit keeps the cell the soldier stood on; further hits do not move it. Only attackers within 11 cells of it (the Defend order's own leash) or already in reach are answered, then the soldier takes the next enemy nearby or walks back. Looking for a fight on its own keeps the old 8-cell leash.
- On the walk back it still strikes what is in reach, and turns on an attacker inside the 11-cell circle.
- The test reads the enemy's cell against a fixed anchor, so it cannot flip back and forth at the limit.
- The computer's Raid order (its attack-move) follows the attack-move rule, with the enemy base (First Land: the next waypoint) as destination.
- Unchanged: a direct Attack order (also the computer's focus fire), workers, unit numbers, Hard raiders going after a seen worker.
- State: no new field. `fightHome` (already saved, already in the Quantum state) with `fightTarget == 0` is the anchor; old saves load with 0. `MatchHash` adds it only when set. Room version `ai454-1`.

Both simulations: `FirstMatchSimulation.cs`, Quantum `WorldSim.cs`, `CombatRules.cs`, `CombatTargets.cs`. The computer's Idle, Defend, Advance and Raid soldiers follow the rule. Waves still form, march and reach the player's Hall.

## Matches against the computer

Small bot test (dotnet, both Ashford maps of the test, all five races; the bot builds two barracks and attack-moves at 6, 10 or 14 soldiers, or stays home). Before is main 0376c4f3, after is the final rule.

| Run | Before: won / lost / open, mean end tick | After |
| --- | --- | --- |
| Easy, attacking (30) | 23 / 1 / 6, 8659 | 20 / 0 / 10, 10280 |
| Easy, passive (10) | 0 / 0 / 10 | 0 / 0 / 10 |
| Normal, attacking (30) | 11 / 18 / 1, 6219 | 9 / 20 / 1, 6530 |
| Normal, passive (10) | 0 / 7 / 3, 14413 | 0 / 5 / 5, 17510 |

To split the effect, the same rule was run with the computer's soldiers exempt: Easy attacking 24 / 1 / 5, Normal attacking 11 / 15 / 4, passive runs as "After". So the computer keeping the rule makes it a little harder to beat (its soldiers stay at home), and a passive player lasts a little longer because the player's own idle soldiers are no longer drawn away. Easy matches end less often within 20 minutes; worth a look in the next balance pass. Sample is small and the bot is simple.

## Checks

- `RunOpeningEconomy`, asserts throwing: exit 0, marker present, `chase_limit=1` (`unity/Logs/ai454-fixtures.log`).
- Fixture expectations changed: the counterattack, Orc defender and new-unit cases wait for the walk home (`WalkHome`); four 4500-tick trace hashes and the Classic raid hall-hit pin (4803 to 4852, 3519 to 3537, Orc Easy 4816 to 4858) are re-pinned.
- Pins against `.tmp/pins-current.txt`: 5 new `AI454_` lines; 38 changed lines, all from computer matches and probes, where idle soldiers now walk back and raids have the limit: `AI161F_MATRIX` 19 (all still Defeat, mostly by tens of ticks; elf computer faster against two passive races, 6758 to 4002 the largest), `AI353F` 3, `AI373` 4, `AI390` 2, `AI404`, `AI445` 2, `AI117B_RAID`, `AI130`, `AI135`, `AI187`, `AI217_QHASH` (tick 6000), `AI222` (chain only, same final hash), `AI353C` (hash only).
- Skirmish goldens: unchanged.
- World parity: `WORLD_PARITY_OK scripts=51 areas=match,units,bank,buildings` (`unity/Logs/ai454-world-parity.txt`).
- New parity script `p1-fight-chase.replay` (attack-move, idle answer, walk home under Archer fire, Attack order).

## Weak points

- A micro-managed Archer can bait one idle melee soldier: it walks out, turns back at the limit and takes a few arrows on the way each round (scripted: 57 hits, no strike back, over 75 s). Four soldiers together took 4 hits. Before the change the soldier followed the Archer 14 cells and struck back.
- An attack-moving soldier walking back to its route can be shot by an enemy outside the circle until it is out of range.
- A soldier that answered a hit and has nothing left now walks back even from two cells away (before: stayed where it was).

## Not verified

The Raid limit in Quantum has no script of its own (the computer runs only in the legacy simulation). Online with two clients, a real phone, a browser build, how it feels in a real fight.

## Exact next action

The coordinator merges `c/ai-454-chase`, replaces the pins baseline, and runs the two-client online match planned for the next release.
