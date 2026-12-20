# AI-301 Hero customisation: design (design half)

Status: proposal for user decision. No code changed. Date: 2026-12-20. Author: RTS Gameplay Expert.
Constraints: PvP first (room-code friend matches now, ranked later), no pay-to-win, no ads, original content only (Warcraft III is a clarity/style reference only), deterministic Quantum sim, portrait mobile.

## 1. Where heroes stand today (evidence)

| Fact | Source |
|---|---|
| Two hero kinds per race: Vanguard (melee) and Pathfinder (ranged). Five races: human, orc, dwarf, elf, undead. | `src/shared/heroes.ts`, `race-rules.ts` |
| One hero per team at a time (`hasHero` blocks a second, including a queued one). Recruited at the Town Hall; the computer picks Pathfinder on `counter` strategy (AI-264). | `heroes.ts:21`, `ai-262-gameplay-rulings.md` |
| One fixed active skill per hero, no choice: War Cry, Arrow Storm (Human/Orc); Stoneheart Aura, Siege Command (Dwarf); Windstride, Moonshot (Elf); Grave Might, Grave Chill (Undead). Plus a fixed passive for classic heroes (Iron Will, Deadeye). | `heroes.ts:8`, `race-rules.ts:35` |
| Levels 1-5, XP thresholds 0/60/140/240/360, +26 HP and +4 damage per level. XP: 3 per hit, 10/24/36 per worker/unit/structure kill within 7 cells. Out-of-combat regen 1.5%/s after 160 ticks. | `heroes.ts`, `FirstMatchHeroes.cs` |
| XP is kept per team and hero kind and survives death; a replacement spawns at the old level. | `FirstMatchHeroes.cs:6`, `match.ts` heroExperience |
| Unity: Phaser parity of the above in the slice sim (AI-186, AI-161d). Quantum port: heroes/XP/corpses AI-244, abilities AI-245, computer casts AI-228/AI-247. Backlog HE-01..HE-08 cover roles, recruitment, ability input; HE-08 is still the open "Town Hall progression" question. | `backlog.md`, `ai-230-quantum-port-architecture.md:164` |

Gap: heroes are an interchangeable stat stick with one button. No player expression, no identity, no reason to care about the same hero tomorrow. The design below keeps all current numbers as the "Standard kit" so nothing regresses.

## 2. Recommendation in one table

