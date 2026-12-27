# AI-454: soldiers return to their order after a short chase

Branch `c/ai-454-chase` (worktree `.tmp/ai-400f`), from main 0376c4f3, then fast-forwarded to dba4ca8d (main with AI-306 and AI-461) for the review fixes of 2026-12-27.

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

- Attack-move: where a soldier leaves its route is its anchor. It goes only for enemies it already reaches, or that stand within 8 cells (the existing idle leash) of the anchor. The anchor is dropped by every new order, and when the soldier is back on its route: it has no target it may chase, no seen enemy combat unit is within 3 cells, and it is closer to its destination than the anchor. The target is chosen against the existing anchor before that test.
- Idle: an answer to a hit keeps the cell the soldier stood on; further hits do not move it. Only attackers within 11 cells of it (the Defend order's own leash) or already in reach are answered, then the soldier takes the next enemy nearby or walks back. Looking for a fight on its own keeps the old 8-cell leash.
- When a Defend runs out, the next enemy is picked only among those the leash allows, so a better-ranked one outside it hides none inside it.
- On the walk back it still strikes what is in reach, and turns on an attacker inside the 11-cell circle.
- The test reads the enemy's cell against a fixed anchor, so it cannot flip back and forth at the limit.
- The computer's Raid order (its attack-move) follows the attack-move rule, with the enemy base (First Land: the next waypoint) as destination.
- Unchanged: a direct Attack order (also the computer's focus fire), workers, unit numbers, Hard raiders going after a seen worker.
- State: no new field. `fightHome` (already saved, already in the Quantum state) with `fightTarget == 0` is the anchor; old saves load with 0. `MatchHash` adds it only when set. Room version `ai454-1`.

Both simulations: `FirstMatchSimulation.cs`, Quantum `WorldSim.cs`, `CombatRules.cs`, `CombatTargets.cs`. The computer's Idle, Defend, Advance and Raid soldiers follow the rule. Waves still form, march and reach the player's Hall.

## Matches against the computer

Small bot test (dotnet, both Ashford maps of the test, all five races; the bot builds two barracks and attack-moves at 6, 10 or 14 soldiers, or stays home). Before is main 0376c4f3, after is the final rule with the review fixes.

| Run | Before: won / lost / open, mean end tick | After |
| --- | --- | --- |
| Easy, attacking (30) | 23 / 1 / 6, 8659 | 21 / 1 / 8, 9795 |
| Easy, passive (10) | 0 / 0 / 10 | 0 / 0 / 10 |
| Normal, attacking (30) | 11 / 18 / 1, 6219 | 9 / 20 / 1, 6447 |
| Normal, passive (10) | 0 / 7 / 3, 14413 | 0 / 6 / 4, 16784 |

To split the effect, the first version of the rule was also run with the computer's soldiers exempt (not repeated after the review fixes): Easy attacking 24 / 1 / 5 against 20 / 0 / 10 with the computer included, Normal attacking 11 / 15 / 4 against 9 / 20 / 1. So the computer keeping the rule makes it a little harder to beat (its soldiers stay at home), and a passive player lasts a little longer because the player's own idle soldiers are no longer drawn away. Easy matches end less often within 20 minutes; worth a look in the next balance pass. The sample is small and the bot is simple.

## Review fixes, 2026-12-27

1. The anchor moved along with a chase that ran the same way as the destination (First Land, Footman (9,12) attack-moving to (25,12), Grunt moving from (12,12) to (28,12)): 17 anchors, ending at x=27. Reproduced with exactly those numbers on the first version; now one anchor, no step back, arrives at (25,12). The same holds for the computer's raid.
2. A Defend running out ranked enemies before filtering them: Footman (20,12) with home (13,12) picked the Archer (23,12, outside the leash) and walked home past the Grunt (20,14). Now it takes the Grunt.
3. The first report said the skirmish goldens were unchanged. That was never checked: they are tested by `WorldSkirmishTest.Run`, which `RunOpeningEconomy` does not include, and I did not run it. See below.
4. No code change. The "57 hits without answering" below was wrongly worded: an idle soldier does answer a hit from inside the leash (Defend, and it goes for the Archer). The scripted Archer steps back before it is reached, and the hits taken on the way home are from more than 11 cells from home.

## Skirmish goldens

Four of six changed, all from the chase rule. Temporary dumps under the skirmish ruleset: with the four Quantum sim files from 0376c4f3 the merged tree reproduces all six committed goldens exactly; with the new rule these four differ.

| Golden | First difference |
| --- | --- |
| movement-first-land | The script is named for movement, but its two groups meet and fight. Tick 121: an idle-fighting soldier answering a call to defend now drops its old target and takes the Defend order's one. Positions differ from tick 165. |
| combat-first-land | Tick 4: an anchor is set (state only). Tick 10: the same target drop. |
| combat-ashford | Tick 15: anchor set. First behaviour difference tick 148. |
| combat-pinewatch | Tick 31: anchor set. First behaviour difference tick 345. |

movement-ashford and movement-pinewatch are unchanged (their groups have no defenders).

## Checks

- `RunOpeningEconomy`, asserts throwing, on the final code: exit 0, marker present, `chase_limit=1` (`unity/Logs/ai454-fix.log`).
- Fixtures for the three cases, plus both review set-ups and the raid variant of the first; both new cases fail on the first version.
- Fixture expectations changed: the counterattack, Orc defender and new-unit cases wait for the walk home (`WalkHome`); four 4500-tick trace hashes and the Classic raid hall-hit pin (4803 to 4852, 3519 to 3537, Orc Easy 4816 to 4858) are re-pinned.
- The review fixes changed three of the trace hashes again (passive, Hall script, troops script); they are re-pinned.
- Pins against `.tmp/pins-current.txt`: 8 new `AI454_` lines and 38 changed lines, all from computer matches and probes, where idle soldiers now walk back and raids have the limit: `AI161F_MATRIX` 19 (all still Defeat, mostly by tens or hundreds of ticks; human player against elf computer the largest, 6758 to 4002), `AI353F` 3, `AI373` 4, `AI390` 2, `AI404`, `AI445` 2, `AI117B_RAID`, `AI130`, `AI135`, `AI187`, `AI217_QHASH`, `AI222`, `AI353C`. The 33 added `AI110_TAP` and `AI075_SELECT` lines are from AI-306, which the baseline predates.
- Skirmish: `-skirmishPhase all` gives `AI248A_SKIRMISH_OK` with the rewritten goldens.
- World parity: `WORLD_PARITY_OK scripts=53 areas=match,units,bank,buildings` (`unity/Logs/ai454-world-parity.txt`).
- Parity scripts: `p1-fight-chase.replay` (attack-move, idle answer, walk home under Archer fire, Attack order), `p1-fight-chase-anchor.replay` and `p1-fight-chase-return.replay` (the two review set-ups; the second uses a new test-only replay row `defend <tick> <unit> <homeX> <homeY>`).

## Weak points

- A micro-managed Archer can bait one idle melee soldier: it walks out, turns back at the limit and takes a few arrows on the way each round (scripted: 57 hits over 75 s; it answers each time the Archer is inside the leash but never reaches it). Four soldiers together took 4 hits. Before the change the soldier followed the Archer 14 cells and struck back.
- An attack-moving soldier walking back to its route can be shot by an enemy outside the circle until it is out of range.
- A soldier that answered a hit and has nothing left now walks back even from two cells away (before: stayed where it was).

- While a seen enemy stays within 3 cells the old anchor is kept, so another enemy more than 8 cells from it and not in reach is passed until it comes into reach.

## Not verified

The Raid limit in Quantum has no script of its own (the computer runs only in the legacy simulation). Online with two clients, a real phone, a browser build, how it feels in a real fight.

## Exact next action

The coordinator merges `c/ai-454-chase`, replaces the pins baseline, and runs the two-client online match planned for the next release.

## AI-466: fixes from the review of the chase limit (2026-12-27)

Branch `c/ai-466-chase-fixes`, from main f2d2c6b4. Findings: [codex-review-20261227b.md](codex-review-20261227b.md).

| Finding | Reproduced | Change |
| --- | --- | --- |
| 1. Walk home follows an old group goal (Quantum) | Yes, in the Skirmish basic test: home (6,11), ended at (45,11) still on Move | `EndFight` clears `NavAgent.Group` when it starts the walk home |
| 2. A one-tick gap in range clears the attack-move anchor | By code and by the fixture set-up (one anchor required through at least five gaps) | The anchor goes only with a step of the soldier's own route that ends closer to the goal than both the cell it left and the anchor. Pursuit steps never count. Both engines; same for the raid |
| 3. Expiring Defend takes a target and drops it | Fixture set-up (Footman 9 cells from home) | More than 8 cells from home (the idle overlay's limit) it takes no target and walks home |
| 4. Direct Attack keeps the old anchor | Fixture | The accepted Attack clears it; the stride count is untouched |
| 5. Undead text | | `deviation-register.md` and the Undead fixture header say 25 |

One exception to finding 2: a computer raider that has finished its route and holds at the enemy base has no step left to take, so there the anchor still goes on position (closer to the base than the anchor, no enemy within 3 cells). Without it the raider kept the anchor for the rest of the match.

Room version `ai466-1`. Fixtures: four cases in `VerifyChaseLimit` (`AI466_` lines) and the walk home in `WorldSkirmishTest` basic. Parity: `p1-fight-chase-far.replay` (finding 3) and `p1-fight-chase-attack.replay` (finding 4). Finding 1 exists only under the Skirmish ruleset, and finding 2 needs cells set by hand, so neither has a replay.

### Skirmish goldens

The same four as for AI-454 changed. Compared tick by tick with the Quantum rule files of f2d2c6b4:

| Golden | First difference |
| --- | --- |
| movement-first-land | Tick 260: a soldier walking home leaves the old group goal (finding 1). |
| combat-first-land | Tick 98: the anchor waits for a route step (finding 2). Tick 247: a soldier 8.06 cells from home walks home after a Defend (finding 3). |
| combat-ashford | Tick 100: finding 2. Tick 151: finding 1. |
| combat-pinewatch | Tick 41: an Attack order clears the anchor (finding 4); state only, same positions at tick 700. |

### Checks on the final code

- `RunOpeningEconomy` with throwing asserts: exit 0, marker present (`unity/Logs/ai466-fix.log`). One trace hash re-pinned (Pikeman, Footman and Archer script).
- Pins against the 1034-line `.tmp/pins-current.txt`: no changed or removed line, 4 new `AI466_` lines.
- `WORLD_PARITY_OK scripts=55` (`unity/Logs/ai466-world-parity.txt`).
- Skirmish: `-skirmishPhase all` gives `AI248A_SKIRMISH_OK` (`unity/Logs/ai466-skirm.log`).

### Not verified

Two online clients, a phone, a browser build, matches against the computer. The raid variants run only in the legacy simulation.

Seen but not changed: `SeparateIdle` in Quantum also issues a plain Move without clearing an older group goal; it is not part of this review.
