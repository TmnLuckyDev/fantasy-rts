# AI-032 Hero roles and counterplay (HE-01)

Owner: RTS Gameplay Expert. Plan card: `ash-iron-opgaveplan/kort/HE-01.md`. Dependency: AI-021 / GR-03. Acceptance: [AI-024 section 3](ai-024-measurement-budget.md).

Date: 2026-12-04. Reference build: Phaser source at `26400d6` (branch `ai-004-first-unity-match`). No Unity hero code exists yet (no `vanguard`/`pathfinder`/`hero` match under `unity/**/*.cs`), so every Unity column below is a target for HE-02 to HE-08, not an observation.

## Scope and ruleset boundary

- Heroes belong to a **separate skirmish ruleset**. AI-009 deferred hero and scout abilities ([AI-009](ai-009-first-slice-rules.md), "Defer ... hero and scout abilities"). The AI-009 first-land fixtures (20 Hz, Footman 15 vs 3 armor = 12, Grunt dies tick 85, Orc raid at tick >= 1600) must stay byte-identical. HE-07 already requires that the AI-009 opening still passes.
- This card covers the classic Human and Orc races only. Dwarf, Elf and Undead replace both hero abilities through `raceSkills` (`src/shared/race-rules.ts:35-52`) and are out of scope.
- Code is the reference. `README.md:71-73` is stale. It lists 225 gold, +14 HP and +2 damage per level. The code uses 460 gold + 80 wood, +26 HP and +4 damage.

## Reference values (code is truth)

All values below are for Human and Orc, which have identical hero stats. Final stats were computed by importing `unitStats` after the race overrides and the hero multiplier (`src/shared/units.ts:18-19, 87, 96, 100-106`).

| Item | Value | Source |
|---|---|---|
| Recruit site | Headquarters only | `economy.ts:102` |
| Price / time / population | 460 gold + 80 wood, 480 ticks (24 s), 1 population | `economy.ts:97-98` |
| Tier gate | Hero tier 3. Needs Town Hall level 3 when `progression` is on (`Match.start` default). `new Match()` has no progression and reports level 3. | `economy.ts:186`, `match.ts:869-872, 176-178, 1176` |
| One-hero rule | Rejected if `count !== 1`, the side has a living hero or any hero is queued. Message: "You can only have one active or queued hero." | `match.ts:1177-1180`, `heroes.ts:21-26` |
| Price lock and refund | The queue entry stores `heroCost` at enqueue. Cancelling refunds that cost. A legacy entry without `heroCost` refunds `{ gold: 225 }`. | `match.ts:1197-1203, 1217-1225` |
| Vanguard (Melee defender) | 451 HP, 43 dmg, armor 7, range 30, speed 86, attack cooldown 18 ticks, radius 15 | `units.ts`, `heroes.ts:12` |
| Pathfinder (Ranged scout) | 333 HP, 34 dmg, armor 4, range 158, speed 87, attack cooldown 18 ticks, radius 13. Fires projectiles (`isRanged`). | `units.ts`, `economy.ts:51` |
| XP thresholds | L1 0, L2 60, L3 140, L4 240, L5 360 (cap) | `heroes.ts:4-5, 14-19` |
| Level scaling | +26 max HP per level (current HP rises too), +4 damage per level on normal hits only | `heroes.ts:6-7`, `match.ts:1964-1965, 2008-2010` |
| XP sources | +3 per hero hit (normal and ability). Allied kill within 224 px (7 tiles) of the hero: worker 10, other unit 24, building 36. | `match.ts:1936, 1975, 1995-2000` |
| Out-of-combat regen | After 160 ticks (8 s) without dealing, receiving or being in range to fight, regain `max(1, round(maxHp * 0.015))` per second | `match.ts:1491-1494, 1906, 1933-1934, 1972-1973` |
| Death and redeploy | The hero is removed from `activeHeroes`. XP is stored per faction and hero kind. Retraining the same kind restores that XP and its level HP under a new ID at the full current price. Picking the other kind starts from that kind's own XP. No respawn timer beyond the 480-tick training time. | `match.ts:116, 282-293, 2002-2007, 2032`, `tests/heroes.test.ts:60-80` |
| Save / restore | `heroExperience` and `abilityReadyAt` survive a checkpoint. `maxHp` is recomputed from XP on restore. | `match.ts:235-243, 276`, `tests/hero-abilities.test.ts:31-32` |