| Topic | Recommendation |
|---|---|
| Roster | Player owns **named heroes**, up to 3 per race (15 total), each = race + archetype + name + cosmetics + saved loadout + mastery. |
| Brought to a match | **1 hero** in wave 1 (matches today's rule). Wave 2: bring 2, field 1 at a time, second unlocked by Town Hall upgrade (resolves HE-08). Never more than 2 on the field. |
| Pre-match | **Loadout**: signature skill (fixed) + 3 of 6-skill pool + 1 talent of 4 + 1 relic of 4. All sidegrades. |
| In-match | Levels 1-5 as today. Skill points at levels 2-5 (4 points). Live choice: learn a loadout skill, or rank up one. Cannot max everything. |
| Between matches | **Horizontal only.** Mastery levels per hero unlock *options and cosmetics*, never stats. Every match starts at level 1, 0 XP. |
| Ranked | All gameplay options available by a fixed, short play gate (see 5); no persistent power. Normalised by construction. |
| Monetisation | None that touches heroes' power. Cosmetics only if ever. |

## 3. Hero roster model

- **Hero profile** (client + later server): `heroId`, race, archetype id, name (validated, 16 chars), portrait/banner cosmetic ids, 1-2 saved loadouts, mastery XP.
- **Slots**: 3 per race. New players start with the two classic heroes (Vanguard, Pathfinder) unlocked for their race and one empty slot (create = pick archetype + name). This is the "set up yourself" moment and costs no power.
- **Per match**: pick a hero in the lobby after race selection. Room-code friend match: host may set "Standard kits only" (default off) and "Heroes: 0/1/2". Computer opponents use Standard kit.
- **On the field**: 1 hero at a time. Wave 2 adds the second hero via Town Hall level 2 (Keep) at +cost; the two must be different archetypes. Rationale: two heroes double the touch control load (selection, two ability bars); do not ship before single-hero UX is validated on phone.
- **Death and revive**: keep today's rule (XP and skill ranks persist through death; you retrain at the Town Hall). Proposed first-pass tuning: revive cost = base + 40 gold per level, revive time = 30 s + 5 s per level, revived with all skill points intact and cooldowns reset. Escalating cost deters hero suicide plays and bounds snowballing. Needs fixture check against `balance-*.mjs`.
- XP storage moves from "per team and kind" (`xp[team*2+role]`) to **per hero entity id** (needed for a roster; with one hero per team per match this is behaviour-identical). Save block version 1 -> 2.

## 4. Pre-match setup (loadout)

| Slot | Choices | Notes |
|---|---|---|
| Signature | Fixed per archetype (the existing skill: War Cry, Arrow Storm, ...). Learned at level 1, rank 1. | Guarantees identity and recognisable counterplay. |
| Kit skills | Pick **3 of 6** from the archetype pool (the pool in section 7 has 5 + signature; "6 skills" = signature + 5, see note). | Locked at match start. |
| Talent | 1 of 4 passives, always on from level 1, small (about 5-8% effects). | e.g. +8% max HP, +10% move speed out of combat, XP +10% from kills but no XP from hits. |
| Relic | 1 of 4, carried item with one passive. | Sidegrades with a cost: e.g. +10% damage / -10% max HP. Not consumed, not found, not bought in match. |

Rules to keep it fair and readable:
- Every option must have a real drawback or niche; no strictly dominant pick. Exit test: in the AI league, no single option > 60% pick-weighted win rate (retest with `ai-league.mjs` once computer can use loadouts).
- Loadout is **chosen blind** and **revealed at hero spawn** (shown in a tiny skill strip on the enemy hero's info card). Information is symmetric in-match, veterans do not hide behind a menu.
- "Standard kit" button always present = signature + first 3 pool skills + default talent, reproduces current Phaser numbers. New players press one button.
- Presets: 2 saved loadouts per hero, switchable in lobby before Ready.

## 5. Between-match progression and PvP fairness

Compared options:

| Option | Pros | Cons | Verdict |
|---|---|---|---|
| A. Persistent stats/levels | Strong attachment | Pay-to-win-by-time, veterans crush newcomers, ranked needs normalising, matchmaking pain | Reject |
| B. Unlocks are sidegrades, gated by play | Attachment + variety; gate is time not money | Veterans know more options (information edge); newcomers locked from options | **Recommend, with a short gate** |
| C. Purely cosmetic | Fully fair | Heroes do not "develop" in a gameplay sense; weaker answer to the request | Fallback and complement |

**Recommendation: B + C.**
- **Hero mastery** (per hero, levels 1-10): earned by XP the hero gains in any completed match (win or lose, capped per match so stalling gives nothing; computer matches count at 50%).
- Mastery unlocks, in this order: pool skills 4-5 (mastery 2 and 4), talents 2-4, relics 2-4 (mastery 3, 5, 6), then cosmetics: portrait frames, banner, victory pose/emote, title, ability effect colour tint (clear-readability palette only) (mastery 7-10).
- Hero **never** gets more HP, damage, cooldown reduction or XP from mastery. A mastery-10 hero and a new hero with the same loadout are identical in the sim.
- **Ranked**: all skills/talents/relics are usable by anyone whose hero has reached mastery 4 (about 8-12 matches); below that, the unlocked set is a strict subset. This is the one asymmetry we accept; it is a *learning ramp*, the unlocked set is always viable. Alternative if the user prefers purity: everything unlocked from the start in ranked and friend matches, mastery is cosmetic only (option C). Decision requested.
- **Friend/room-code matches**: optional "Open kit" (all unlocked, for fairness between a veteran and a new friend) and "Own kit" (what each owns). Default Open.
- **Determinism and cheating**: the sim reads only the **match setup record** (hero archetype id, skill ids, talent id, relic id, content version hash), submitted at lobby lock and echoed to both clients. It never reads the profile. Validation (is this loadout owned?) happens outside the sim: in friend matches by the host client (trust-based, acceptable), in ranked by the server later. Profile storage v1: on device (open question).
- No purchasable XP, skills, relics or slots. No ads. Cosmetic purchases, if ever, are a separate decision.

## 6. In-match development

- Levels, XP sources, thresholds: unchanged (60/140/240/360). Level 5 stays the cap; 5 levels keeps the whole game inside a 10-15 minute portrait match.
- **Skill points**: one at each of levels 2, 3, 4, 5 (4 points). Level 1 grants the signature at rank 1.
- A point can: **learn** a loadout kit skill at rank 1, or **rank up** a known skill to rank 2 (strengthens numbers about 40%, adds one rider such as a larger radius or extra target). Ranks above 2 do not exist.
- Total spend options (signature + 3 kit skills, 2 ranks each = 8 ranks) vs 4 points: forced focus, which is the real choice: wide (learn all kit skills) or deep (rank signature twice).
- Live decisions: which skill to learn first (are you pushing, defending, fighting a ranged or melee opponent), and when to rank up. A visible "points available" badge on the hero card; unspent points are never lost.
- Level-up HP/damage bonus as today (+26 HP, +4 damage); the revive and XP-retention rule as in section 3.
- Anti-snowball: kill XP stays proximity-based; a hero 2+ levels above the killed enemy hero gives -50% hero-kill bonus (new, only counts for hero victims; there is no hero-kill XP today, add 40 XP base for killing an enemy hero, scaled by level difference, rough). Revive cost escalation (section 3). Max level cap.

## 7. First content set (rough first-pass numbers)

Units: ticks at 20 Hz (20 ticks = 1 s), radius in Phaser px as today (32 px = 1 cell). "Rank 2" adds about +40% to the main number plus the rider. Signature skills are today's skills at today's numbers. All other names and effects are original. Pool = signature + 5 kit skills (pick 3 of the 5 in the match; "6-9 skills" = 6 per archetype here, 12 per race; a wave-2 third archetype per race is listed at the end).

Types: A = active, P = passive, Z = ground zone. Cooldown (cd) in seconds.

### Human

| Archetype | Role | Skills (type, first-pass numbers) |
|---|---|---|
| Warden (Vanguard) | Frontline, rally | **War Cry** (A, +8 dmg 6 s, cd 13, today). Rallying Horn (A, allies in 112 px +15% move 5 s, cd 16). Brace (A, self -30% damage taken 4 s, cd 14). Shoulder Charge (A, dash 4 cells, 20 dmg, target slowed 1 s, cd 12). Banner Plant (Z, 5 s, allies +2 armor in 96 px, cd 25). Last Stand (P, below 30% HP heal 20% max over 4 s, once per 45 s). |
| Marksman-Captain (Pathfinder) | Ranged burst, vision | **Arrow Storm** (A, 24 power, 6 targets, cd 11, today). Pinning Shot (A, 18 dmg, target -40% move 2 s, range 7 cells, cd 9). Quickdraw (A, self +25% attack speed 5 s, cd 15). Spotter's Flare (A, reveal 8-cell radius 6 s even in fog, cd 20). Caltrop Line (Z, 6 s, enemies in a 4-cell line -30% move, cd 18). Marked Quarry (A, one target takes +4 dmg from all your units 6 s, cd 14). |

### Orc

| Archetype | Role | Skills |
|---|---|---|
| Warchief (Vanguard) | Brawler, snowballer | **War Cry** (A, as Human, today). Blood Rush (A, +20% move and +5 dmg until the next kill, max 4 s, cd 14). Cleaving Swing (P, 30% of hit dmg splashes to enemies adjacent to target). Thick Hide (P, +2 armor, -5% move). Intimidating Roar (A, enemies within 112 px -3 dmg 4 s, cd 16). Hurled Axe (A, 22 dmg ranged 7 cells, cd 10). |
| Tusk Raider (Pathfinder) | Skirmisher, harassment | **Arrow Storm** (A, as Human, today). Fire Pot (A, 14 dmg to up to 4 enemies plus 3 burn dmg per s for 3 s, cd 14). Scavenger (P, each own kill restores 6 HP). Pace Breaker (A, self +30% move 4 s and disengages, cd 12). Raider's Mark (A, a worker or structure target takes +25% from your units 6 s, cd 16). Hamstring Dart (A, 12 dmg, -50% move 2 s, cd 8). |

### Dwarf

| Archetype | Role | Skills |
|---|---|---|
| Shieldbearer (Vanguard) | Tank, area denial | **Stoneheart Aura** (A, +3 armor to allies in 128 px, 6 s, cd 15, today). Hold the Line (P, stationary 2 s: +2 armor). Hammer Slam (A, 18 dmg in 64 px, 1 s stun-like slow 70%, cd 13). Rune Ward (Z, 5 s ground rune, first enemy to enter takes 16 dmg and is rooted 1.5 s, cd 20). Grudge Mark (A, taunts nearby enemy melee 3 s: they target the hero, cd 18). Stonewalk (A, self immune to knockback and slow 5 s, cd 18). |
| Siegewright (Pathfinder) | Structures, support | **Siege Command** (A, +12 building dmg to siege 7 s, cd 16, today). Breach Charge (A, 40 dmg to one structure, 0 to units, range 3 cells, cd 18). Rivet Gun (P, +3 dmg vs structures and heavy units). Repair Burst (A, heals friendly structures in 128 px by 15% max HP over 4 s, cd 25). Tripline Mine (Z, hidden 30 s, 22 dmg, once, max 2 laid, cd 12). Overclock (A, nearby siege attack speed +25% 5 s, cd 22). |

### Elf

| Archetype | Role | Skills |
|---|---|---|
| Wind Warden (Vanguard) | Mobile support | **Windstride** (A, +20% move to troops in 128 px, 5 s, cd 14, today). Thorn Snare (A, 12 dmg, root 1.5 s, cd 12). Leaf Veil (A, self and allies within 64 px unseen by enemies in fog for 3 s unless they attack, cd 22). Lunge (A, dash 3 cells, 16 dmg, cd 10). Renewing Breeze (A, heal 12 HP/s for 3 s to allies in 112 px, cd 20). Rootbind (P, enemies who leave an ambush-hidden elf unit take 6 dmg). |
| Moon Archer (Pathfinder) | Ranged DPS, ambush | **Moonshot** (A, +5 dmg and +24 range 6 s, cd 15, today). Twin Arrow (A, next attack hits two targets, cd 9). Shadow Step (A, blink 3 cells, becomes hidden 1.5 s if in forest, cd 14). Dew Salve (A, self heal 20% max HP over 3 s, cd 25). Hunter's Trail (P, +10% damage vs a target the hero has struck in the last 5 s). Eclipse Volley (A, 3 arrows each 12 dmg to the 3 lowest-HP visible enemies in 112 px, cd 17). |

### Undead

| Archetype | Role | Skills |
|---|---|---|
| Grave Knight (Vanguard) | Sustain brawler | **Grave Might** (A, +5 dmg 5 s, kills heal 18, cd 14, today). Bone Plating (P, first hit every 10 s absorbed up to 20 dmg). Lifetap (A, 16 dmg to one enemy, heal the same, cd 11). Dread Charge (A, dash 4 cells, 14 dmg, target -3 dmg 3 s, cd 13). Rattle (A, enemies in 80 px flee 1.5 s, not workers in combat, cd 22). Unquiet Ground (Z, 6 s, own skeletons in 96 px heal 4 HP/s, cd 24). |
| Frost Wraith (Pathfinder) | Ranged control | **Grave Chill** (A, 28 dmg to up to 3 visible enemies, cd 13, today). Wail (A, enemies in 100 px -25% attack speed 4 s, cd 17). Corpse Shot (A, consume a nearby corpse: 30 dmg to one target, cd 8). Rime Trail (P, enemies hit slow 15% for 2 s). Soul Siphon (P, each hero or unit kill by the team within 7 cells gives hero +1 HP regen for 10 s, stack 5). Cold Snap (A, 20 dmg, slow 50% 2 s to a 64 px area at target point, range 8 cells, cd 14). |

**Wave 2: third archetype per race (Caster/Support), names only**: Human Chaplain (heal/dispel), Orc Soothsayer (curses), Dwarf Runesmith (buff structures), Elf Dryad (zones/heal), Undead Gravecaller (summons). Needs an extra review for 3 archetypes x 5 races x counterplay; not in the first slice.

**Balance guardrails** (first pass, test before shipping): damage skills 12-30 against 100-250 HP units; no skill exceeds a 6 s hard control (no stun above 1.5 s); a cd under 8 s only on low-impact skills; each archetype has 1 mobility, 1 damage, 1 utility in its pool so any 3 of 5 form a coherent kit.

## 8. Mobile UX (portrait, touch)

**Lobby / pre-match** (all one screen scroll, thumb zone at bottom):
- Hero carousel (swipe) with card: portrait, name, race, archetype, mastery bar. "+" card = create hero (archetype, name, portrait).
- Tap a card -> loadout sheet (bottom sheet, 70% height): signature icon (locked), 5 pool icons in a 5-grid (pick 3: tap toggles, the numerals 1-3 show learn order hint), talent row, relic row. Tap-and-hold an icon (or its "i") shows the description with the numbers.
- Always visible: "Standard kit" and "Ready". Locked options show their mastery requirement, not hidden.
- Minimum 48 x 48 pt targets; descriptions at 14 pt or larger.

**In match**:
- Hero card bottom-left of the HUD: portrait, HP, XP ring, level, a pulsing gold badge when skill points are available. Tap = select and centre camera; double-tap = follow camera (hold on).
- Ability bar: up to 4 buttons (signature + 3 kit), 56 pt, to the right of the portrait in the lower-right thumb arc; cooldown wipe plus seconds; unlearned buttons dimmed with a lock.
- **Level-up**: tapping the badge opens a non-modal strip above the bar (no pause, PvP) with up to 4 big buttons: Learn/Rank X with the new numbers. Closes by tapping outside; a missed tap never wastes a point. Auto-suggest: the first unlearned kit skill is highlighted, no auto-spend.
- **Casting** (consistent with AI-259 cancel rule: cancelling consumes no cooldown and sends no move order):
  - Instant/self skills: single tap on the button (optional confirm in settings for new players).
  - Targeted/area: tap button -> aim reticle with range ring appears; **tap the map** to place, or **drag from the button** and release to cast. Tap the button again, or the X, to cancel.
  - Reticle shows radius and affected enemy count; ranged limit shows red when out of range (no cooldown spent, same as `out_of_range` today).
  - Quick cast on the hero (cast at the hero's feet) for self-centred skills.
- Enemy hero: tap the enemy hero opens a 1-line skills strip and their cooldown state (as visible info), supporting counterplay in the same way Warcraft III shows hero abilities (clarity reference only).
- Hero death: the hero card turns into a revive button with cost and timer.
- Wave 2 two-hero: two stacked portraits, tap to switch control group; the ability bar swaps, no more than that.

## 9. Delivery order and technical shape

| Wave | Content | Depends on |
|---|---|---|
| H0 | Data model: `HeroSetup` record in match setup (archetype, skill ids, talent, relic, content hash), XP per hero entity, skill points and ranks in sim state (save v2). Standard kit reproduces today bit for bit. Fixtures equal to AI-186 outputs. | AI-244, AI-245 (Quantum heroes and abilities) |
| H1 | Human Warden + Marksman-Captain pool skills and loadout in sim; Standard kit default; computer uses Standard kit; loadout sheet and skill strip UI. | H0, HE-06 input work |
| H2 | Remaining four races pools; talents; relics; revive tuning; balance runs with random loadouts. | H1 |
| H3 | Mastery, unlock gates, hero creation, cosmetics, local profile. | H1 |
| H4 | Second hero, Keep requirement (HE-08), wave-2 archetypes, server-validated profiles for ranked. | H2, H3, ranked service |

Technical notes for the architect:
- Skills are data rows (id, type, cd, radius, duration, power, rank-2 delta) in a versioned Quantum asset; effects are composed from existing effect kinds in `FirstMatchAbilities` (area damage, buff, heal, dash, root, zone, passive hook) so new skills are mostly data. New kinds needed: dash, zone with trigger, root, taunt, conditional passive.
- No randomness, fixed-point only, all effects through the existing tick order (slot in with abilities before combat). Add loadout tests to `ai-221/222` scripts.
- The setup record must be part of the sync/replay header so replays reproduce.

## 10. Risks

| Risk | Impact | Mitigation |
|---|---|---|
| Combinatorial balance (5 races x 2 archetypes x C(5,3) kits x 4 talents x 4 relics) | Dominant combos, feel of "solved" ranked | Pool of 5 and pick 3; sidegrades with drawbacks; random-loadout AI league runs; ban/disable a skill via content hash patch without client update (data-driven) |
| Snowballing by hero levels | Early hero-kill decides the match | Escalating revive, reduced hero-kill XP at level gap, cap at level 5, tuning via `balance-*` |
| New-player confusion | Quit during lobby | Standard kit button, create-hero skippable, 1 hero in v1, first-match tutorial unaffected (fixed first match uses the classic hero) |
| Information edge for veterans | Perceived unfairness | Blind loadout, reveal at spawn, short unlock gate, open-kit option in friend matches |
| Touch overload (4 buttons + build + groups) | Mis-taps, missed casts | Max 4 buttons, cancel rule, drag-cast and tap-cast, measured with missed-tap counts in playtester retests |
| Scope | 60 skills x 5 races x art/VFX/audio per skill | Wave plan above; reuse effect kinds; one shared VFX per effect kind with a race tint first; art-director to define the icon system |
| Determinism and content hash drift | Desyncs between clients | One content version hash in the setup record, tests with hostile/old loadouts, forbid profile reads in sim |
| Profile security | Cheating unlocks in ranked | Server-validated before ranked; local only for friend matches |
| Fixed first match regression | AI-009 values change | Standard kit path equals today; first match forced to the classic hero |

## 11. Open questions for the user

1. Fairness stance: option B+C (sidegrade unlocks by play, all gating short, nothing numeric) or option C only (everything unlocked, mastery is cosmetic)?
2. One hero per match for now (second hero later via Town Hall level 2), or do you want two heroes from the start?
3. How big should the roster be: 3 hero slots per race, or fewer and more archetypes per slot?
4. Is a loadout chosen before the match (blind), or would you rather pick skills entirely live from a shared tree (simpler UI, less expression, more match-time attention)?
5. Where does the player profile live: device only for now, or do we introduce an account service (needed for ranked and for roster across devices)?
6. Do you want the wave-2 third archetype (Caster/Support) per race in scope, and should hero creation allow free naming (moderation implications in PvP)?
7. Cosmetics: ok as unlocks by play only, with no future shop? 

## User decisions (2026-12-20)

- D-301-01 Fairness: sidegrade unlocks earned by play plus cosmetics. No power progression; every match starts at hero level 1.
- D-301-02 Heroes per match: one hero now; a second hero later (wave 2, Town Hall level 2 gate).
- D-301-03 Skill choice: the player either sets up a loadout before the match, or lets the game pick one ("Auto kit": a sensible preset per archetype, the Standard kit by default) for players who want less setup. Both paths produce the same validated loadout record.
- D-301-04 Cosmetics: earned by play now; a cosmetic-only shop may come later (never power). A shop needs accounts, purchases and a privacy-policy update first.
- Open, coordinator default until the user says otherwise: roster of 3 slots per race; hero names are local only (the opponent sees the archetype name, not a free-text name; see AI-293b); the profile is device-only in v1.
