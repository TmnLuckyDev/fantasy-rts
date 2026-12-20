# AI-278 section 6: RTS rulings on the AI-248a Skirmish nav ruleset (2026-12-20)

Author: RTS Gameplay Expert. Docs only: no code, no run. Basis: reading of `ai-230-quantum-port-architecture.md` (AI-278 decision, AI-248a checkpoint, lines 331-416 and 484-506) and `ai-267-pvp-ruleset-rulings.md`. All measured numbers below are the Game Coder's AI-248a figures (editor Mono, one run), not re-measured here. Nothing was looked at in the Unity view, so every ruling is **provisional** until the visual checks listed per item pass.

Reference weights: Warcraft III is used for tactical clarity only (a group moves as a readable body, arrives as a blob around the click point, never stacks, never oscillates, front-liners do not get walled in by their own units). PvP tempo is a middle ground, slower than the live Render TS game (AI-267), so movement speed and unit pace stay as in the ruleset row. Nav must not add a second slowdown: arrival times may not drift from the oracle.

## Rulings

### 1. Hop vs octile costs, wall hugging

- **Ruling: accept hop costs (`SkirmishCosts` = hops) as the PvP default for AI-248a. Do not switch to octile now.** Keep octile as a named option, only to be flipped if the visual check shows a defect.
- **Reasoning:** the measured median arrival difference is 0% and p95 at most 9.5% on all five maps, so hop paths cost players no time. WC3 clarity needs paths that look intentional, not shortest by metric; the risk of hop paths is a staircase or wall-hugging detour that a player reads as "dumb pathing". Octile would overflow `ushort` on long paths (checkpoint), so switching is not free. Walk speed is one cell per Pace regardless, so a diagonal costs the same time as a straight step in both models; the player only sees shape.
- **Must still check visually (golden replays through the Unity view):** 2 to 3 orders per map on all five file maps: (a) a 10-unit group crossing open ground diagonally (straight-looking line, not an L or a stair), (b) a group going around a wall or a building corner (does it hug the wall corner, or detour wide), (c) a 60-unit group through a narrow gap (queues in a stream, not a jam). Fail condition: a path that visibly differs from a human eyeballed route by more than about 2 cells over 15, or any group that visibly pauses at a corner. If it fails, switch to octile and re-run the ushort overflow check.

### 2. Arrival slots (radius start 6, +1 per ring)

- **Ruling (revised after reading `SkirmishNav.cs`): accept start radius 6 and +1 growth unchanged. Change the slot sort key from `(hop cost, y, x)` to `(hop cost, squared Euclidean distance to goal, y, x)`.**
- **Code finding that changed this ruling:** `SkirmishGroupMove` sorts ALL free cells with hop cost <= r and gives the k-th unit the k-th slot, so the radius only bounds the candidate area; a 10-unit squad takes the 10 innermost cells and is compact even at r = 6. My first draft (size-scaled start radius) was therefore wrong and is dropped. The real shape risk is the sort key: hop cost on open ground equals Chebyshev distance, so rings are squares, and the partial outer ring is filled by `(y, x)`, i.e. top-left first. A 10 to 40 unit blob will be square-ish and lopsided toward the top-left of the goal regardless of approach direction. WC3 groups arrive as a rounded blob that does not favour a map corner. The Euclidean secondary key rounds the corners; the remaining tie among equal distances is still `(y, x)`, which is acceptable (symmetric ties, at most a few cells).
- **Reasoning:** inner slots to the units nearest the goal, farther units to outer slots, is accepted: the front line arrives first and the blob forms toward the goal, the desirable shape for a move or advance order. Growing r ring by ring until slots fit is right for big groups.
- **Must still check visually:** arrival blob of 10, 40, 100 and 200 units, from at least two approach directions: shape roughly circular/compact, no hollow centre with units outside (units taking outer slots must not walk through the settled inner ones; the checkpoint admits they do walk through them, so verify that this is not visible as sliding), no visible long-time shuffling after the first unit stops. Retest: last unit idle within 150 ticks of the first unit stopping for a 60-unit group.
- Also check that the blob is not visibly biased to the top-left at 10, 25 and 40 units from four approach directions (N, S, E, W). If the Euclidean key is not enough, the fallback is an octile cost (ruling 1) which rounds rings by itself.
- Code facts relied on (`SkirmishNav.cs`, worktree `.tmp/quantum-nav-20261217`): `SkirmishStartRadius = 6`, `SkirmishMaxRadius = 64`, units ranked by `(field cost, id)` with unreachable units last; a group still returns `no_room` if fewer than n slots exist at r = 64, so "nothing refuses above 81" holds only up to the free cells within 64 (about 16,000 open cells, in practice the actor cap 1,200).

