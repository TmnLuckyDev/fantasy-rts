# AI-437 Soldiers stop standing inside each other in a fight

Branch `c/ai-437-no-stacking`, from `99f14402`.

**Result: negative. The rule is not in the code.** A side step halves the sharing, but it makes the drawn fight twitch and fails the AI-397 pile-up fixture (`melee_pileup: no twitch`). Only this report is committed. Sections below describe the candidate that was tried.

## Why it was reverted

The AI-397 bound is at most 0.50 held-spot swaps per unit per 10 s in the live drawn fight.

| Live human-orc fight | Open: swaps / reversals | Hall: swaps / reversals |
|---|---|---|
| Main (logs of other branches on the same day, not this exact commit) | 0.34 / 0.29 | 0.43 / 0.48 |
| Side step (the candidate) | 0.50 (fails) / 1.40 | 0.91 / 1.36 |
| Side step with mirrored claim | 0.53 (fails) / 1.41 | 0.38 / 0.54 |

The likely reason (inferred, not traced): the drawing fans a stack out at once (AI-397), and the rule then moves one soldier away about 9 ticks later, so both drawn soldiers move and turn back.

The gain in what the player sees is also small. Fighters at least half uncovered went from 82.1 to 84.9 percent on open ground and from 78.9 to 78.0 by the Hall (60.2 to 54.3 counting the faded roof), although the share of drawn fighters on a shared cell fell from 76 to 46 percent in the fixture's Human against Orc scenes.

A next try should change both together: either the drawing does not fan a soldier that is about to side step, or the soldier never comes to a stop on the shared cell (which needs a movement rule decision, because a step without the stride delay is a free step). Raising the AI-397 bound is a product decision.

## Why they stacked

A soldier stops as soon as its target is in reach, whether or not a friend already stands on that cell. In the baseline fights more than 90 percent of the stacked standing attackers were in reach and on cooldown, and most had a free cell in reach one step away. Reservations and path end cells were not the cause: `ApproachCell` already picks a free cell, but the soldier stops before it gets there.

## Rule

`SideStep` (`FirstMatchSimulation.cs`; `CombatRules.cs` in Quantum, also called from `WorldMove.cs` for Raid):

- It applies to a land soldier that is in reach of its Attack, Advance, Defend, Raid or auto-fight target.
- If a friendly soldier with a lower id stands on the same cell, it steps to an adjacent cell that is free and still in reach. The k-th extra soldier takes the k-th free cell in `SeatOrder`.
- It keeps striking while it collects the stride (normal walking pace, diagonal debt included, no corner cutting).
- Without a free cell it stays and shares.
- It does not set `walking`, so it cannot hide an Elf ambusher. No new state or save fields.

Cells are stable while actors choose, because soldier moves are applied after all of them (`combatMoves`).

## Numbers

Lab: copy of `.tmp/coordinator/lab` in `.tmp-lab/` (not committed). 192 fights, `ashford-original`.

Share of standing attackers on a cell with a friend:

| Fight | Before, left / right | After, left / right |
|---|---:|---:|
| 3 vs 3 | 52 / 44 | 12 / 12 |
| 6 vs 6 | 41 / 38 | 9 / 12 |
| 10 vs 10 | 56 / 61 | 25 / 25 |
| 16 vs 16 | 69 / 68 | 38 / 38 |
| Mean of the eight rows | 53.6 | 21.4 |
| All samples pooled | 59.6 | 27.8 |

