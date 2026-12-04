# AI-035 Hero rule decisions

Owner: Game Architect. Input: [AI-032 hero roles](ai-032-hero-roles.md) and the 2026-12-04 Unity runtime review in [AI-017](ai-017-independent-round-review.md) (R17-U05, R17-U06), plus playtest finding 1 in [AI-016](ai-016-first-match-playtest.md) (scenario 1c). Plan cards: [HE-01](../../ash-iron-opgaveplan/kort/HE-01.md), [HE-02](../../ash-iron-opgaveplan/kort/HE-02.md). Date: 2026-12-04. Reference: Phaser source at `42e0785` (hero code unchanged since `26400d6`).

## Recommendation

1. **War Cry stays self-only (+8 on the Vanguard's own normal hits for 120 ticks).** Fix the Phaser text, not the code. No ally aura.
2. **The Unity skirmish ruleset fixes the hall level at 3**, the same as Phaser `progression: false` and `new Match()`. Heroes need a living HQ, the price, 1 population and the one-hero rule. There is no Town Hall upgrade chain.
3. **An empty Arrow Storm keeps the reference rule in the simulation.** A cast with zero targets is accepted and spends the 220-tick cooldown. The touch HUD does not submit a cast while its own target preview shows 0. This is a UI guard, not a rule change.
4. **R17-U05 and R17-U06 are fixed in AI-036.** They are not deviations. AI-009 and Phaser both specify the behaviour that Unity lacks.
5. **Tapping a hidden, last-known HQ stays a Move, as in the reference.** Do not add "reject with notice" or attack-move. AI-036 makes the Move stop outside hostile structures, and the U06 idle strike then hits the HQ once it is visible and in reach. The AI-016 scenario 1c expectation is revised.
6. **HE-02 becomes the proposed AI-038** (Game Coder, Opus / high). The Phaser text fix becomes the proposed AI-037 (Game Coder, Sonnet / low). The coordinator confirms both IDs.

Two items are product choices for the user (section 8). Neither blocks HE-02.

## 1. War Cry: self-only (decided)

**Verified facts.** The damage formula adds 8 only for the attacking Vanguard while `this.tick < abilityActiveUntil` (`src/server/match.ts:1964-1967`). `radius: 112` in `src/shared/heroes.ts:9` is never read for Human or Orc. AI-032 measured an allied Footman hit staying at 12 with War Cry active. The text promises an aura in two places: `src/client/main.ts:585` ("use War Cry to boost nearby allies") and `src/client/game-guide.ts:55` ("Temporarily increases nearby allies' attack damage."). No test under `tests/` asserts either string (searched for "War Cry", "nearby allies" and "Select Hero").

**Decision.** Keep the code. Correct the text in Phaser and in `README.md:71-73`, which also lists a stale 225 gold, +14 HP and +2 damage.

**Rationale.**
- Code is the behaviour reference. A code change would alter the Phaser reference, `match.ts` as the future online authority, and both measured scenarios HS-1 and HS-3. HS-1 is the reason War Cry matters: 3-hit Grunt kills become 2-hit kills.
- An aura raises open balance questions, such as stacking with Elf/Dwarf `hasAura`, radius readability on a phone, and Footman breakpoints (15 + 8 - 3 = 20 turns a 7-hit Grunt kill into 5). Each would need its own scenario.
- A text fix carries no behaviour risk and removes a false promise in the shipped browser build.

**Consequences.**
- Unity text: "War Cry: +8 damage to the Vanguard's own attacks for 6 s. Cooldown 13 s."
- Phaser text (AI-037): game guide "Adds 8 damage to this hero's own attacks for 6 s."; practice step "Select Hero and use War Cry to strengthen its own attacks." README hero numbers: 460 gold + 80 wood, +26 max HP and +4 damage per level.
- New portable fixture **HS-5** (see section 6) pins the self-only rule and the expiry tick.
- HS-1 and HS-3 are unchanged.

## 2. Hall level in the skirmish ruleset (decided for HE-02 to HE-08; follow-up is a product choice)

**Verified facts.** `hallLevel()` returns 3 when `settings.progression` is false (`match.ts:869-872`). `Match.start` turns progression on by default (`match.ts:176-178`). `unitTier` puts heroes at tier 3 (`economy.ts:186`). Under progression, level 3 needs two upgrades: 240 gold, 150 wood and 70 stone with Barracks and Smithy complete, then 480 gold, 280 wood and 150 stone with Range and Tower complete, taking 480 + 880 ticks (`economy.ts:177-180`, `match.ts:1056-1066`). The Unity simulation has only `BuildingKind { Barracks, Farm }` and `UnitKind { Footman }` (`Simulation/FirstMatchEconomy.cs:7-8`). AI-009 fixtures and the HS-1 to HS-3 generation both use `progression: false`.

**Decision.** The skirmish ruleset uses a constant hall level of 3. The hero tier gate is therefore always met, and "Upgrade your Town Hall to level 3 to recruit a hero." is unreachable in the skirmish. Recruitment is checked in this order: living, completed own HQ as producer; one-hero rule; price; population.

**Rationale.** The upgrade chain needs four building kinds that Unity does not have (Smithy, Range, Tower and the hall upgrade job). Adding them would double the scope of HE-02 and put the heroes behind economy work that the hero milestone does not test. Phaser has the same no-progression mode, so this is a supported reference configuration rather than an invention.

**Recorded deviation DV-2.** This differs from the default Phaser lobby path (`Match.start`, progression on). A hero can arrive as soon as 460 gold + 80 wood is banked, instead of after the hall chain.

**Consequences for fixtures.**
- HE-02 fixture: at skirmish start with funds, a hero order is accepted without any hall error, and the reported hall level is 3.
- First-land is unchanged. A hero order there is rejected as an unsupported kind, and the AI-009 fixtures stay byte-identical.
- HE-08 adds a pacing check: record the earliest legal hero spawn tick under the skirmish opening, and compare a hero-first opening with a Footman-first opening of equal cost. If hero-first wins every seeded run, open the product question P-2.

## 3. Empty Arrow Storm (decided: reference rule plus UI guard)

**Verified facts.** `match.ts:400` sets `abilityReadyAt = tick + 220` before filtering targets. Targets are enemies with squared distance ≤ 108² and `canSee` (fog state 2), sorted by distance and then by ID, at most 6 (`match.ts:404-409`). No reference test covers a zero-target cast.

**Decision.**
- **Simulation (unchanged):** a zero-target Storm is accepted, sets the cooldown, deals no damage and gives no XP. A second cast inside the cooldown is rejected with "Ability is on cooldown." and changes no state.
- **Touch HUD (HE-06):** the ability control shows a count from 0 to 6, computed on the last committed tick with the same predicate as the simulation and only from the player's own visible state. At 0 the control is in a "no target" state. A tap shows "No visible enemy within range." and submits nothing. At 1 or more, the tap submits the normal command. If every target leaves before the command applies on the next tick, the reference rule spends the cooldown. This race is accepted.
- **Enemy AI (HE-07):** never casts a Storm with a preview count of 0. Use the HS-2 thresholds.

**Rationale.** The problem is a misfire on touch, which belongs to the input layer. Changing the rule would either split the offline rules from the Node authority used for online play later, or require a change to `match.ts` and the Phaser reference. The guard uses only information the player can see, so it reveals nothing hidden.

**Recorded adaptation M-1 (UI only, not a rule deviation).** The touch client suppresses a cast that would hit nothing. Rule fixtures still assert the reference cost.

**Consequences for fixtures.** New portable fixture **HS-4**: in the rules, a zero-target Storm costs the cooldown. In the HUD logic, a tap at preview 0 issues no command. Rapid triple taps at preview 1 or more submit one command, and the second and third taps are rejected by the cooldown.

## 4. R17-U05 Orc think cadence (scheduled into AI-036)

**Verified facts.** AI-009 says "Think on tick 0 and every 20 ticks". It also says AI intents due at N apply before step N+1. The review reports that `Tick` increments the tick before `if(tick%20==0) ThinkOrcs()`, so the first think happens inside step 20 and Peons #8 to #10 stay idle for 20 ticks. I did not re-trace the line numbers myself.

**Decision.** This is a fix, not a deviation. When `tick % 20 == 0`, run `ThinkOrcs` and apply its intents before the step that advances the tick.

**Consequences for fixtures.**
- New runtime-driven fixture: after the first step, #8, #9 and #10 hold gather orders for gold, wood and stone. Thinks occur at ticks 0, 20, 40 and so on.
- Save at ticks 0, 19, 20 and 21, restore, and match the uninterrupted run. The schedule depends only on the tick, so the save format does not change.
- Orc economy milestones (first deliveries, War Barracks) move up to 20 ticks earlier. The first raid is still gated at tick ≥ 1600. Any recorded Orc milestone ticks in Playtester baselines must be re-recorded on the next frozen candidate. Fixture `Verifier :271` (Grunt HP after the first strike) is a duel and is not affected.

## 5. R17-U06 idle strike, strike while moving, hidden Attack target (scheduled into AI-036)

**Verified facts.** AI-009 (Fog, combat and result) says: "A combat unit that is idle may hit the nearest visible hostile already in range, resolving ties by lower entity ID. Move may strike in range without stopping or chasing." AI-009 (Move, attack, stop) says an Attack continues "until the target is dead or hidden. If hidden, move to the last seen position, then stop unless the target becomes visible before arrival", and "Stop clears the current order, including auto-attack, until the next accepted order." Phaser does all three: `match.ts:1537-1549` converts a hidden Attack to a move toward `lastTarget`, `:1551-1567` acquires automatically within reach, and `:1569-1571` lets a move order fire without pausing. According to the review, Unity runs `CombatTick` only for `Raid` and `Guard`.

**Decision.** Fix all three parts in AI-036. There is no deviation. Use the same reach predicate as the R17-U02 fix (base range + target radius), so that one function decides "in reach" for Guard, Raid, idle, Move and Attack. Part (c) follows the AI-009 wording: move to the last seen position and stop, and resume Attack if the target becomes visible before arrival. Strike-in-passing applies during that move. Phaser's attack-move conversion stays deferred, as AI-009 already says.

**Rationale.** Without (a), a Human group that the player parks dies to a raid without fighting back, which fails the playable-match goal and the AI-021 gameplay gate. Part (c) is a fog-fairness defect: chasing a hidden target uses hidden information. Part (b) costs little once the shared predicate exists.

**Consequences for fixtures (runtime-driven, as AI-036 already requires):**
- **U06a:** an idle Footman with a visible Grunt in reach strikes on its first ready tick without moving. With two Grunts at equal distance, it hits the lower ID. After Stop, it does not strike until a new order is accepted.
- **U06b:** a Footman on Move past a Grunt in reach strikes and keeps stepping along its route. Its position advances on the strike tick, and it does not chase afterwards.
- **U06c:** an Attack whose target becomes fog state 1 walks to the last seen cell, then becomes Idle. In a second branch, the target reappears before arrival and the Attack resumes.
- Playtester baselines for AI-016 runs that involve contact (for example scenario 1c, where the Footman was hit to 48 HP) will change and must be replayed on the AI-036 candidate.

## 6. Tapping a hidden, last-known HQ (decided: reference Move; AI-016 1c revised)

**Verified facts.**
- Phaser snapshots exclude enemies the side cannot see (`match.ts:782`). The Phaser tap resolver issues `attack` only on a picked visible enemy and otherwise issues `move` or `advance` (`src/client/battle.ts:828-840`). So in the reference, tapping where a now-hidden HQ stood is a Move.
- Unity also hides enemy buildings that are not in fog state 2, both in the world (`FirstMatchRuntime.cs:347`) and on the minimap (`:464`). It draws no remembered-structure ghost. Its current Move therefore matches the reference.
- The defect AI-016 observed is different: Footman #5 *reached* `(30,13)`, the HQ cell. AI-009 routes mobile units "with radius clearance from terrain and hostile structures", so a unit must never stand inside a hostile structure.

**Decision.** Keep tap-on-fog as Move. Do not implement either option the coordinator offered:
- **Reject with notice** would need a per-side memory of last-seen structure footprints in the state and the save, plus ghost rendering. Neither Unity nor Phaser has these, and rejecting on true occupancy would reveal hidden state.
- **Attack-move** is a new order type that AI-009 explicitly defers. It belongs with the group-control cards.

AI-036 adds one rule under R17-U09 (invalid move targets): a Move never enters a cell inside a hostile structure's footprint. It stops at the last free cell on its route and becomes Idle. Combined with U06a, a Footman sent to the last-known HQ walks there, sees the HQ, stops next to it and strikes it without a new order, using only visible information.

**Recorded deviation:** none. This matches the reference and AI-009.

**Consequences for fixtures.**
- New runtime fixture: with no Grunts present, Footman at `(14,13)`, HQ #7 hidden, Move to `(30,13)`. The order is accepted as Move and never as Attack. The Footman never occupies an HQ footprint cell. It ends Idle next to the HQ, and the HQ loses HP on the Footman's first ready tick in reach.
- `Issue("Attack")` on a hidden target stays rejected in fixtures. Normal input cannot reach that path, and this is by design.
- **AI-016 scenario 1c new expected result:** "Tap on last-known HQ: Move accepted toward the remembered position; no Attack order; the unit stops outside the HQ footprint and strikes once the HQ is visible and in reach; no HUD element shows hidden state before then."
- A future proposal for the AI-021 and AI-020 gates (not scheduled): draw dimmed remembered-structure ghosts in fog state 1. That would need its own card, save fields and the rejection-versus-Move question again.

## 7. Deviation and adaptation register

| ID | Kind | What differs from the Phaser reference | Accepted because | Fixture that pins it |
|---|---|---|---|---|
| DV-2 | Ruleset configuration | Skirmish hall level is constant 3 (Phaser `progression: false`), not the `Match.start` default with progression on | Unity has no Smithy, Range, Tower or hall-upgrade job; the HS scenarios use the same mode | HE-02 "hero accepted at start without hall error" |
| DV-3 | Save legacy | No `{ gold: 225 }` refund fallback for a hero queue entry without `heroCost`. Such an entry fails save validation. | Unity imports no prototype saves (AI-009) | HE-02 cancel/refund fixture and save-validation case |
| M-1 | Touch UI only | The HUD does not submit an Arrow Storm at preview count 0 | Prevents touch misfires without changing rules or the online authority | HS-4 (HUD part) |
| T-1 | Text only | Unity and corrected Phaser text describe War Cry as self-only | Code is the reference | HS-5; AI-037 diff |

Not deviations: War Cry self-only, a zero-target Storm spending its cooldown in the rules, the U05 and U06 fixes, and tap-on-fog Move.

## 8. Product choices for the user (recommendation only)

- **P-1 Allied War Cry aura.** The text promised it, and players of this genre may expect it. It would change the Phaser reference and server, HS-1 and HS-3, and need new balance scenarios. **Recommendation: no for now.** Revisit after HE-08 if dominant-choice risk 2 (War Cry stops mattering after L3) is confirmed, because an aura is one possible fix.
- **P-2 Town Hall progression in the skirmish.** **Recommendation: no until HE-08 shows a hero-first opening dominating.** If it does, the cheaper option is a light gate (for example, a completed Barracks) rather than the full hall chain.

## 9. HE-02 brief (proposed AI-038)

- **Plan card:** [HE-02](../../ash-iron-opgaveplan/kort/HE-02.md). **Owner:** Game Coder. **Model / effort:** Opus / high. This is the first entry into the separate skirmish ruleset and spans the simulation, queue, save and HUD. If AI-031 (SL-01) has already landed the skirmish entry, Sonnet / high is enough.
- **Dependencies:** KA-05 (a logged full touch match is the entry ticket, as the card says), HE-01 / AI-032 (Done), AI-035 (this record), AI-036 (merged, because it owns `FirstMatchRuntime.cs` and the shared reach predicate). Keep one writer on `FirstMatchRuntime.cs` and the scene. Coordinate with AI-031: whichever lands first defines the skirmish ruleset entry and its state model, and the other extends it.
- **Ruleset boundary:** heroes exist only in the skirmish ruleset. First-land and the AI-009 fixtures stay byte-identical, and the existing `FirstMatchFixtureVerifier` must still pass unchanged.
- **Geometry decision:** skirmish positions and distances are integers in reference world units (1 unit = 1 Phaser px, 1 tile = 32). The HS radii (55, 70, 108, 120, 130, 224 and 260 px, and the 12 px grid) then port unchanged. The first-land cell model is not changed.
- **Scope (recruitment only):**
  - Vanguard or Pathfinder chosen independently per side at the HQ.
  - 460 gold + 80 wood, 480 ticks, 1 population reserved at enqueue.
  - One-hero rule ("You can only have one active or queued hero.").
  - Price locked in the queue entry (`heroCost`), cancel refunds that cost, producer destruction releases the reservation without refund (AI-009).
  - DV-2 hall rule and DV-3 save rule.
  - Spawn follows the AI-009 spawn search.
  - Final stats on spawn: Vanguard 451 HP / 43 damage / armor 7 / range 30 / speed 86 / cooldown 18 / radius 15. Pathfinder 333 / 34 / 4 / 158 / 87 / 18 / 13, ranged.
  - HUD: price, choice, queue state and the rejection reason, with frequent controls ≥ 48 dp per AI-023.
  - Abilities, XP, regen and redeploy are out of scope (HE-03, HE-04, HE-05). The entity must still carry `experience`, `abilityReadyAt` and `abilityActiveUntil`, saved with default values, so that HE-03 to HE-05 do not change the save shape again.
- **Acceptance fixtures (EditMode, runtime-driven where the runtime is involved):**
  1. Each side recruits a different hero independently. Bank −460 gold / −80 wood, population reserved, spawn at tick +480 with full stats.
  2. A second hero order while one is alive or queued is rejected with no state change.
  3. Cancel before spawn refunds the locked `heroCost` and releases the population.
  4. Save with a paid hero queue, restore and run: exactly one hero spawns, on the same tick as the uninterrupted run. A save entry without `heroCost` fails validation (DV-3).
  5. Skirmish start: hall level 3, hero accepted (DV-2). First-land: hero order rejected and AI-009 fixtures unchanged.
  6. **Portability harness:** a fixture builds the HS-1 and HS-2 start states from the AI-032 setup (delete non-HQ units, origin = Human HQ + (40, 120), Orc 3-column grid with 12 px spacing, hero XP and `abilityReadyAt` settable). It asserts positions and stats only. Combat outcomes belong to HE-03 and HE-04.
  7. One recruitment through the HUD, recorded by the Playtester on the frozen candidate.
- **HS scenarios that must be portable fixtures (owners):**

| ID | Must port as a fixture | Owner card |
|---|---|---|
| HS-1a, HS-1b, HS-1c | Yes | HE-03 |
| HS-2 (never / first enemy / ≥ 4 enemies) | Yes | HE-04 |
| HS-3 ii (withdraw on cast) | Yes | HE-07 (HE-03 may add it early) |
| HS-3 i, HS-3 iii | Aliases of HS-1a and HS-1b; assert by reference, no separate setup | HE-07 |
| HS-4 zero-target Storm (rule plus HUD guard) | Yes, new | HE-04 (rule), HE-06 (HUD) |
| HS-5 War Cry self-only: Vanguard L1 hits a Grunt for 48 on ticks cast … cast+119 and for 40 at cast+120; an allied Footman hit stays 12 while War Cry is active | Yes, new | HE-03 |

- **Port tolerance (binding for HE-03, HE-04, HE-07 and HE-08):**
  - Exact: winning side, hero alive or dead, enemies left, allies left, hero level at the end, and the target count of the first Storm in each HS-2 policy.
  - Hero HP at the end: within ±10 % of that hero's final max HP.
  - End tick: within ±25 % of the reference.
  - Relations that must hold in Unity:
    - HS-1c gives identical results with and without the cast.
    - In HS-2, HP(wait for 4) − HP(first enemy) ≥ 10 % of max HP, and the "wait for 4" run ends earlier.
    - In HS-3 ii the Orc side loses all 6, and the run ends later than HS-1a.
  - Two runs must give identical markers.
  - A flipped count is a Revise. A breach of tolerance alone is a Reviewer note, unless a relation fails as well.

## 10. Prioritized IDs

| ID (proposed) | Owner | Dependencies | Acceptance |
|---|---|---|---|
| AI-036 (existing) | Game Coder, Opus / high | AI-025 hand-back, this record | Add U05, U06a-c and "Move stops outside hostile structures" with the fixtures in sections 4 to 6. Then the Playtester replays AI-016 1c with the revised expectation, and HQ victory. |
| AI-037 | Game Coder, Sonnet / low | None (does not touch `sprites.ts`, `FirstMatchRuntime.cs` or AI-034 files) | `main.ts:585`, `game-guide.ts:55` and `README.md:71-73` text matches section 1. `npm run check`, `npm test` and the hero tests pass. No change under `src/shared` or `src/server`. |
| AI-038 = HE-02 | Game Coder, Opus / high | KA-05, AI-032, AI-035, AI-036; coordinate with AI-031 | Section 9 fixtures 1 to 7 |
| HE-03 / HE-04 / HE-05 / HE-06 / HE-07 / HE-08 | Unmapped | HE-02 | Use the section 9 port table and tolerance, M-1 for HE-06 and the DV-2 pacing check for HE-08 |

## Open questions

- AI-031 versus AI-038 order: which card creates the skirmish ruleset entry. My recommendation is AI-031 first if large battles start before heroes, otherwise AI-038 creates a minimal entry.
- Whether the coordinator wants user confirmation before AI-037 edits Phaser client text. It is behaviour-neutral, but it is a Phaser change.

## Validation

- Read: AI-032, the AI-017 2026-12-04 section (U05, U06), AI-016 scenario 1c, AI-009 rules (Move/Attack/Stop, combat, Orc opponent, recruit), cards HE-02 to HE-08, KA-05 and SL-01.
- Source checks run: `match.ts:388-412, 869-872, 1056-1066, 1176-1180, 1528-1571, 1960-1967`; `economy.ts:177-187`; `heroes.ts`; `main.ts:585`; `game-guide.ts:50-57`; `battle.ts:820-840`; `README.md:68-73`; `FirstMatchEconomy.cs:6-8`; `FirstMatchRecruitment.cs`; `FirstMatchRuntime.cs:347, 462-466`; a grep of `tests/` for the War Cry strings.
- Not run: no tests, builds or Unity checks. This record is decisions only. The U05 line references come from the AI-017 review and I did not re-trace them.

## Checkpoint

### AI-035 / Game Architect
- Status: Done
- Completed: Decided War Cry scope, the skirmish hall level and the empty Arrow Storm rule. Added the decisions for R17-U05, R17-U06 and the hidden last-known HQ tap. Wrote the HE-02 brief with the port table and binding tolerance.
- Decisions and files changed: created `docs/team/ai-035-hero-rule-decisions.md` only. Decisions: War Cry self-only plus a text fix (AI-037); hall level constant 3 (DV-2); no 225 refund fallback (DV-3); zero-target Storm keeps the reference cost with a HUD guard (M-1); U05 and U06 fixed in AI-036; tap on fog stays Move and stops outside hostile structures; integer px geometry in the skirmish. P-1 and P-2 are left as product choices for the user.
- Validation and results: source reads only, listed above. No tests run.
- Remaining work or blockers: the coordinator confirms AI-037 and AI-038 and adds the section 4 to 6 items to the AI-036 brief. The AI-031 versus AI-038 order for the skirmish entry is open. P-1 and P-2 are for the user and not blocking.
- Recommended effort for next assignment: AI-036 high (Opus); AI-037 low (Sonnet); AI-038 high (Opus).
- Exact next action: the coordinator appends sections 4 to 6 (U05, U06a-c, Move stops outside hostile structures, revised 1c expectation) to the AI-036 brief and dispatches it when AI-025 hands back. AI-037 can be dispatched now.
