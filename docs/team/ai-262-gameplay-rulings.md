# AI-262: three gameplay rulings (RTS Gameplay Expert, 2026-12-17)

Read-only review. No code changed, nothing built or played. Evidence is source reading only; "unverified" notes where a fixture run would be needed. Paths: Unity oracle `unity/Assets/AshAndIron/Simulation` (U:), TS reference `src/` (TS:).

---

## Ruling 1: diagonal movement cost for the Quantum skirmish ruleset

**Question.** Hops (every 8-connected step costs 1) or octile (1000/1414, or 10/14) for flow fields on skirmish maps; does First Land stay hops?

**Evidence.**
- U:FirstMatchPath.cs:6-8 and :29-31: First Land routing is a breadth-first distance field, "One cell per step, 8-connected", every step (diagonal too) is one hop; a diagonal needs both orthogonal corner cells open; the goal-sign diagonal is tried first, then N, W, E, S, NW, NE, SW, SE (:13-15, :48-55), strict lower wins.
- U:FirstMatchTerrain.cs:25-27 and :196-271: every non-First-Land map also goes through a queue-based BFS (`t.Distance`, `t.NextStep`), so the oracle is hops on all six maps, not only First Land.
- U:FirstMatchSimulation.cs:806-812 (`Walk`): a unit advances exactly one cell each time `movement` reaches `Pace`, whatever the direction. A diagonal step therefore takes the same time as an orthogonal one.
- U:FirstMatchNav.cs:7 and :74, :101, :137: 1000/1414 octile A* exists, but its own header says "Not wired into movement yet". Grep shows no movement caller (the only reference is a comment in FirstMatchTerrain.cs:227 about `NearestOpen`).
- TS:src/server/navigation.ts:144-165: A* with Euclidean heuristic and `Math.SQRT2` diagonal cost, same corner rule (:163). TS units move in continuous pixels along the waypoint list (speed px/tick), so a diagonal really takes 1.41 times as long there.
- docs/team/ai-230-quantum-port-architecture.md section 3.2 assumed 10/14; the AI-235 checkpoint (same file, "Oracle costs are hop counts") already found this and left `NavCosts.Hops` as the parity setting and `Octile10` as an option, asking for a ruling.

**Options.**
- A. Hops everywhere in the skirmish ruleset. Bit-parity with the oracle BFS on all maps; no timing change; known quirk: diagonals are about 41 percent faster in real distance than orthogonal moves, so paths hug diagonals and staircase, and units cut corners across open ground faster than TS.
- B. Octile 10/14 field plus a per-step time cost (diagonal step needs about 1.41 times the `Pace` movement points). Truer to TS feel and shortest-real-distance paths. Breaks every movement pin, the First Land timing (AI-009 tick values) and the AI-161f matrix; requires a new `Walk` rule. Using octile for the field only (without the time cost) is the worst choice: paths would avoid diagonals that are in fact free, so units take longer-looking, "wrong" routes with no gain.

**Recommendation.** Option A for the skirmish ruleset and for First Land. Hops are the single cost model of the oracle on every map; octile is a separate future ruleset ("real-distance movement") that must change `Walk` timing together with the field, behind a ruleset flag, and is out of scope now. TS equivalence is by intent (shortest route, corner rule), not by tick: the oracle is already a cell-quantised adaptation, accepted by AI-036 and AI-009. Classification: deliberate adaptation. Effect on feel: open-ground diagonal marches are slightly quicker than orthogonal ones; chokepoint routing (First Land rows 11-14) is identical under both models because the passage is orthogonal.

**Exact rule text.**
> Skirmish and First Land pathfinding use hop-count cost: every legal step to one of the 8 neighbours costs 1, diagonal steps included, and a diagonal step is legal only when both orthogonal corner cells are passable. A unit moves one cell per `Pace` interval regardless of direction. The flow field is built with `NavCosts.Hops`. Step choice: the goal-sign step first, then N, W, E, S, NW, NE, SW, SE; the strictly lowest field value wins; if none is lower than the current cell the unit stays. `Octile10` and `FirstMatchNav` 1000/1414 are not used by movement in these rulesets. AI-230 section 3.2 "10/14" is superseded by this rule.

**Fixture lines that move:** none (no oracle change). Retest: AI-235 NavCore tests already prove hop-field equals oracle BFS on First Land and a copy on the other maps; keep that gate.