The target of 25 percent is met on the mean of rows (the card's "about 54" is that measure). It is not met pooled, or at 16 vs 16.

Footman against Footman, attacker wins of 8 (left / right):

| Size | Before | After |
|---|---|---|
| 3 | 8 / 8 | 2 / 2 |
| 6 | 2 / 2 | 2 / 2 |
| 10 | 2 / 3 | 4 / 7 |
| 16 | 6 / 6 | 8 / 8 |

- Seats at 6 and 16: equal. Defender survivors at 6 vs 6 went from 6 and 12 to 6 and 6.
- Seats at 10: less even than before (4 and 7 wins). All three variants tried showed this.
- Balance changes: at 3 vs 3 the attacker now loses 6 of 8 (won all 8 before), and at 16 vs 16 wins all 8.

Wave departures against the computer (30,000 ticks, the lab's harness keeps the player's Hall alive). This counts ticks where the raider count rises from zero:

| Difficulty | First wave | Mean interval before / after | Largest single shift |
|---|---|---|---|
| Easy | same (2121) | 2000 / 2000 | 0 percent |
| Normal | same (1501) | 1271 / 1397 (+10 percent) | 12 percent |
| Hard | same (1161) | 1400 / 1393 | 33 percent (second wave, 1961 to 2601) |

The 5 percent target is **not met** on Normal and for single Hard waves. The plan table is unchanged. The computer launches on army strength, so fights that end differently move later waves.

First Land passage (6, 12 and 20 per side, both sides through the gap): every fight ended with one side or both destroyed. Melee sharing is unchanged (33, 60, 79 percent) because there is no free cell. Mixed fights with Archers went from 43 to 73 percent down to 11 to 51 percent.

100 vs 100: mean step time 0.6 to 7.7 ms after, 0.7 to 8.3 ms before (one desktop run each, noisy). Sharing in the two mixed fights went from 84 to 64 percent. Back-and-forth moves (a soldier returns to the cell it just left while in reach) rose from about 0 to 54 to 197 out of 640 to 1030 moves. In the passage it is at most 15 of 119. Each move takes at least one stride (about 0.45 s).

## Tried and rejected

- Also side stepping to free cells two away: more sharing (30.3 percent pooled).
- Also redirecting a step that would end on a friend's cell: no change at all.
- Letting only one side stepper claim a cell, by row order or mirrored order: about half as many back-and-forth moves in some 100 vs 100 runs, but 16 vs 16 became 7 and 8. Mirrored order is the candidate if the twitching shows in playtests.

## What the candidate would change

Parity scripts whose oracle output differs (default computer mode, old against new oracle, 41 replays): `p1-abilities-classic`, `p1-combat-ashford`, `p1-combat-first-land`, `p1-combat-pinewatch`, `p1-fight-priority`, `p1-fight-worker`, `p1-heroes-orc`, `p1-movement-first-land`, `p1-movement-pinewatch`, `p1-outcome-hall`, `p1-outcome-surrender-hall-loser`, `p1-outcome-surrender-hall-winner`. Outcomes and outcome ticks of the three outcome scripts are the same. In `p1-combat-first-land` one more command is accepted and the Victory tick moves from 1034 to 1040.

Checked-in summaries to regenerate (`--computer=off`): the three `p1-combat-*` and `p1-movement-first-land`. Several other `expected.jsonl` files already differed from the oracle before this card (`ai-221`, `ai-222`, the three combat and three movement files).

Goldens: expect the three `skirmish-combat-*.golden`, possibly `skirmish-movement-first-land` and `-pinewatch`.

## Fixture

With the candidate, these expectations moved (all recorded traces or timings):

- opening trace `c3dbc468af993862` to `caf5c55f4d1e9a8d`; troops trace `806c301652ebe493` to `51eeae44b325c875`
- `AI094_HARD` and Hard Human computer: `hq_attacked` 2804 to 2821, `end_tick` 3704 to 3721
- Classic raid pins, first Hall hit: Human 4803/2389/2213 to 4843/2324/2082, Orc 4816/2321/2066 to 4836/2312/2090
- pins (`AI...` log lines) in many groups. No pin diff is given: the run stopped at the pile-up check, so the list would be incomplete.

A run with soft asserts reached the marker with `seat_strikes=1` and `side_step=1`, but it hid the pile-up failures because that test turns logging off. Later checks after the pile-up test ran only in that soft run.

## Verification

- dotnet: the oracle and a compile of the Quantum simulation sources built with 0 errors with the candidate.
- Unity fixture with the candidate: **failed** at `melee_pileup: no twitch`.
- Not run: world parity, goldens, any device or browser check.
- After the revert the code equals `99f14402`; no run was made for that.

## Checkpoint

2026-12-24. Status: Blocked (needs a decision on drawing and rule together). Code reverted, report committed. Candidate patch, uncommitted: `.tmp/ai-400f/.tmp-lab/ai437-candidate.patch` (both simulations, `side_step` fixture and re-pins). Lab and variants are in the same folder.

Next action: game-architect decides whether AI-437 continues as a joint rule and drawing card, starting from the candidate patch.