### Abilities as implemented (`heroes.ts:8-11`, `match.ts:388-412, 1955-1970`)

| | Vanguard: War Cry / Iron Will | Pathfinder: Arrow Storm / Deadeye |
|---|---|---|
| Active | **+8 damage on the Vanguard's own normal hits** for 120 ticks (6 s). Cooldown 260 ticks (13 s), about 46 % uptime. | Instantly hits up to **6 nearest visible enemies within 108 px**. Ties break by lower ID. Each hit deals `24 - target armor` (min 1). No level, upgrade or Iron Will modifiers. Cooldown 220 ticks (11 s). |
| Passive | **Iron Will**: -2 damage from each normal hit taken (min 1). Does not reduce ability damage (`heroSkillHit`). | **Deadeye**: +5 damage on every normal hit. |
| Cast rules | Selection must be exactly one non-embarked hero. Returns false on cooldown with "Ability is on cooldown." The cooldown is set before the effect resolves. | Same. **An Arrow Storm with zero valid targets is accepted and spends the full cooldown.** |
| Declared but unused | `radius: 112` is never read for Human/Orc. `hasAura` (`match.ts:1805-1808`) applies only to Elf and Dwarf. | `duration: 0` |

Damage table measured by calling `Match.hit` on spawned units at `26400d6`:

| Attacker -> target | Normal | With ability |
|---|---|---|
| Vanguard L1 -> Grunt / Footman (96 / 94 HP, armor 3) | 40 (3 hits) | 48 War Cry (**2 hits**) |
| Vanguard L1 -> Orc archer (66 HP, armor 1) | 42 (2 hits) | 50 (still 2 hits) |
| Vanguard L1 -> worker (55 HP) | 43 (2 hits) | 51 (still 2 hits) |
| Vanguard L1 -> heavy (240 HP, armor 7) | 36 (7 hits) | 44 (6 hits) |
| Vanguard L3 -> Grunt | 48 (2 hits) | 56 (still 2 hits) |
| Grunt / archer / heavy / Pathfinder -> Vanguard (Iron Will) | 6 / 4 / 25 / 30 (without Iron Will: 8 / 6 / 27 / 32) | n/a |
| Pathfinder L1 -> Grunt / archer / worker / heavy / Vanguard | 36 / 38 / 39 / 32 / 30 | Storm: 21 / 23 / 24 / 17 / 17 per target |

War Cry does not buff an allied Footman. Its hit stayed at 12 with War Cry active.

### Reference tests (run at `26400d6`)

`node --disable-warning=ExperimentalWarning --test tests/heroes.test.ts tests/hero-abilities.test.ts` gave **5 pass, 0 fail** (1.49 s):

- `heroes.test.ts:13` covers one hero per side, independent choice, 1 reserved population, price deducted, and a second hero rejected.
- `heroes.test.ts:36` covers nearby allied kills giving 72 XP to reach L2 with +26 HP, 0 XP for a far kill, and XP, max HP and save/restore surviving death and redeploy under a new ID.
- `hero-abilities.test.ts:8` checks the stat floors.
- `hero-abilities.test.ts:17` checks that the server enforces the cooldown, that a non-hero cannot cast and that `abilityReadyAt` survives restore.
- `hero-abilities.test.ts:35` checks that Arrow Storm hits exactly the 6 nearest of 8 packed workers and that a second cast is rejected.

Not covered by reference tests: War Cry's damage value and expiry tick, Iron Will, Deadeye, zero-target Storm, hidden-target exclusion, regen, and cancel/refund of a hero queue. HE-03, HE-04 and HE-05 should add these as new Unity rule tests using the values above.

