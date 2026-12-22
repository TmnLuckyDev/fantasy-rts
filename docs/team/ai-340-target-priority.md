# AI-340 / AI-341: smart target priority, re-acquire after a kill, no overkill

Request (user, 2026-12-22): better unit AI for the player's units and the computer's. Both cards extend the AI-320 shared acquire function; every seat, the computer included, runs the same code. Base: AI-320 on main (bbc0a4f).

## Rules

Ranking (`FirstMatchSimulation.Outranks`, pure, integer only). Candidate `e` ranks before `best` for striker `u`:

1. (AI-341, ranged strikers only) a target that the arrows already in flight kill ranks after every target that is not.
2. Class (`TargetClass`): 0 a combat unit that can hit `u` back from where it stands (its own reach, research included), 1 other ranged unit (Archer, Crossbowman, Siege, Pathfinder, Marksman, Warship), 2 other combat unit, 3 worker or Scout, 4 structure.
3. Edge separation (AI-219 `CompareSeparation`).
4. Lower hp.
5. Lower id.

Used by: Acquire (the 4-tick auto-acquire, units only, inside the acquire radius), `AutoTarget` (what an Idle, Guard, Move or Advance unit strikes in reach; units and buildings), `AdvanceTarget` and `RaidTarget` (combat units inside 3 cells), and `CallDefenders` (a Defend unit switches to a new attacker only if it outranks its current one). Reading: a Footman prefers an Archer that can shoot it over a Grunt that has not reached it, and any fighter over a worker, even when the worker is nearer. There is no "caster" class yet: heroes and ability users rank as combat units by their reach.

Re-acquire (AI-341). A combat unit whose fight target died or vanished takes the next best target inside its acquire radius in the same tick (`EngageTick`: home and leash are kept, the 160-tick timer restarts). With no candidate the fight ends and the unit walks back to its anchor on a plain Move, as in AI-320. An explicit Attack or a Defend that ends by a kill hands over in the same tick through a forced Acquire (the 4-tick cadence is skipped), so the unit is never Idle in between. Advance and Raid never went Idle on a kill (they pick a target every tick and resume their walk); only the ranking changed there. Workers do not chain: their retaliation overlay ends with the attacker.