---

## Ruling 2: computer hero recruitment (Pathfinder)

**Question.** Should the Unity Human/Orc computer ever recruit a Pathfinder, when, per difficulty?

**Evidence.**
- TS:src/server/computer.ts:187-189: once army >= 8, workers >= 4, hall not training and no hero owned, train `strategy === 'counter' ? 'pathfinder' : 'vanguard'`. Difficulty does not enter the hero choice.
- TS:computer.ts:19: `computerStrategyFor(seed) = strategies[seed % 5]` with order balanced, rush, defensive, counter, expansion. Solo play passes it from the map seed (TS:src/client/solo-runtime.ts:50). So in TS about 1 map in 5 has a Pathfinder computer; difficulty (hard) only changes the ranged-unit mix (computer.ts:208 `counter` includes hard).
- TS:computer.ts:192-198: ability cast when an enemy is within max(radius,144) px.
- U:FirstMatchComputer.cs:78-81: Unity trains only Vanguard; the comment says "Pathfinder is the counter strategy, which Unity has not". U:FirstMatchComputer.cs:214-236 (AI-228): a Pathfinder already on seat 1 casts Arrow Storm with at least 3 eligible targets, so only the recruit path is missing. Open issue recorded in docs/team/codex-outbox.md AI-228 entry.