## Role cards

### Vanguard: front-line anchor (Melee defender)

- **Strength:** It survives longest. Iron Will cuts Footman and Grunt hits by 25 % (8 to 6) and archer hits by 33 % (6 to 4). With 451 HP it outlasts a Grunt squad's first rush and holds the passage (rows 11 to 14) for the army behind it. At speed 86 it outruns Grunts (80), Orc archers (76) and Orc heavies (81), so cheap infantry cannot disengage from it.
- **Weakness:** It has no reach and no area damage. It kills one target at a time. Iron Will is negligible against heavies (27 to 25) and does nothing against ability damage. A Human heavy (speed 104) can catch it. Its value falls off after L3 because War Cry stops changing the Grunt breakpoint.
- **Active, War Cry:** For 6 s its own hits deal +8. At L1 and L2 this turns a 3-hit Grunt or Footman kill into a 2-hit kill. That converts a lost 1v6 into a won one (scenario HS-1).
- **Passive, Iron Will:** -2 damage per normal hit taken.
- **When another order is better than War Cry:**
  - Against archers or workers the kill count is unchanged at L1 (HS-1c gives an identical result). Keep War Cry for the Grunt wave.
  - At low HP, retreat beyond 224 px and stay out of fights for 8 s to start regen (7 HP/s at L1). A War Cry cast while falling back is wasted.
  - Before contact, attack-move or hold the choke instead. War Cry runs on a timer, not on hits.
- **Counterplay for the opponent:**
  - Engage while War Cry is on cooldown. HS-1b gives a dead Vanguard with 2 Grunts left. HS-1a with War Cry ready gives a living Vanguard and 0 Grunts left.
  - Lead with heavies or archers so that the 6 s window hits 7-armor or 2-hit targets.
  - Do not try to retreat Grunts from an active War Cry. HS-1d shows that fleeing Grunts are caught and lose all 6.

### Pathfinder: ranged skirmisher and burst (Ranged scout)

- **Strength:** Range 158 out-ranges every classic archer (123 to 151). Deadeye gives 39 damage per shot, which kills a worker in 2 shots. Arrow Storm deals 6 x (24 - armor) at once, 126 against Grunts. It earns 3 XP per hit from safety, up to 18 XP from one full Storm without any kill, so it levels faster.
- **Weakness:**
  - It has 333 HP and armor 4. HS-2 shows that it dies alone to a Grunt dive.
  - **Storm radius 108 is shorter than its attack range of 158.** Using the ability means giving up its range advantage.
  - Storm damage never scales with level or upgrades and barely scratches heavies and Vanguards (17).
  - A Storm against nothing still spends 11 s.
- **Active, Arrow Storm:** An instant hit on the 6 nearest visible enemies within 108 px. Hidden enemies (fog state below 2) are never hit.
- **Passive, Deadeye:** +5 on every normal hit.
- **When another order is better than Arrow Storm:**
  - Hold it until 4 or more enemies are inside 108 px. HS-2 shows a first Storm on 1 target leaving the hero at 110 HP. Waiting for 4 leaves 198 HP and ends the fight 24 ticks sooner.
  - Against a worker line at range, keep shooting from 150 px. Stepping in to Storm exposes the hero for little gain.
  - When the nearest enemies are a heavy or a Vanguard, focus-fire with the army instead.
- **Counterplay for the opponent:**
  - Arrive staggered. A bait unit draws a premature Storm.
  - Put armored units at the front so the "6 nearest" hits them.
  - Keep archers at 110 to 150 px, outside Storm range but inside their own.
  - Dive it with fast melee once Storm is on cooldown.

## Seeded scenarios for HE-02 to HE-08

All three use `new Match()` (Ashford, Human vs Orc, no random start, progression off), which is deterministic without a seed. Running each set twice gave identical output. A probe script outside the repository produced the numbers below. The setup is precise enough to port as a Unity EditMode fixture:

- Delete every non-HQ unit.
- Set the origin to Human HQ (id 1) + (40, 120).
- Orc groups spawn on a 3-column grid with 12 px spacing (`x + (i % 3) * 12`, `y - 12 + floor(i / 3) * 12`).
- Step once, then give the orders.
- Every tick, each Human unit without a living target gets `attack` on the first living enemy.
- Run up to 1,200 ticks until one side is gone.

The `hero-ability` command is the only ability input.

| ID | Setup | Variant / policy | Expected observable result (`26400d6`) |
|---|---|---|---|
| **HS-1 Vanguard holds the line** (HE-03, HE-08) | L1 Vanguard at origin. 6 Grunts at +70 px, all ordered to `attack` the Vanguard. | a) War Cry when any Grunt is within 55 px | Cast tick 3. Vanguard alive 155/503 (reached L3), 0 Grunts left, end tick 222, XP 183. |
| | | b) War Cry on cooldown (`abilityReadyAt = tick + 200`) or never cast | Vanguard dead at tick 245 (maxHp 477, L2), **2 Grunts left**, XP 138. |
| | | c) Same as a) but 4 Orc archers instead of Grunts. Cast or not. | Identical both ways: alive 397/477, 0 left, end tick 136. War Cry is wasted. |
| **HS-2 Pathfinder Storm discipline** (HE-04, HE-07, HE-08) | Pathfinder at origin plus 3 Footmen at +30 px. 1 lead Grunt at +120 px and 5 Grunts at +130 px, all ordered to `attack` the first Footman. | Storm never | Pathfinder alive 99/385, 0 Grunts, 0 Footmen left, end tick 237. |
| | | Storm as soon as 1 enemy is within 108 px | First cast tick 4 on **1** target. Alive 110/385, end tick 225. |
| | | Storm when 4 or more are within 108 px (or all remaining) | First cast tick 11 on **4** targets. Alive **198/385**, end tick **201**. |
| **HS-3 Enemy reaction to War Cry** (HE-07, HE-08) | HS-1 setup. The Orc side chooses its response. | i) Stand and fight through War Cry | Same as HS-1a: Orc loses all 6. |
| | | ii) Withdraw on cast (move to origin + 260 px), re-attack when War Cry expires | Vanguard chases (86 > 80). Orc loses all 6. Vanguard 185/503, end tick 342. **Retreat is not a counter.** |
| | | iii) Commit while War Cry is on cooldown | Same as HS-1b: Vanguard dies with 2 Grunts alive. **This is the best observed Orc response.** It requires that the War Cry state be readable. |

Pass criteria for the Unity port: the same survivor, foes-left and ally-left counts. Hero HP and end tick should be within the movement-model tolerance set by the Architect, because Unity routing is simplified per AI-009. If the counts flip, that is a revise.

## Mobile adaptations for HE-06 (thumb control)

1. **A persistent hero button that does not depend on selection.** Phaser shows the ability button only when exactly one hero is selected (`src/client/main.ts:675-686`). "Find hero" lives in the HQ menu (README). In a fight with a group selected, a thumb user would need four taps or more. Proposed: one portrait button. Tap selects and centers the hero, a second control casts and long-press returns to the previous group. This is a **deliberate mobile adaptation**.
2. **Zero-target Arrow Storm.** In the reference this spends 11 s (`match.ts:400` sets the cooldown before targets are filtered). On touch, misfires are likelier. **Decision for the Architect:** either keep the reference and show "no visible enemy within range" before the tap, or reject a zero-target cast without spending the cooldown. Rejecting is a gameplay deviation and must be recorded. Either way, HE-06's "an unavailable ability explains why" applies.
3. **Storm radius preview.** The 108 px radius is smaller than the 158 px attack range. Show the radius ring and the count of enemies inside it (0 to 6) on the button before the cast. This makes the "wait for 4" decision readable.
4. **War Cry state is the counterplay signal.** Both sides need a readable active state (6 s) on the battlefield. Whether the enemy cooldown is visible is a decision for HE-06 and HE-07. Phaser snapshots carry `abilityReadyAt`/`abilityActiveUntil` on entities (`match.ts:2147`).
5. Treat four states as distinct: ready, active (Vanguard only), cooling down with seconds left, and fallen with the redeploy price. Rapid triple taps must cast once. The reference returns false on the second tap, as asserted in tests.