### 3. Divergence thresholds (10% median / 25% p95-max)

- **Ruling: change to tighter and clearer thresholds.** Median within 3%, p95 within 12%, max within 25%, and still no order that arrives under Oracle but fails under Skirmish.
- **Reasoning:** measured median is 0%, p95 at most 9.5%, max 18.5%. A threshold far above the measurement does not protect against a regression. 3 / 12 / 25 keeps room above what was measured (so noise on rerun does not flip the gate) and still catches a doubling of detour cost. The max stays at 25% because individual orders around walls legitimately differ. Report separately the Oracle `no_room` orders (37/14/25/24/18 per 200) as an accepted improvement, not a divergence.
- **Must still check:** the three or four highest-divergence orders per map (the 17.9 to 18.5% ones) replayed in the Unity view, to see whether the difference is an acceptable alternate route or a visible stall or detour. If a stall, the cause is rule (3 or 5 here), not the threshold.

### 4. Upper group size per order

- **Ruling: change. Soft cap of 200 units per order for AI-248b and PB-1, no refusal below it; above 200 the command layer takes the first 200 by (id) deterministically and the remaining units do not move (not an error, shown as a short "group too large" cue in the UI).** Revisit upward only after a 1,000-unit golden replay (AI-248b) shows an acceptable blob.
- **Reasoning:** WC3 itself caps control groups at 12 because large blobs are unreadable and a single order on a screen-wide army is a poor tactical choice. On a phone, selection of more than 200 at once is not a realistic input, and 200 is the only size tested (200-unit group on Twinmere: all idle in 909 ticks, no sharing, within 40 cells). 909 ticks (about 45 s at 20 Hz) for a 200-unit move is long: a big army order should not cost a player over 30 s of dead time; the limit also keeps the order inside the PvP tempo. "Nothing refuses above 81" is acceptable for engine safety, but the rules need an explicit number.
- **Must still check:** arrival and travel time of 100 and 200 units on one map in the Unity view. If 200 units cannot settle in under about 600 ticks over a 40-cell trip, lower the cap to 100. The cap is a ruleset number, not code-hidden: it must live in the ruleset row so the Quantum tables carry it.

### 5. Settle ring and "ends where it stands when out of settles"

- **Ruling: accept the settle parameters (8 + 4 per settle, 6 settles, 20-tick stall) for AI-248a. Change the final fallback: a unit that runs out of settles must not end standing in a cell that blocks a passage, a door or the First Land rows 11 to 14 corridor; it takes one more search for the nearest free non-choke cell, and only if none exists ends where it stands.**
- **Reasoning:** 20 ticks (1 s) stall before reacting is about right: faster would cause jitter; slower reads as a freeze. Six settles with widening rings is generous. Ending where it stands is acceptable for the 1 unit in a thousand case, and is more honest than infinite wandering, but WC3 clarity says a unit stopped in a doorway is a griefing bug: it blocks the passage queue for the owner and the enemy. So blockers must be avoided by rule, not by luck.
- **Code facts (`SkirmishNav.cs`):** `SkirmishStallTicks = 20` is accumulated as `pace` per non-progress step (not as raw ticks), so with a pace of 8 the unit reacts after 3 stalled steps, about 24 ticks; fine. `Settle` searches radius `8 + 4 * phase` (up to 28 at phase 6) and runs a `GreedyReach` per free candidate plus one pass over all actors; it contains no passage, door or choke test, so the ruling's "no end in a choke cell" is a real code change, not a check of existing behaviour. When `phase >= 6` the unit sets its target to its own cell and ends: this is the "ends where it stands" fallback. `FriendlyStillAt` counts an arrived friend as permanent, so a full front line pushes late arrivals outward by settling, which is the intended WC3-like behaviour (no stacking), but it chains: each late unit may need up to 6 settle searches. Dense arrival cost (200 units settling in the same ticks) is unmeasured.
- **Must still check:** the settle path is visible in a dense arrival (60 and 200 units onto a small free area, near a wall, near a mine and near the passage): count units that end more than r + 4 from the goal (target: 0 of 200), units that end in a passage cell (target: 0), and units that visibly walk away from the goal and back (target: none in a golden replay). The cases to replay: goal inside a nearly full area, goal next to a wall, goal behind a door with a friendly army already standing there.

