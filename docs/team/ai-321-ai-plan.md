# AI-321: computer AI and unit AI plan (2026-12-22)

Read-only audit of `main` 6c25e8d. References: Phaser `src/server/computer.ts` and `match.ts` (truth), AI-009 first-land script, WC3 for feel only. PvP rule: no cheats, the computer issues the same commands a human can. AI-320 (worker combat, auto-acquire, leash, retaliate; branch `c/ai-320-worker-combat-autoattack`) is treated as landing and is not repeated here. Codex's Quantum port (`codex/integration-20261219`) copies sim rules, so every sim card below needs a Quantum twin card and a P1 replay.

## Current state: computer AI (`FirstMatchComputer.cs`, `FirstMatchDifficulty.cs`, ThinkComputer)

| Area | Unity today | Gap or dumb behaviour |
|---|---|---|
| Modes | First-land: AI-009 script (1 Barracks, 3 to 4 Blades, waves of 2 to 3 at 3600/2400 ticks). Skirmish: byte-faithful Phaser port, think every 20 ticks (Easy 40). | Two code paths. First-land AI is a fixed script. |
| Macro | Fixed worker target 4/4/5 (+1 advanced or Undead), fixed worker split (gold, wood, stone, gold, rest gold), one builder (newest worker), fixed `BuildOrder` offsets, farm only when pop-capped (slack 1/1/3). | Never adapts to bank. Floats resources, no expansion, no worker count scaling past 5. Gets supply-blocked then builds a farm (reactive). |
| Difficulty | Knobs: think cadence, first-wave tick, wave size, guard count, queue depth, farm slack, worker preference (Hard). | Changes timing and size only; Easy/Normal/Hard make the same decisions. Not "decision quality". |
| Composition | Fixed mix arrays (Blade,Blade,Polearm / Ranged,Ranged,Marksman), ranged ratio 1 in 3, Hard 1 in 4 vs seen heavy, Polearm vs seen heavy, siege vs 2+ towers, one hero at army 8. | Reads only seen heavy and towers. No reaction to player air/ranged/hero mix. |
| Attack timing | Wave leaves at `nextAssault` when reserve >= guard+4, size 5/7/10; next wave after interval (Easy/Normal also 90 s rest after wave dies). | Time-driven, not strength-driven. Sends into a bigger army. Waves never reinforced or recalled. |
| Targeting | Advance to nearest seen enemy worker (rush/Hard) else HQ; units attack nearest combat within 3 cells (Raid). | Walks past towers and buildings; ignores ranged/low-HP priority. Hard worker raid is "nearest worker at any distance" (marches into the army). |
| Retreat | Only Elf pulls units under 35 percent HP home. Others fight to death. | No retreat on losses, no regroup. |
| Home defence | Idle reserve answers a seen intruder within 7 cells (workers excluded), CallDefenders; guard count. | Ignores worker harassment (AI-320 helps workers only). Defence is not pulled back from a wave that is losing. |
| Abilities | Cast when enemy within max(radius,144 px); hero cast fixtures (AI-228). | OK, no target quality (no clump check except Arrow Storm). |

## Current state: unit AI (player's units)

| Area | Unity today | Gap vs WC3 feel |
|---|---|---|
| Idle | Idle/Guard units strike only what is already in reach (`StrikeInReach`/`AutoTarget`). CallDefenders: idle combat within 8 cells take "Defend" on an attacker (80-tick timer, 11-cell leash). | No acquisition range: an idle unit with an enemy 4 cells away stands still. AI-320 owns this. |
| Target selection | `AutoTarget` = smallest edge separation, ties lower id (matches Phaser). Advance/Raid acquire nearest combat within 3 cells. | No priority (ranged/casters/low HP before tanks; units before buildings). Same nearest rule for 20 units means all pick differently-ranged targets. |
| Focus / overkill | Explicit Attack order focuses one target. Auto-acquire is per unit. After a kill the unit goes Idle (`order = Idle` at kill). | No re-acquire after a kill: the group stops until the next order. Arrows already in flight still land on corpses (overkill waste). |
| Ranged | Ranged attack from reach, missiles with flight time. | No kiting and no holding range when a melee closes. Ranged chasing a target walks into melee reach. |
| Workers | AI-178 retaliate (4 dmg when adjacent), Gather, Build, Repair orders. | No flee, no auto-return to work after a fight, no auto-repair, no idle-worker nudge. AI-320 covers combat. |
| Group move / formation | AI-310 smoothness, slot assignment for group orders (nearest unit takes nearest slot), passage hold, crowd spread (presentation). | No path separation, no speed matching (fast units outrun slow), no formation keeping on advance. |
| Stuck | Passage hold and pace; waiting pursuer "closes and waits" for a free reach cell. | No explicit stuck timeout and repath; Phaser keeps `blockedTicks`. Unverified on device. |
| Target dies / lost | Attack on a hidden target walks to last seen cell (AI-093); Defend ends Idle in place. | Idle at the kill spot, not back at the anchor or continuing an attack-move. |
| Stances | None. Only Idle, Move, Advance, Attack, Hold via Stop. | No aggressive / defensive / hold. |

## Card list (AI-340 onward)

Pins: S = sim (changes pins, needs a Quantum twin and a P1 replay), P = presentation only. Every sim card gets its own fixture (deterministic, name the pin) and re-pins only the listed lines.