## Visible deviations and decisions

| # | Finding | Classification | Recommendation |
|---|---|---|---|
| D1 | The War Cry text says it boosts nearby allies (`main.ts:585` practice text, `game-guide.ts:55-56`). The code is self-only +8. `radius: 112` is unused for classic races. | Legacy text bug (code is truth) | Unity implements self-only +8 and describes it as "+8 damage to the Vanguard's attacks for 6 s". An allied aura is a **separate future proposal** and would change HS-1 and HS-3. |
| D2 | Reference AI never casts War Cry or Arrow Storm. `computer.ts:192-197` only casts `raceSkills`, which has no Human or Orc entries. It recruits a Vanguard unless its strategy is `counter` (`computer.ts:187-188`). | Reference gap | HE-07 must design hero casting rather than port it. Use HS-2 (target count) and HS-3 (timing) as the AI's legal-information rules. |
| D3 | README price and scaling are stale. Refund fallback is `{ gold: 225 }`. | Stale doc / save legacy | Use 460 + 80, +26 / +4. HE-05 decides whether Unity needs the 225 fallback. The Unity skirmish has no prototype-save import (AI-009), so probably not. |
| D4 | Town Hall level 3 gate under progression | Ruleset decision | The skirmish ruleset either includes the HQ upgrade or sets the hall to level 3. This is for the Architect in HE-02. |

## Dominant-choice risks (for HE-08 to measure)

1. **Pathfinder snowball.** Both heroes get 3 XP per hit, but the Pathfinder hits from 158 px, and a Storm adds 18 XP with no kill. Over identical fights it reached comparable or higher XP while taking less risk (HS-2). **Retest:** the XP of each hero after the same 60 s skirmish. Flag if the Pathfinder reaches the next level more than 20 s earlier on average.
2. **War Cry becomes a non-decision after L3.** At L3 the Vanguard already kills a Grunt in 2 hits, so War Cry changes no Grunt breakpoint and only shortens heavy kills by one hit. **Retest:** repeat HS-1a and HS-1b at XP 140. Flag if the outcome counts are equal.
3. **Storm on cooldown as a reflex.** If pressing Storm on cooldown were as good as waiting, there would be no choice. At `26400d6` waiting was better (198 vs 110 HP). **Retest:** HS-2. Flag if the difference in remaining hero HP drops below 10 %.
4. **The hero as a resource sink.** At 540 resources (about 7 Footmen) and 1 population, losing a hero is a 24 s and 540-resource swing. That is fine, but whether one hero is too good for 1 population is unmeasured. **Proposal:** a `scripts/ai-league.mjs` run with heroes enabled once D2 is resolved.

## Future proposals (not in scope)

Talents, mana, inventory, allied War Cry aura (D1), Storm scaling with level, a revive discount or respawn timer, and non-classic race hero skills. Each needs its own card.

## Checkpoint

### AI-032 / RTS Gameplay Expert

- Status: Done (document). Ready for Architect review.
- Files: created `docs/team/ai-032-hero-roles.md` only. No implementation, backlog or checkpoint edits.
- Checks: hero reference tests at `26400d6` gave 5/5 pass. A deterministic probe gave identical results on two runs. Damage table from `Match.hit`.
- Remaining: Architect decisions on D1 (text), D2 (AI design input), D4 (hall gate) and zero-target Storm (HE-06 item 2). There is no Unity counterpart to verify yet.
- Exact next action: the Architect records D1, D4 and the zero-target Storm decision, then dispatches HE-02 with HS-1, HS-2 and HS-3 as the fixtures it must keep portable.