## Verdict per criterion

| Criterion | Verdict |
|---|---|
| Hop paths acceptable (1) | **unverified** (numbers pass; Unity view needed) |
| Arrival slots (2) | **revise** (radius 6/+1 accepted; add Euclidean secondary sort key; blob shape unverified) |
| Divergence thresholds (3) | **revise** (3 / 12 / 25) |
| Group size per order (4) | **revise** (soft cap 200, in the ruleset row) |
| Settle fallback (5) | **revise** (no end in a choke cell) |

No ruling here changes determinism rules or tick order beyond the parameters named; each is a ruleset number or a bounded fallback. None needs the user.

## AI-248b follow-up items (no new AI numbers)

1. **AI-248b follow-up A: golden replay review pack.** Render 2 to 3 orders per file map (the sets named in rulings 1 to 3 and 5) through the Unity view; PASS or FAIL per ruling before the rulings become final. Owner: game-playtester with game-coder for replay playback; effort medium.
2. **AI-248b follow-up B: slot sort key and group cap.** Add the Euclidean secondary key to the slot sort in `SkirmishGroupMove`, the soft cap 200 as a ruleset-row field, and the deterministic first-200 rule. Also bench dense settling (200 units onto a small area). Both in the checksummed rules, golden files regenerated. Owner: game-coder (Lane C).
3. **AI-248b follow-up C: choke-aware final settle.** Final fallback avoids passage and door cells, with a P3 invariant "no settled unit stands in a passage cell" for the goldens. Owner: game-coder; the invariant test is part of the card.
4. **AI-248b follow-up D: divergence gate tighten.** Change G-N5 to 3 / 12 / 25, and list the top divergences per map. Owner: game-coder, effort low.
5. **AI-248b follow-up E: mass-fight cache pressure.** The AI-248a note says pursuit goals use one field per unit goal under Skirmish, so a dense fight may exceed 256 entries; bench a 500 vs 500 fight, and rule on target-field sharing (shared field per target cell) if it thrashes. Owner: game-architect to rule, game-coder to bench.
6. **AI-248b follow-up F: arrival time budget.** Add a measured gate: 60-unit group over 40 cells idle within a stated tick limit; 200 within about 600 ticks, to keep PvP tempo. Owner: game-playtester measures.

## Open risks

- All visual claims are unverified. The rulings 2, 4 and 5 are reasoned from the checkpoint text and `SkirmishNav.cs`, not from a replay. The golden scripts were not opened.
- Slots across a wall (checkpoint known limit) are fixed up by the field walk and settle, not by choice at command time; that is the most likely visible defect and is covered by check 5.
- Units walking through already-settled friends when they take outer slots is a clarity risk and needs the visual check in ruling 2.

### AI-278 section 6 / RTS Gameplay Expert
- Status: Done (rulings written, provisional pending Unity view).
- Files changed: this file only, uncommitted.
- Exact next action: playtester runs AI-248b follow-up A; game-coder takes follow-ups B to D.