**Unit AI**

- **AI-340 Smart target priority (S).** Auto-acquire, Advance, Raid and Defend rank candidates by class first (attackers able to hit back, ranged/caster, melee, worker, structure), then separation, then lower HP, then id. Fixture: 2 Footmen and a Peasant vs an Archer and a Grunt in reach pick Archer, Grunt, Peasant. Depends on AI-320 (shared acquire function) and Quantum twin.
- **AI-341 Re-acquire after kill, no overkill (S).** On a kill the unit takes the next target in reach or leash, else resumes the Advance/anchor. Arrow launch skipped when the target's pending damage already covers its HP. Fixture: 4 Archers vs 3 Grunts, fewer wasted arrows (count) and no Idle gap longer than 1 tick between kills. Depends on AI-320 and AI-340.
- **AI-342 Ranged hold range (S).** Ranged units strike from max reach and do not step into melee reach of an acquired target; on Advance they stop at reach not at the target. Fixture: Archer vs Grunt with a Footman screen, Archer distance to target stays >= reach-1 cell. Depends on AI-320 leash.
- **AI-343 Leash-bound chase (S).** Auto-acquired targets that flee are chased only to the leash (AI-320 value), then the unit returns to its anchor. Fixture: Grunt flees, chaser stops at the leash and returns in N ticks. Depends on AI-320 (do not start before it merges).
- **AI-344 Worker flee and auto-return (S).** Workers flee from non-adjacent ranged/melee threats toward the Hall (opt-in per worker via a "Flee" toggle), then resume the saved job when no enemy is within 6 cells. Auto-repair of an adjacent damaged building by an idle worker. Fixture: raid on a mine, workers return to Gather, deposit count. Depends on AI-320.
- **AI-345 Stances: Aggressive, Defensive, Hold (S+P).** Three buttons on the existing command card (reuse Stop/Hold slot); Aggressive uses the AI-320 acquire, Defensive only retaliates and defends, Hold never moves. Fixture: each stance reacts correctly to one enemy at range 5. Depends on AI-320; UI part is Presentation and goes to the HUD owner.
- **AI-346 Group speed matching and path separation (S).** Group Move/Advance moves at the slowest member's speed until arrival and spreads on adjacent lanes. Fixture: Footman+Knight+Archer arrive within 3 ticks of each other. Independent of AI-320.
- **AI-347 Stuck detection and repath (S).** Port Phaser `blockedTicks`: after N blocked ticks, repath or step aside. Fixture: two groups swap through rows 11 to 14 without deadlock. Independent.

**Computer AI**

- **AI-348 Macro scaling by difficulty (S).** Worker target from the income and base count; bank-aware build and train (spend rule, proactive farms 1 supply ahead). Easy floats resources and builds farms late, Hard spends to near zero. Fixture: replay at ticks 3600/7200 compares Normal and Hard workers, bank, supply blocks (count). No resource bonuses.
- **AI-349 Army composition reading (S).** Composition mix from the player's seen army (ranged, heavy, heroes, casters), within the existing race tables. Fixture: player masses Archers, computer adds Footmen/Knights; asserts the train sequence.
- **AI-350 Wave logic by strength (S).** A wave leaves when army strength (HP x damage sum) beats the seen defence by a margin set by difficulty, with a timer fallback; reinforce a live wave; cap at wave size. Fixture: skirmish where the player has 12 units vs 6, no wave leaves; with 4 it leaves.
- **AI-351 Target priority for waves (S).** Wave objective order: nearest worker group in reach, ranged, undefended Barracks/Farms, then HQ; towers avoided unless siege. Depends on AI-340 (shares the class ranking).
- **AI-352 Retreat and regroup on losses (S).** A wave below 40 percent of its starting strength, or a wounded unit under 25 percent, retreats to the rally cell; a retreating wave rejoins reserves. Fixture: forced loss ratio triggers retreat in 1 think. Applies to all races, not only Elf.
- **AI-353 Base defence pull-back (S).** Defence considers worker harassment and recalls a distant wave when the Hall is hit by a force bigger than the home guard; towers are included in the response. Fixture: second force at the Hall at tick T.
- **AI-354 Difficulty as decision quality (S).** Replace stat knobs by decision knobs: Easy reacts to threats late (think 40 ticks, no composition reading, no retreat), Normal reads composition and retreats, Hard also uses multi-pronged waves and focus. Fixture: three replays against a scripted player, each difficulty's decisions logged. Depends on AI-348 to 335.
- **AI-355 AI league regression (P).** Playtest harness running Easy/Normal/Hard against each other and the Phaser `ai-league.mjs` baseline (win rate bands) after each computer card. Tool only, no pins.

## Biggest player-felt gain first

1. **AI-341** (with AI-340): units that continue fighting after a kill and prefer real threats. Today the group stops after each kill and the player must re-order.
2. **AI-350**: waves that attack on strength and not on a clock, so the computer is neither suicidal early nor passive.
3. **AI-352**: retreat and regroup, which makes defeat of a wave feel earned and stops free kills.

Land AI-320 first; AI-340/323/324/325 then share its acquire function. AI-346/329 are independent and can run parallel (max 2 Unity agents at once).