**Options.**
- A. Do nothing (Arrow Storm computer cast stays fixture-only). Weakest: matrix pins pass but players never meet the ability.
- B. Port the TS rule: add a computer `strategy` (seed % 5 by map seed, or the Unity map's seed) and recruit a Pathfinder when strategy is `counter`. Matches the reference exactly; strategy values other than `counter` only need to exist as a stored value now (rush, defensive and expansion modifiers stay out of scope).
- C. Difficulty based (Pathfinder on Hard). Not in TS: an invention, and it makes Hard a different army rather than a smarter one.

**Recommendation.** Option B. Pathfinder only when the computer's strategy is `counter`; same timing and gates as Vanguard (army >= 8, workers >= 4, hall idle, no live or queued hero), identical on Easy, Normal and Hard. The strategy is derived from the map seed as in TS, so a given map always plays the same way (replay-stable, no new random draw). Classification: legacy regression (missing reference behaviour). It changes pins on the maps where `seed % 5 == 3`, so schedule it with the AI-161f matrix re-pin, not alone. Not for First Land (fixed first match, AI-009/AI-211 pins stay on Vanguard).

**Exact rule text.**
> Computer strategy is `strategies[mapSeed mod 5]` with `strategies = [balanced, rush, defensive, counter, expansion]`, stored in the computer state and saved with it. In the hero recruit step (army >= 8 and workers >= 4 and hall queue empty and no live or queued hero for the team), the kind trained is `Role.Pathfinder` when strategy is `counter`, otherwise `Role.Vanguard`. Difficulty does not change the choice. First Land always uses Vanguard. Casting stays as AI-228.

**Fixture lines that move:** every `AI161F_MATRIX` pairing on skirmish maps whose seed mod 5 is 3 (hero kind, army timing, possibly outcome); the AI-228 `AI228_COMPUTER_HERO_CASTS` setup is unaffected (it places the Pathfinder directly). Add one fixture: counter-strategy computer reaches army 8 and trains Pathfinder; balanced trains Vanguard. Retest: `node scripts/ai-league.mjs . 100 normal,normal` is the TS reference for win rates only; the Unity measurable is "Pathfinder trained at the first tick the gates hold".

---

## Ruling 3: hero (and unit) spawn cell next to the Town Hall

**Question.** The hero sprite appears drawn over the Hall at spawn (docs/team/checkpoint.md:63, docs/team/ai-206-playtest-vs-ts-m16.md:101). Should spawn prefer the cell farthest from the footprint / on the rally side like TS?

**Evidence.**
- U:FirstMatchSimulation.cs:772-784 (`TrySpawnCell`): nearest free passable cell within 4 (`SpawnSearchCells`, :11), minimum squared distance, scanned y then x. For an occupied-free ring that picks the cell directly north `(x, y-1)`, 1 cell from the Hall, regardless of enemy side or rally. Oracle buildings occupy one cell, but the Hall sprite is larger, so a 1-cell offset puts a large hero (vanguard radius 15) on the Hall art. This is the AI-009 rule (docs/team/ai-036-ka02-rule-fixes.md:29).
- TS:src/server/match.ts:1237-1270 (`train`): slot angles `[0, 0.65, -0.65, 1.3, -1.3, 2.0, -2.0, PI]` at distance `bounds = buildingRadius + unitRadius + 16` px, x multiplied by `direction` (+1 Human, -1 Orc), first slot that `canStand` and has no unit within `radius + 4` wins. Hall radius is 30 (TS:src/shared/units.ts:42), hero 15, TILE = 32 (TS:src/shared/map.ts:4): bounds = 61 px, about 2 cells. First choice is straight toward the opponent's side (east for Human), then fans out. The unit is never on the building, and a rally order then moves it.
- No hero special case exists in TS: the rule is for every trained unit.

**Options.**
- A. Heroes only, oracle-wide. One-line pin change, fixes the reported overlap, workers and soldiers keep AI-009 cells.
- B. All trained units, oracle-wide, TS slots. Reference-true; moves every spawn-cell pin including AI-009 first-match values and AI-036 Barracks cells.
- C. A for the oracle (First Land stays AI-009-pure for the units already pinned) and B for the new Quantum skirmish ruleset, where there are no legacy pins.

**Recommendation.** Option C. In the Unity oracle apply the TS slot rule to heroes only (Hall `Vanguard` or `Pathfinder` rows); in the Quantum skirmish ruleset apply it to all land units from all producers. Ships keep the existing water search (:775). Classification: legacy regression for heroes (visible overlap, TS-true); proposed parity for the rest.

**Exact rule text (slot cell choice).**
> Facing = +1 if the producer's x is left of the map centre column (`producer.x < Width/2`), else -1 (equals Human +x, Orc -x on every shipped map). Offsets in slot order, with x multiplied by Facing: (2,0), (2,1), (2,-1), (1,2), (1,-2), (-1,2), (-1,-2), (-2,0). (These are the TS angles 0, 0.65, -0.65, 1.3, -1.3, 2.0, -2.0, PI at the 61 px Hall radius, rounded to whole cells.) The spawn cell is the first offset whose cell is passable and not occupied by a live unit or building; if all eight fail, fall back to the existing nearest-free search (`TrySpawnCell` as today). Applies to a trained hero (oracle) or to every trained land unit (Quantum skirmish). If no cell is free, the head waits at full work as today. The rally move (FirstMatchRally.Apply) runs after spawn unchanged.

**Fixture lines that move (oracle, option C).** Only assertions and pins that read a hero's spawn cell or position: hero-train fixtures (AI-186c hero abilities, AI-187 computer hero, AI-228 where a hero is trained rather than placed, the L1 journey hero line) and any pin hash after a hero spawns on a hall (the AI-161f matrix pairings where the computer trains Vanguard at army 8, so downstream timing of hero first contact may shift by 1-2 cells of walk, i.e. a few ticks). Worker, Footman, Grunt spawns do not move, so the AI-009 first match, AI-036 Barracks cells `(9,8) (8,9) (10,9)` and the 4th-worker check at FirstMatchFixtureVerifier.cs:9691 stay. The coder must run one fixture pass and list the exact moved lines (not enumerable from source alone; marked unverified). For the Quantum ruleset nothing legacy moves.

---

## One-line rulings

1. Skirmish and First Land use hop-count (all 8 neighbours cost 1, corner rule kept); octile is a future flagged ruleset that must change walk timing too.
2. Computer recruits a Pathfinder only under the TS `counter` strategy (map seed mod 5 == 3), same gates as Vanguard, no difficulty dependence, never on First Land.
3. Hero spawns on the first free TS slot cell (2 cells out, facing the map centre side, fan order given); oracle heroes only, all land units in the Quantum skirmish ruleset.

## Handoffs
- game-architect: record ruling 1 in AI-230 section 3.2 (supersedes 10/14) and set `NavCosts.Hops` for skirmish.
- game-coder: rulings 2 and 3 as one card each; ruling 2 with the AI-161f re-pin, ruling 3 with a one-pass fixture diff.
- game-playtester: after ruling 3, spawn a hero at each race's Hall on a small and a large Hall sprite and confirm the sprite does not overlap the Hall art (screenshot); after ruling 2, a counter-seed map reaches Arrow Storm in a normal game.