No overkill (AI-341). `PendingDamage(b)` sums the predicted hit of every arrow in `s.missiles` aimed at `b` (`ArrowDamage` uses the hit's own terms, now `HitBonusSum`, pulled out of `Damage` unchanged). `Covered(b)` = pending >= hp. A ranged `Strike` on a covered target returns before it spends its cooldown or launches; an engaged ranged unit whose target is covered moves to the best uncovered target first. Derived from the missile list: no new saved state.

State and hash: none. `MatchState.fixtureNoArrowGuard` is `[NonSerialized]`, never hashed, set only by the fixture for the A/B count and the old wasted-arrow tests.

## Fixtures (keys `target_priority=1`, `reacquire_no_overkill=1`)

`FirstMatchFixtureVerifier.TargetPriority.cs`:

- AI-340: 2 Footmen against an Archer (reaches them), a Grunt (nearer, not adjacent) and a Peon (nearest): classes 0, 2, 3; both Footmen pick the Archer first; the Outranks chain is strict; equal class and separation fall to lower hp and then lower id; Advance takes the Archer over the nearer Grunt. Pin `AI340_TARGET_PRIORITY`.
- AI-341: an explicit Attack kill leaves the Footman holding the next Grunt the same tick. Two Archers and a Footman on a 5-hp Grunt: one arrow, the second Archer keeps its cooldown. 4 Archers against 3 Advancing Grunts (hp 24): wasted arrows 2 without the guard and 0 with it, the match ends at tick 49 instead of 57, and the longest target gap is 1 tick without the guard and 0 with it (the limit is 1). Pins `AI341_REACQUIRE guard=0/1`.

Run count: 4 `RunOpeningEconomy` runs reached the fixtures (run 1 stopped at the first moved pin, runs 2 and 3 used a temporary log-only True/Equal to list every moved assertion at once and were reverted, run 4 green), plus two launches that ended at compile errors (missing generated Quantum files, a variable name clash) and one determinism-lint stop (a static switch, replaced by the state field).

## Pin diff against `.tmp/pins-current.txt` (597 lines) to `docs/team/ai-340-pins-new.txt` (600 lines)

45 lines changed, 3 new (`AI340_TARGET_PRIORITY`, two `AI341_REACQUIRE`). Every change is a fight outcome moved by the ranking or by the chain of kills; no economy, hash-table or save pin moved.

- Passive first-land Defeat 6799 to 6801 and `hq_attacked` 5903 to 5913 (AI027, AI083, AI093 x2, AI117B_FIRST_LAND): the starting Footmen rank the raiders by class and hp and chain to the next raider without waiting for the cadence; the raid reaches the Hall 10 ticks later.
- AI094 EASY and HARD, both computer races (4 lines): same cause (7703/8599 to 7733/8621, 2849/3745 to 2846/3743). AI127A_HARD_ORC_WORKER: worker hit 2648 to 2657, raiders adjacent 1 to 2, a re-ordered strike sequence.
- AI117B_RAID (six Hall-hit ticks): 3553/2301/2341/3534/2267/2321 to 3531/2252/2320/3524/2253/2304; AI211_FIRST_LAND second and third waves 5661/7481 and 3861/5681 to 5697/7521 and 3897/5701: the later waves meet defenders that chain kills.
- AI135, AI143, AI161F (25 combat matrix lines), AI187 (2): skirmish end ticks and counts move in both directions (for example human vs elf 5281 to 2609, elf vs dwarf 3989 to 4259), because armies now focus the dangerous unit first and keep fighting after a kill. All still end in Defeat of the passive player.
- AI217_QHASH (the 3000 and 6000 hashes) and AI221_REPLAY chain and final hash: the replay states follow the new fights; the first-diff tick and tamper tick are unchanged.
- Fixture assertions rewritten and labelled in the file: passive match, opening, Hall and troops traces (four D-268-03 hashes), `Ai093HumanComputerTail`, AI-211 Normal milestones, `Ai094Easy/Hard(+Human)`, `MapRaidPin`, passive Defeat tick 6801 ("AI-340 re-pin"), and the old wasted-arrow tests (`VerifyMissileOverkillWasted` x2 and the FX "two arrows fly") now run with `fixtureNoArrowGuard = true` ("AI-341") because the guard intentionally prevents the second arrow they count.

## Quantum port list (not edited here; one parity card ports AI-320, AI-340 and AI-341)

- Constants: none new for AI-340 or AI-341. Ranking class numbers 0 to 4 (`ClassHitsBack` .. `ClassStructure`). AI-320 constants still apply (AcquireCap 7, AcquireEvery 4, LeashCells 8, WorkerLeashCells 4, EngageTicks 160, EngageRefresh 60, WorkerFightTicks 100).
- Ranking function: `Outranks` and `TargetClass`, applied in Acquire/`PickAcquire`, `AutoTarget`, `AdvanceTarget`, `RaidTarget` (combat units inside RaidAcquireCells, same filter as before) and the `CallDefenders` switch test. Integer `CompareSeparation` is already in the oracle; add the hp then id tie-break.
- Re-acquire: `EngageTick` re-pick when the target is dead or gone (non-worker, `fightHome > 0`, `tick < fightUntil`), `Acquire(force)` after an Attack or Defend ends Idle in the unit loop (`wasChase`).
- Pending-damage bookkeeping: `PendingDamage`, `Covered`, `ArrowDamage` over the missile list (target id, team, kind, attacker, with the tower bonus), `HitBonusSum` shared with `Damage`, the early return at the top of `Strike` for ranged units, and the covered-last rule inside `Outranks` for ranged strikers.
- State and hash fields: none beyond the three AI-320 fields (`fightTarget`, `fightHome`, `fightUntil`). The in-flight missile list must keep its insertion order, which both the landing and the prediction read.
- Replays to re-baseline: AI217_QHASH, AI221_REPLAY and every combat pin above.

## Weak spots

- A unit walking home after the fight ended (plain Move) does not acquire until it is Idle again, so an enemy that appears during the walk waits for the home arrival and the 4-tick cadence.
- The "can hit back" class reads reach only: a melee unit adjacent to the striker outranks an Archer that cannot yet reach it, and two hit-back units fall to separation (the nearer first).
- Hold fire on a covered target keeps the Archer waiting up to the 12-tick flight if every candidate is covered; a heal or shield in flight is not predicted.
- No kiting and no stance yet (AI-342, AI-345); the computer's `CallDefenders` restriction to its Blade kind is unchanged (AI-320 weak spot).
- Towers and the Siege target choice still use plain separation.
