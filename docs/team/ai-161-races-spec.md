# AI-161-spec: Dwarf, Elf and Undead for the Unity rewrite

Assignment AI-161-spec. Basis: Unity branch ai-004-first-unity-match at e445d8d, Phaser/TS `src/` read-only. All Phaser values below are **from code reading** (no live play run); the Phaser game is the reference, Unity numbers come from `FirstMatchRaces.cs`.
Status: spec complete, not committed (coordinator commits).

## 0. How the TS values compose (read this first)

- Unit stats: `src/shared/units.ts`. Human base at :35-45 plus shared economyStats :15-33. Dwarf :78-88, Undead :89-97 are `roster()` overrides of Human (:58-61). Elf :63-74 is a roster override followed by a loop (:69-74): for blade, polearm, heavy, ranged, marksman, scout, support, **speed x1.1 and HP x0.85 (rounded)**; ranged and marksman **range x1.1**; tower and wall **HP x0.9**. Heroes (all races) get **HP x1.12 rounded and damage +2** (:100-106). Unity already applies this to Human (403 / 297, 41 / 32).
- Costs and times: `src/shared/economy.ts` `training` :85-99, `buildings` :21-31, `buildingTier` :182-184 (elite and port tier 3, range and tower tier 2, rest 1), `unitTier` :186 (heroes 3, rest 1), `hallUpgrades` :177-180, upgrades :41-49. Per-race changes: `src/shared/race-rules.ts` :14-32 (production, training, gathering, stoneYield, scoutSight, defense, ambush).
- Names: `src/shared/protocol.ts` entityNames :43-77, factionNames :42.
- Race abilities: `race-rules.ts` raceSkills :35-52. Execution: `src/server/match.ts` castRaceSkill :1838-1861, raiseCorpse :1863-1889, damage hooks :1923-1926 and :1955-1985, destroy/corpse :2013-2019.
- Computer: `src/server/computer.ts` :122-235 (race branches at :132, :144, :181-185, :213-220, :252-258).
- Tests naming the races: `tests/races.test.ts` (all five races mirror start, naval production, checkpoint), `tests/siege-races.test.ts`, `tests/races.spec.ts`.
- Not race-varying (same as Human, so the existing rows can be copied): worker 55 HP, 60 gold, 95 ticks (units.ts:25, economy.ts:91); Hall HP 1500 armor 5 (except Dwarf); Farm 310 HP; Barracks 550; Range 490; Elite 690; Smithy 620; Port 750; Settlement 580; Transport 550; all building costs and build ticks (economy.ts:21-31); tower dmg 20, cd 20, range 205 (units.ts:44, :66, :85, :95).
- Unity deviations to keep in mind: Unity range values are raw Phaser values (Archer 127); speed is the integer `Pace` (ticks per step, higher = slower, `FirstMatchSimulation.cs:758`), approximated as round(9 x 77 / speed) with 9 = Footman. Scout uses `FirstMatchScout.Pace` 5 (148). Today Pace is hard-coded by kind (Knight 7, Transport 7, Warship 8, siege 9 although Phaser siege speed is 47, which would be 15). The Pace values in the tables are the proposed round(9 x 77 / speed) ones; decision D-161-02 below covers siege.

## 1. Unity Role mapping

Existing Roles cover every unit and building except one. **One new appended Role is needed: `Support`** (Elf Druid, Undead Necromancer; Dwarf, Human and Orc have the kind `Support` in entityNames but nothing trains it: production tables give it only to Elf elite `race-rules.ts:24` and Undead smithy `:29`). `Define` throws unless a race supplies one row per Role (`FirstMatchRaces.cs:89`), so Human and Orc need a shared, untrainable `Support` row (Producer = null) and Dwarf the same shared row; the row equals Phaser support base (88 HP, armor 1, speed 75; units.ts:16).

Role per kind is the same for all races: Worker, Blade, Polearm, Ranged, Marksman, Heavy, Siege, Scout, Vanguard, Pathfinder, Headquarters, Barracks, Range, Farm, Smithy, Tower, Wall, Elite, Settlement, Port, Transport, Warship. No other new Role.

**Producer overrides** (the `Unit()` helper derives Producer from Role, `FirstMatchRaces.cs:68`; these races need an explicit producer parameter):
- Undead Bone Archer (Ranged) is trained at the **Crypt (Barracks)**, not the Range (race-rules.ts:29). Undead Bone Arsenal (Range) trains only the Grave Marksman.
- Undead Necromancer (Support) at the Dark Sanctum (Smithy). Elf Druid (Support) at the Moon Sanctuary (Elite).
- Elf and Undead and Dwarf Heavy and Siege at the Elite building (as Human today).

**Kind-id sharing.** Today Scout, Wall, Siege Engine, Settlement, Transport Ship and Warship are one id and one row for both races, and `Define` rejects a shared id with a different row (`:95`). The new races differ in those rows (Dwarf wall 432 HP armor 5, Elf wall 324, Undead wall 305; Dwarf siege 205 HP, Elf 125, Undead 135; Dwarf/Elf/Undead scout speed or HP; warships), so those races need **their own kind ids** for Scout, Wall, Siege and Warship (names from entityNames). Settlement and Transport Ship rows are identical in all five races (units.ts:20, :22; no override) and may stay shared. Hard-coded kind checks must become role checks first (card AI-161p): `FirstMatchScout.IsScout` (`FirstMatchScout.cs:15`), `Pace` (`FirstMatchSimulation.cs:758`), the `FirstMatchRaces.Wall` constant (7 uses in `FirstMatchWalls.cs`, others in `FirstMatchCommandCard.cs`, `FirstMatchRuntime.cs`, `FirstMatchPlacement.cs`, `FirstMatchSimulation.cs`), `SiegeEngine`/`WarshipKind` in `FirstMatchKindArt.cs`, and the "belongs to both races" fixture at `FirstMatchFixtureVerifier.cs:4882`.

## 2. Dwarf (Ironbound Clans, protocol.ts:42)

Race rules (race-rules.ts:17-21): "Armored infantry, fortress defenses and siege. Slow to take ground." Stone gathering yield x1.15 (stoneYield, :19; applied match.ts:1425). Heavy costs 253 gold instead of 220 (:20). Fortress defense multiplier 1.12 for tower and wall (:20), used only after the Fortress Engineering upgrade (match.ts:1078-1084, :1130-1137, repair pulse economy.ts:167-170). Elite produces heavy and siege (:19).

### Units

| Unity Role | TS name (protocol.ts:57-61) | Gold / wood | HP | Dmg | Armor | Range | Cooldown | Speed (proposed Pace) | Train ticks | Pop | Producer | Tier |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Worker | Delver | 60 / - | 55 | 0 | 0 | 0 | - | 86 (8) | 95 | 1 | Mountain Hall | 1 |
| Blade | Ironbreaker | 75 / - | 101 | 14 | 3 | 24 | 12 | 65.45 (11) | 95 | 1 | Iron Barracks | 1 |
| Polearm | Hammerguard | 105 / - | 124 | 19 | 5 | 34 | 17 | 64.6 (11) | 120 | 1 | Iron Barracks | 1 |
| Ranged | Thunderer | 90 / - | 74 | 17 | 1 | 112 | 25 | 62.05 (11) | 120 | 1 | Powder Hall | 1 |
| Marksman | Runebolt Gunner | 135 / - | 92 | 24 | 2 | 145 | 25 | 54.4 (13) | 145 | 1 | Powder Hall | 1 |
| Heavy | Stoneguard | **253** / - | 248 | 34 | 8 | 28 | 21 | 76.5 (9) | 180 | 2 | Foundry | 1 |
| Siege | Siege Cannon | 245 / 95 | 205 | 38 | 5 | 180 (211 vs structures) | 39 | 36 (19 or keep 9, D-161-02) | 230 | 2 | Foundry | 1 |
| Scout | Tunnel Pathfinder | 85 / - | 48 | 0 | 0 | 0 | - | 128 (6) | 110 | 1 | Mountain Hall | 1 |
| Support | (none, shared untrainable row) | - | - | - | - | - | - | - | - | - | - | - |
| Vanguard (hero) | Thorin Stoneheart | 460 / 80 | 431 | 34 | 7 | 30 | 18 | 69 (10) | 480 | 1 | Mountain Hall | 3 |
| Pathfinder (hero) | Bromm Thunderforge | 460 / 80 | 297 | 28 | 4 | 149 | 18 | 72 (10) | 480 | 1 | Mountain Hall | 3 |
| Transport | Armored Ferry (same row as the shared Transport Ship) | 160 / 130 | 550 | 0 | 4 | - | - | 100 (7) | 220 | 1 | Iron Dock | 3 |
| Warship | Iron Warship | 230 / 185 | 665 | 35 | 5 | 120 | 29 | 73.8 (9) | 270 | 2 | Iron Dock | 3 |

Cites: stats units.ts:78-88 plus hero rule :100-106 and base :16-24, :35-45; costs and ticks economy.ts:85-99; heavy gold race-rules.ts:20; radius/cooldown defaults from the Human base (units.ts:37-42). Vanguard damage 32+2 and HP 385 x 1.12 = 431 (units.ts:87, :103-104); Pathfinder damage 26+2, range 149 (:87). Unity radius for new rows: copy the Human row of the same Role (blade 9, polearm 10, ranged 9, marksman 10, heavy 12, siege 13, scout 7, vanguard 15, pathfinder 13).

### Buildings

| Unity Role | TS name (protocol.ts:59-61) | Wood / stone | HP | Armor | Build ticks | Tier | Trains |
|---|---|---|---|---|---|---|---|
| Headquarters | Mountain Hall | - | **1725** | **6** | - | - | Delver, Tunnel Pathfinder, heroes |
| Barracks | Iron Barracks | 90 / 45 | 550 | 3 | 140 | 1 | Ironbreaker, Hammerguard |
| Range | Powder Hall | 100 / 40 | 490 | 2 | 155 | 2 | Thunderer, Runebolt Gunner |
| Farm | Deep Mine | 70 / 20 | 310 | 1 | 100 | 1 | +10 population |
| Smithy | Rune Forge | 105 / 65 | 620 | 4 | 150 | 1 | research (6 lines) |
| Tower | Stone Bastion | 55 / 85 | **552** | **4** | 145 | 2 | dmg 20, range 205, cd 20 |
| Wall | Runestone Wall | 0 / 28 | **432** | **5** | 55 | 1 | - |
| Elite | Foundry | 135 / 100 | 690 | 4 | 180 | 3 | Stoneguard, Siege Cannon, **Fortress Engineering research** |
| Settlement | Settlement (shared row) | 150 / 75 | 580 | 3 | 160 | 1 | drop-off |
| Port | Iron Dock | 145 / 80 | 750 | 3 | 170 | 3 | Armored Ferry, Iron Warship |

Cites: units.ts:85 (HQ, tower, wall overrides), :26-32 base; economy.ts:21-31 costs, :182-184 tiers; production race-rules.ts:19.

### Dwarf passives and abilities

- **Fortress Engineering** (the "Dwarf Fortress upgrade"): research at the Foundry (elite), 150 gold + 115 stone, 280 ticks, one level only, Dwarf only (economy.ts:48, :67, :79; match.ts:1105-1106). Effect: Wall and Tower max HP x1.12 (including later upgraded tiers, match.ts:1086-1089) and repair pulse 20 -> 22 HP on walls and towers (economy.ts:167-170). Other races cannot research it. Computer researches it when it can afford it (computer.ts:181-185).
- **Stone gathering** x1.15.
- **Shield Wall** (Stoneguard, unit ability, 300 cooldown, active 100 ticks): incoming damage x0.7 (race-rules.ts:37; match.ts:1922-1926). Unity tick rate equals Phaser's tick (verify), so use the same tick counts.
- **Stoneheart Aura** (hero Thorin, cooldown 300, 120 ticks, radius 128): allies in radius get +3 armor vs unit attacks (race-rules.ts:38; match.ts:1955-1956, hasAura :1805-1808).
- **Siege Command** (hero Bromm, cooldown 320, 140 ticks, radius 152): friendly Siege Cannons +12 damage vs structures (race-rules.ts:39; match.ts:1957-1958).
- Heroes use these race skills instead of the Human/Orc War Cry / Deadeye (match.ts:393-394 takes the race skill first).

## 3. Elf (Sylvan Covenant)

Race rules (race-rules.ts:22-26): "Mobile archers, forest ambush and healing. Fragile in a prolonged fight." Elite trains heavy, **support**, siege (:24). Scout sight x1.1 (:24; visibility.ts:49). Ambush kinds blade, ranged, marksman (:24). Heavy costs 255 gold, marksman 150 gold (:25).

### Units

Derived numbers use units.ts:63-74 (rounded as the code rounds; speeds are x1.1).

| Unity Role | TS name (protocol.ts:64-66) | Gold / wood | HP | Dmg | Armor | Range | Cd | Speed (proposed Pace) | Ticks | Pop | Producer | Tier |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Worker | Grove Tender | 60 / - | 55 | 0 | 0 | 0 | - | 86 (8) | 95 | 1 | Ancient Grove | 1 |
| Blade | Bladedancer | 75 / - | 82 | 20 | 1 | 24 | 12 | 84.7 (8) | 95 | 1 | Blade Circle | 1 |
| Polearm | Thorn Guard | 105 / - | 102 | 19 | 2 | 34 | 15 | 83.6 (8) | 120 | 1 | Blade Circle | 1 |
| Ranged | Sylvan Archer | 90 / - | 56 | 17 | 1 | 140 | 16 | 80.3 (9) | 120 | 1 | Ranger Lodge | 1 |
| Marksman | Forest Sentinel | **150** / - | 70 | 27 | 2 | 166 | 21 | 70.4 (10) | 145 | 1 | Ranger Lodge | 1 |
| Heavy | Grove Warden | **255** / - | 204 | 29 | 4 | 28 | 18 | 114.4 (6) | 180 | 2 | Moon Sanctuary | 1 |
| Siege | Thorn Ballista | 245 / 95 | 125 | 25 | 1 | 205 | 35 | 57 (12 or 9, D-161-02) | 230 | 2 | Moon Sanctuary | 1 |
| Scout | Woodland Scout | 85 / - | 41 | 0 | 0 | 0 | - | 162.8 (4, coordinator 2026-12-14: round(693 / 162.8) = 4, the formula wins) | 110 | 1 | Ancient Grove | 1 |
| Support | Druid | 130 / - | 66 | 0 | 1 | 0 | - | 94.6 (7) | 155 | 1 | **Moon Sanctuary** | 1 |
| Vanguard (hero) | Faelar Swiftwind | 460 / 80 | 330 | 41 | 4 | 30 | 18 | 104 (7) | 480 | 1 | Ancient Grove | 3 |
| Pathfinder (hero) | Aelindra Moonwhisper | 460 / 80 | 269 | 32 | 4 | 165 | 18 | 94 (7) | 480 | 1 | Ancient Grove | 3 |
| Transport | Leaf Ferry (shared row) | 160 / 130 | 550 | 0 | 4 | - | - | 100 (7) | 220 | 1 | Willow Harbor | 3 |
| Warship | Grove Warship | 230 / 185 | 645 | 35 | 5 | 120 | 28 | 90.2 (8) | 270 | 2 | Willow Harbor | 3 |

Ranged and Marksman range uses the unmodified Phaser value times 1.1 (units.ts:73); the Phaser ranged range-upgrade bonus applies on top as for Human. Hero HP: 295 x 1.12 = 330, 240 x 1.12 = 269 (units.ts:66, :103). Scout HP 41 = round(48 x 0.85).

### Buildings

Same costs, build ticks and tiers as Dwarf, per economy.ts:21-31, :182-184. Differences:

| Unity Role | TS name (protocol.ts:66-69) | HP | Armor | Note |
|---|---|---|---|---|
| Headquarters | Ancient Grove | 1500 | 5 | trains Grove Tender, Woodland Scout, heroes |
| Barracks | Blade Circle | 550 | 3 | Bladedancer, Thorn Guard |
| Range | Ranger Lodge | 490 | 2 | Sylvan Archer, Forest Sentinel |
| Farm | Sacred Tree | 310 | 1 | |
| Smithy | Leafweave Atelier | 620 | 4 | |
| Tower | Living Watchtower | **414** | 3 | range 205 |
| Wall | Briar Wall | **324** | 4 | |
| Elite | Moon Sanctuary | 690 | 4 | **Grove Warden, Druid, Thorn Ballista** (race-rules.ts:24) |
| Port | Willow Harbor | 750 | 3 | Leaf Ferry, Grove Warship |

### Elf passives and abilities

- **Forest ambush** (match.ts:1810-1836; race-rules.ts:24): a Bladedancer, Sylvan Archer or Forest Sentinel standing still next to a forest tile (4-neighbour), not attacking and not recently revealed (60 ticks after it fires or is hit), is `concealed`. Enemy sees it only through a unit within 36 (scout 112) distance. Needs forest tiles on the Unity map (`FirstMatchTerrain`/`FirstMatchMapData` have forest data). Computer trains a Scout earlier as Elf (computer.ts:144).
- **Scout sight x1.1** (visibility.ts:49).
- **Steady Aim** (Forest Sentinel, unit ability, cooldown 300, 100 ticks): +3 attack damage (race-rules.ts:42; match.ts:1960-1962).
- **Mend** (Druid, unit ability, cooldown 280, radius 112): heals up to **three wounded friendly land units by 25 HP each**, lowest HP fraction first (race-rules.ts:43; match.ts:1843-1848). Fails if nobody is wounded (no cooldown spent). Excludes ships.
- **Moonshot** (hero Aelindra, cooldown 300, 120 ticks): +5 damage and +24 range (race-rules.ts:44; economy.ts:57; match.ts:1960-1962).
- **Windstride** (hero Faelar, cooldown 280, 100 ticks, radius 128): nearby non-worker, non-ship troops move 20% faster (race-rules.ts:45; match.ts:1891-1896).

## 4. Undead (Hollow Legion)

Race rules (race-rules.ts:27-31): "Cheap skeletons and corpse magic. Weak defenses and slower gathering." Gathering x0.9 (:29; match.ts:1425). Production: barracks (Crypt) trains blade, polearm, ranged; range (Bone Arsenal) trains only marksman; elite trains heavy, siege; **smithy (Dark Sanctum) trains support** (:29). Skeleton Warrior 60 gold / 76 ticks, Bone Archer 72 gold / 96 ticks, Dread Warship 207 gold + 167 wood (:30). Computer builds a second Crypt, a smithy at 55 s and one extra worker (computer.ts:132, :253-258).

### Units

| Unity Role | TS name (protocol.ts:71-73) | Gold / wood | HP | Dmg | Armor | Range | Cd | Speed (proposed Pace) | Ticks | Pop | Producer | Tier |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Worker | Thrall | 60 / - | 55 | 0 | 0 | 0 | - | 86 (8) | 95 | 1 | Necropolis | 1 |
| Blade | Skeleton Warrior | **60** / - | 82 | 14 | 2 | 24 | 12 | 77 (9) | **76** | 1 | Crypt | 1 |
| Polearm | Ghoul | 105 / - | 97 | 15 | 2 | 34 | 15 | 105 (7) | 120 | 1 | Crypt | 1 |
| Ranged | Bone Archer | **72** / - | 56 | 13 | 0 | 115 | 17 | 73 (9) | **96** | 1 | **Crypt** | 1 |
| Marksman | Grave Marksman | 135 / - | 68 | 24 | 1 | 143 | 24 | 64 (11) | 145 | 1 | Bone Arsenal | 1 |
| Heavy | Abomination | 220 / - | 295 | 36 | 6 | 28 | 23 | 57 (12) | 180 | 2 | Fleshworks | 1 |
| Siege | Bone Catapult | 245 / 95 | 135 | 31 | 1 | 190 | 34 | 52 (13 or 9, D-161-02) | 230 | 2 | Fleshworks | 1 |
| Scout | Grave Wisp | 85 / - | 48 | 0 | 0 | 0 | - | 148 (5) | 110 | 1 | Necropolis | 1 |
| Support | Necromancer | 130 / - | 94 | 0 | 1 | 0 | - | 73 (9) | 155 | 1 | **Dark Sanctum (Smithy)** | 1 |
| Vanguard (hero) | Vorrak the Deathlord | 460 / 80 | 403 | 37 | 5 | 30 | 18 | 86 (8) | 480 | 1 | Necropolis | 3 |
| Pathfinder (hero) | Malachar the Lich | 460 / 80 | 258 | 28 | 4 | 146 | 18 | 87 (8) | 480 | 1 | Necropolis | 3 |
| Transport | Soul Barge (shared row) | 160 / 130 | 550 | 0 | 4 | - | - | 100 (7) | 220 | 1 | Drowned Pier | 3 |
| Warship | Dread Warship | **207 / 167** | 615 | 31 | 5 | 120 | 28 | 82 (8) | 270 | 2 | Drowned Pier | 3 |

Cites: units.ts:89-97 (Blade armor 2, Polearm speed 105, Heavy cooldown 23, vanguard armor 5 damage 35, pathfinder health 230); hero rule :100-106; production and training race-rules.ts:29-30.

### Buildings

Costs, build ticks and tiers as per economy.ts:21-31 (all races). Differences: Necropolis HP 1500 armor 5; Crypt 550 (Barracks); Bone Arsenal 490 (Range, marksman only); **Graveyard** (Farm) 310 (+10 population, plus a ritual-range bonus, see below); Dark Sanctum 620 (Smithy, also trains Necromancer); Bone Spire (Tower) **390** HP, range 205 (units.ts:95); Ossuary Wall (Wall) **305** (units.ts:95); Fleshworks (Elite) 690; Drowned Pier (Port) 750.

### Undead passives and abilities

- **Corpses** (match.ts:35-37, :2013-2019, :2106): while any seat is Undead (`usesCorpses`, :145), every dying **land unit that is not a ship, not embarked and not summoned** leaves a corpse for 34 s (34 x tick rate), up to 240 corpses (oldest dropped). Corpses are part of the snapshot, filtered by visibility; drawn at battle.ts:999-1002.
- **Raise the Fallen** (Necromancer, unit ability, cooldown 240, radius 125; race-rules.ts:48; match.ts:1863-1889): picks the closest visible corpse within radius (+35 if a finished Graveyard is within 150 of the caster, :1869-1871) that has room for a Skeleton, requires population, max **10 summoned skeletons** per side, and spawns a Skeleton Warrior (blade) that dies after 30 s and leaves no corpse. If no corpse the cast fails with no cooldown.
- **Ghoul** deals +5 damage to workers (match.ts:1959).
- **Grave Chill** (hero Malachar, cooldown 260, radius 115): hits up to three visible enemies for 28 power (minus armor, min 1) (race-rules.ts:49; match.ts:1849-1854, heroSkillHit :1928).
- **Grave Might** (hero Vorrak, cooldown 280, 100 ticks): +5 damage, each kill restores 18 HP (race-rules.ts:50; match.ts:1960-1962, :1984-1986).
- Gathering x0.9.

## 5. What Unity needs beyond rows (new mechanics)

1. **Role.Support** appended, plus shared untrainable Support rows for Human, Orc, Dwarf (section 1). Producer override on `Unit()` for Undead Ranged and the Support kinds.
2. **Unit and race ability layer**. Unity today has only the two Human/Orc hero casts (`FirstMatchHeroes.cs`, War Cry / Deadeye with `ready[team]` per hero slot, `:17`, `:28`). Needed: a generic per-unit ability with `abilityReadyAt` and `abilityActiveUntil` per unit (saved, additive and versioned like the heroes block), a command intent (`unit-ability`) and a command-card button, and a race skill table (name, cooldown, radius, duration, bonus) from race-rules.ts:35-52. Effects: Shield Wall (damage x0.7), Steady Aim (+3 dmg), Moonshot (+5 dmg, +24 range), Stoneheart Aura (+3 armor in radius), Siege Command (+12 vs structures), Windstride (+20% speed in radius), Grave Might (+5 dmg, 18 HP on kill), Grave Chill (up to 3 visible enemies), Mend, Raise. Heroes of the new races use these instead of War Cry / Deadeye.
3. **Healing (Mend)**: HP heal capped at max HP, three lowest-fraction land allies in radius, 25 HP each, no effect/no cooldown if nobody is wounded. Unity has no heal path; vitality and hero HP bonus already feed max HP (`FirstMatchProgression.cs:177-186`), so the cap must use that.
4. **Corpses and Raise** (new `MatchState` block: list of corpses with id, x, y, expiresAt; saved version-guarded, absent when no Undead seat): drop on death of land units, expire at 34 s, cap 240; summoned skeleton with `summonedUntil` and a limit of 10, excluded from corpse drop, from the army score and from hero/capture counts as Phaser does (match.ts:886, :1440, match-scoring.ts:52). Graveyard ritual bonus: Farm role of an Undead seat within 150 gives +35 radius.
5. **Fortress Engineering**: a seventh research line, available only to a Dwarf seat at the Elite building (not the Smithy), one level, 150 gold 115 stone 280 ticks, effect on Wall/Tower max HP x1.12 and repair pulse 22. Unity research is Smithy-only today (`FirstMatchProgression.cs:54-60, :250`); this adds an Elite site and a race gate.
6. **Race gathering modifiers**: Undead x0.9 all, Dwarf stone x1.15 (Unity gathering is integer per load; needs a fractional or per-race load table, `FirstMatchDeposits`/economy).
7. **Elf forest ambush and scout sight**: concealment flag, reveal rule (36 / 112 distance), scout sight x1.1. The ambush is the largest piece; it can be deferred to a stretch card while the rows and Steady Aim/Mend ship first (visible, just not concealed). Mark as proposed improvement if skipped: it is a legacy rule in Phaser.
8. **Per-row Pace table** and per-row sight (AI-161p).
9. **Race passives in damage**: Ghoul +5 vs workers, dwarf armor aura, Shield Wall, ally speed aura; all hook into `FirstMatchCombat` damage calculation and `Pace` step.
10. **Computer race support**: section 5.1.
11. **Setup screen**: section 5.2. **Art**: section 5.3.

### 5.1 Computer plays the new races (computer.ts)

The Unity computer already trains by Role (`FirstMatchComputer.cs:51-200`), so rows alone make Dwarf/Elf/Undead computers produce a Human-like build. Needed (all computer.ts):
- Worker target +1 for Undead (:132).
- Early Scout for Elf (:144; Unity currently trains Scout only for landing maps).
- Elite timing 50 s Dwarf / 65 s Elf / 90 s else (:257); second Crypt at 30 s and Smithy at 55 s for Undead (:253-258); Tower first for Dwarf (:252); Smithy otherwise "not easy" at 100 s (:258).
- Dwarf: research Fortress when affordable (:181-185); siege (Siege Cannon) always up to 1 (:216-218).
- Support: Elf one Druid, Undead one then two when army >= 14, trained at Elite / Smithy before other units (:212-214, :224).
- Undead: train from Crypt in the order blade, ranged, blade, ranged, polearm, with a second Crypt training skeleton/ranged alternately (:219-234); Bone Arsenal marksman only.
- Ranged-ratio: Elf 2 per unit instead of 3 (:209).
- Ability casting: unit-ability and hero-ability on any ability-ready unit when an enemy is within max(radius, 144), always for Support (:192-198).
Lines to read: `FirstMatchComputer.cs:51-200` (train/build) and `:200-260` (waves).

### 5.2 Setup screen

`FirstMatchSetup.cs` hard-codes two races: `Name()` returns "Orc" or "Human" (:52), `Opposite` (:53), `Support()` blocks mirror and Orc (:57), `Load` coerces every unknown race to Human (:83-86), and `FirstMatchRaces.Opposite` (:237) is Human/Orc only. Change to: five choices in `FirstMatchRaces.Races` order with `FactionName` for all five (`FirstMatchRaces.cs:269` returns only two names), allow any pair including mirror and Orc, and keep the saved default (player Human, opponent "" = Opposite = Orc) so existing saves and pins stay. The race picker UI is in `FirstMatchSetup`/`FirstMatchFlow` runtime (touch: swipe/tap chips; legacy Phaser shows a faction select at the match settings, `src/client/match-settings.ts`/main.ts); adding three more chips is the deliberate touch adaptation.

### 5.3 Art kinds (painted sprites), Unity convention

Existing art convention: one entry in `FirstMatchKindArt.Table` per kind, FixedRace, sprite sheet with frames (`Frames.Blade` = 2 frames idle/strike, `Frames.Worker` = 2 walk frames, `Static` = 1). Today the race index is a 0/1 int (`FirstMatchKindArt.cs:16, :57`), tint ramps are Cobalt (Human) / Vermilion (Orc) (`:106`); add race ints 2-4 and ramps (Dwarf bronze, Elf green/silver, Undead violet/bone).

Per race, painted kinds: **9 units** (Worker, Blade, Polearm, Ranged, Marksman, Heavy, Support for Elf and Undead only, Vanguard, Pathfinder) = 8 for Dwarf (no Support) and 9 for Elf and Undead; **8 buildings** (Headquarters, Barracks, Range, Farm, Smithy, Tower, Elite, Port); plus per-race optional: Siege, Scout, Wall, Warship (reuse the shared stems with team tint in the first pass: 0 new).

- Dwarf: 8 + 8 = **16** painted sprites (frames: units 2 each).
- Elf: 9 + 8 = **17**.
- Undead: 9 + 8 = **17**.
- Total new painted kinds: **50**, about 80 frames (units 2 frames, buildings 1). Optional follow-up if wanted: Siege x3, Scout x3, Wall x3, Warship x3 = 12 more.
Human has 3 unpainted kinds today (Footman, Peasant, Town Hall, Barracks, Farm use the Resources PNGs; Orc likewise), so a first pass may reuse tinted Human/Orc kinds only for those five basic kinds and paint the rest; cost per race drops to 11 painted kinds, but the Dwarf, Elf and Undead would otherwise look Human/Orc coloured. Recommend painting all, as the AI-185/186b cards did.

## 6. Decisions for the coordinator

- D-161-01: separate kind ids for Scout, Wall, Siege and Warship per new race (section 1). Recommended: yes, with the role refactor in AI-161p.
- D-161-02: siege Pace. Unity today uses 9 for the Siege Engine although Phaser speed is 47 (would be 15). Recommended: keep the current 9 for Human/Orc (pins), and give Dwarf 11 (36 slowest), Elf 9, Undead 9 relative to it? Proposed: scale by the ratio to Human siege 47: Dwarf 9 x 47/36 = 12, Elf 9 x 47/57 = 7, Undead 9 x 47/52 = 8. Use these (legacy-relative speeds, a rule-preserving adaptation).
- D-161-03: Elf forest ambush: ship in AI-161b or as a follow-up (AI-161b2)? Recommended follow-up so the rows and abilities land first.
- D-161-04: Unity tick rate vs Phaser (the ability cooldown/duration values are Phaser ticks): confirm 1:1 before the ability layer.

## 7. Slice plan

All card files are under `unity/Assets/AshAndIron/`. "Pins" = existing Human/Orc fixture pins (`Editor/FirstMatchFixtureVerifier.cs`) and the balance guard. Rule: no card may change a Human/Orc value; each Define block is additive.

**AI-161p (prerequisite, sequential, first). Race-neutral plumbing.**
- Append `Role.Support`; add shared Support rows and a Producer parameter on `Unit()`; make `FirstMatchRaces` `partial` and move the three new Define calls to `FirstMatchRaces.Dwarf.cs`, `.Elf.cs`, `.Undead.cs` (each a `static void DefineXxx()` called from the static constructor once, after Orc) so cards a/b/c touch disjoint files; make `FirstMatchFixtureVerifier` partial with one file per race for the same reason; per-row `Pace` table; replace kind checks for Scout, Wall, Siege, Warship with Role checks; `FirstMatchKindArt` race ints 0-4 and ramps; `FirstMatchSetup` five races + `FactionName`.
- Files: `Simulation/FirstMatchRaces.cs`, `FirstMatchSimulation.cs` (Pace), `FirstMatchScout.cs`, `FirstMatchWalls.cs`, `Runtime/FirstMatchCommandCard.cs`, `FirstMatchRuntime.cs`, `FirstMatchPlacement.cs`, `FirstMatchKindArt.cs`, `FirstMatchSetup.cs`, `Editor/FirstMatchFixtureVerifier.cs`.
- Pins: none move (pure refactor); the "shared kinds" fixture (:4882) is updated to the role view. Acceptance keys: `races_5_defined`, `shared_kinds_unchanged`, `human_orc_pins_unchanged`, `support_role_untrainable_for_human_orc`.

**AI-161a. Dwarf rows + setup selection.** `FirstMatchRaces.Dwarf.cs` (12 unit kinds, 10 building kinds, rows from section 2), race-rule changes (Heavy 253 gold, Hall HP/armor), `FirstMatchSetup.cs` enable Dwarf for player and opponent; computer builds Human-style until 161f. No special rules yet (Shield Wall etc. are 161d). Acceptance: `dwarf_rows_match_ts` (every value in section 2), `dwarf_match_starts`, `dwarf_vs_human_trains_all`, `dwarf_hall_1725`, `human_orc_pins_unchanged`.

**AI-161b. Elf rows + Steady Aim.** `FirstMatchRaces.Elf.cs` plus the unit-ability layer (shared with c and d, so land the layer here first or in 161p: state block, intent, command-card button, cooldown/active windows) and Steady Aim. Elite trains Heavy, Druid (row only; Mend is 161d), Siege. Acceptance: `elf_rows_match_ts`, `elf_heavy_255_marksman_150`, `steady_aim_plus3_for_100_ticks_cooldown_300`, `ability_state_roundtrips_in_save`, `old_save_loads_without_ability_block`.

**AI-161c. Undead rows + corpses + Raise.** `FirstMatchRaces.Undead.cs` (Ranged from the Crypt, Marksman only at the Bone Arsenal, Support from the Smithy), corpse state block, Raise the Fallen with Graveyard bonus, 10 skeleton cap, summoned lifetime 30 s, Ghoul +5 vs workers, gathering x0.9. Depends on the ability layer. Acceptance: `undead_rows_match_ts`, `undead_ranged_trained_at_crypt`, `corpse_dropped_for_land_unit_expires_34s`, `corpse_cap_240`, `raise_makes_skeleton_30s_limit_10`, `raise_fails_without_corpse_no_cooldown`, `ghoul_worker_bonus`, `gather_x0_9`.

**AI-161d. Support units and Mend (Elf Druid), plus remaining abilities.** Mend (3 allies, 25 HP, radius 112, cooldown 280), then Shield Wall, Stoneheart Aura, Siege Command, Moonshot, Windstride, Grave Chill, Grave Might (heroes use race skills); Dwarf Fortress research at the Foundry. Mend is `FirstMatchCombat`/heroes only; Fortress is `FirstMatchProgression`. Acceptance: `mend_heals_three_lowest_25hp`, `mend_noop_no_cooldown`, `shield_wall_x0_7`, `fortress_hp_x1_12_wall_tower_dwarf_only`, `fortress_repair_pulse_22`, `windstride_plus20_speed`, `grave_might_kill_heals_18`, `grave_chill_three_targets`.

**AI-161e. Art per race** (can run from the moment 161p exists, parallel to everything). One card per race (161e-d, -e, -u): 16 / 17 / 17 painted kinds (section 5.3), `FirstMatchKindArt.Table` entries and `FirstMatchKindArtSheet`. Pins: none. Acceptance: `kind_art_painted_for_all_dwarf_kinds` (and elf, undead), `no_placeholder_for_any_defined_kind`. Conflict note: three art cards edit `FirstMatchKindArt.cs`; give each its own `FirstMatchKindArt.<Race>.cs` partial (table entries added in a `static partial void Register<Race>(Dictionary<>)` hook) to avoid conflicts.

**AI-161f. Computer plays the new races** (after a, b, c, d). `FirstMatchComputer.cs` per section 5.1. Acceptance: `computer_dwarf_builds_tower_first_researches_fortress`, `computer_elf_trains_scout_and_druid`, `computer_undead_two_crypts_necromancer`, `computer_casts_abilities`, plus a 5 x 5 smoke matrix (each race as computer wins or loses against Human without a stall for 20 minutes of ticks, `matrix_no_stall`).

Optional **AI-161g. Elf forest ambush** (concealment, reveal, scout sight x1.1): depends on 161b; touches `FirstMatchVisibility.cs`, `FirstMatchTerrain.cs`, `FirstMatchCombat.cs`.

### Order and parallelism

1. AI-161p first, alone (touches the shared files).
2. Then **a, b, c may run in parallel**: each owns its own `FirstMatchRaces.<Race>.cs` and `FirstMatchFixtureVerifier.<Race>.cs`; the only shared file is the ability layer (put it in card b and let c start rows first, or move the layer into 161p and keep all three parallel; recommended so c does not wait on b). e (art) can run in parallel with all of them once 161p is merged.
3. d after the ability layer, c (needs the Necromancer row) and a (Dwarf heroes); f last.
4. Without the partial-class split in 161p, a, b, c all edit the static constructor and `Role` table in `FirstMatchRaces.cs` and must run sequentially; that is the reason 161p exists.

### Pin impact summary

- Appending `Role.Support` and the new Defines: existing indices (int)Role unchanged, kind strings unchanged, so Human/Orc pins stay, save data does not change for old saves (ability and corpse blocks are optional, versioned; missing = empty).
- The Pace table must equal the current values for every existing kind (Knight 7, Transport 7, Warship 8, Scout 5, Worker 8, else 9); the card p acceptance asserts it.
- `FirstMatchRaces.Opposite` stays Human to Orc, Orc to Human, others to Human, so default setups do not change.
- `FirstMatchBalanceGuard.cs` must gain a per-race snapshot rather than editing existing numbers.

## 8. Observed vs derived

All Phaser behaviour above is **from code reading** at this commit; nothing was observed through play or run through the tests. Elf and Dwarf derived values (HP x0.85, speed x1.1, hero x1.12) are hand-computed from units.ts; the coder should have the card's `*_rows_match_ts` test recompute them from the TS source (a small script printing `unitStats[race]` for every kind, or the existing `tests/races.test.ts` harness) before committing numbers.

## Coordinator decisions (2026-12-14)
- D-161-01: accepted. Dwarf, Elf and Undead get their own kind ids for Scout, Wall, Siege and Warship; the existing shared Human/Orc ids and rows stay unchanged.
- D-161-02: accepted. Siege Pace for the new races is scaled relative to Unity's current 9 (Phaser ratio applied to 9), not Phaser's absolute value.
- D-161-03: Elf forest ambush ships as follow-up AI-161g after AI-161b.
- D-161-04: AI-161p confirms the Unity tick rate against Phaser's before any cooldown is ported and records the conversion factor in this doc.
- AI-161p must not move existing code out of `FirstMatchFixtureVerifier.cs` (other cards merge into it daily); it may add new partial files for new verifiers only.

## D-161-04 finding (AI-161p, 2026-12-14)
- Phaser: `src/shared/match-settings.ts:7` `TICKS_PER_SECOND = 20`, used as `TICK_HZ` by `src/server/match.ts:27`. Unity: the simulation steps at 20 Hz (`FirstMatchSimulation.cs:7`, `FirstMatchRuntime.cs:13` `Step=0.05f`; `FirstMatchSetupScreen.InfoLine` divides ticks by 20).
- **Conversion factor 1:1.** Every Phaser tick value in this spec (cooldowns, active windows, train and build ticks, corpse 34 s = 680 ticks, skeleton 30 s = 600 ticks) is used unchanged in Unity. The `unit_abilities` fixture asserts both 20 Hz sources.

## AI-161p hand-off notes for the race cards
- Rows: fill `Simulation/FirstMatchRaces.<Race>.cs` (`DefineDwarf` / `DefineElf` / `DefineUndead`, already called after Orc). `Unit(role, producer, ...)` takes the producer override (null = untrainable) and optional `pace` and `wood`; `new Stats(..., pace)` for other rows. The Support row of Human/Orc is `FirstMatchRaces.SupportKind` ("Support"); Dwarf reuses it.
- Abilities: `FirstMatchAbilities.Register(kind, new Ability(id, name, cooldown, duration, radius, bonus, effect))` from the Define file. Lasting effects read `FirstMatchAbilities.Active(s, unit)` in the rule that applies them (combat damage, armor, speed); instant effects (Mend, Raise, Grave Chill) are the `effect` delegate, which refuses with a reason code and no cooldown. Save block `MatchState.abilities` (version 0 = unused, stripped in the pinned JSON). The command-card button and the combat hooks are not wired yet: the first card that needs them (AI-161b Steady Aim) adds them.
- Fixtures: implement `VerifyDwarfCard` / `VerifyElfCard` / `VerifyUndeadCard(StringBuilder keys)` in `Editor/FirstMatchFixtureVerifier.<Race>.cs`; append the card's keys to `keys`, they reach the marker through `RaceCardKeys()`.
- Art: implement `RegisterDwarf(Dictionary<string, Entry>)` and `PaintDwarf(stem, team, race, frame, ref sprite)` (and Elf, Undead) in `Runtime/FirstMatchKindArt.<Race>.cs`. Race ints 2-4 and ramps (bronze, green/silver, violet) exist.
- Lobby: `FirstMatchSetup.Offered()` lists registered races, so a Define block alone puts the race card on the lobby (two per row); unregistered Dwarf/Elf/Undead stay hidden and any stored or started choice of them is refused with `RaceSoonToast`.
- Still kind-based for Human/Orc only (race cards extend them): the command card's TRAIN/BUILD button ids (`FirstMatchCommandCard.TrainKind` / `KindOf`), the wall line ghost (`AshAndIronPresentation.ShowWallLine` uses the shared Wall art), `FirstMatchBalanceGuard.Races`.

## Checkpoint AI-161p (2026-12-14)
- Status: Done (pending coordinator merge). Code commit d45ab06 on b6e53e0 in `.tmp/settlement-unity-20261213`.
- Validation: one `FirstMatchFixtureVerifier.RunOpeningEconomy` run, exit 0, marker `AI004_OPENING_FIXTURES_SUCCEEDED ... port_rally=1 race_foundation=1 unit_abilities=1`; `^AI\d+` lines (minus NAV_BUDGET and the marker) identical to `.tmp/pins-current.txt` (540 = 540, 0 diff lines).
- Existing fixture assertions adjusted for the appended role (not pins): role count 22 -> 23, kind count 38 -> 39 (+ reach table +22), the "belongs to both races" check now by role, the art-for-every-kind check skips the untrainable Support row, row copies carry Pace, and the default-JSON tail checks and StripMissiles include the empty `abilities` block.
- Next: AI-161a, AI-161b, AI-161c and AI-161e can start in parallel (see hand-off notes above).

## Checkpoint AI-161c (2026-12-14)
- Status: Done (pending coordinator merge). Code commit 6f04bd2 rebased onto 22ff06d (AI-161a + AI-201) in `.tmp/settlement-unity-20261213`; rebased fixture run exit 0, marker carries dwarf_* and undead_* keys, pins 540/540 identical.
- Validation: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, marker ends `race_foundation=1 unit_abilities=1 undead_rows_match_ts=1 undead_playable=1 corpse_dropped_for_land_unit_expires_34s=1 raise_the_fallen=1`; `^AI\d+` lines (minus NAV_BUDGET and the marker) identical to `.tmp/pins-current.txt` (540 = 540). (A first run stopped on a fixture id collision in the new raise test, fixed in the fixture only.)
- Human/Orc pins: corpses are gated on an Undead seat (Phaser `usesCorpses`), so Human/Orc matches never write the `corpses` block; its default is stripped in `StripMissiles` and appended to the default-JSON tail checks.
- Merge notes: Undead gathering is `FirstMatchRaces.UndeadLoad(s, team, baseAmount)` (Undead.cs), called from AI-161a's `LoadAmount` for non-Dwarf-stone loads; GatherTick only calls `LoadAmount`. One id fallback (AI-161a `RaceKind`) and one CardTap `default:` branch. Fixture kind-count checks use `HumanOrcKindCount()`. Crypt Ranged slots use the Barracks' `cargo` bits (always 0 for Human/Orc). Generic `UNIT ABILITY` button in army slot 1 (AI-161b may replace it).
- Open: Grave Wisp, Bone Catapult and Dread Warship reuse the shared stems in violet (the wisp shows a human face); Undead heroes still cast War Cry / Arrow Storm until AI-161d; summoned skeletons are not yet excluded from army score / hero XP (Phaser match.ts:886, :1440); Ghoul +5 vs workers is not in this card.
- Next: coordinator merges 6f04bd2 (fast-forward on 22ff06d); AI-161b rebases onto it; then AI-161d.

## Checkpoint AI-161b (2026-12-14)
- Status: Done (pending coordinator merge), on 02240bb in `.tmp/lobby-unity-20261213`. Shared hunks (command-card `RaceKind`, `TrainId` scout, wall slot, `ShowWallLine(cells, wallKind)`, Runtime `default:` branches, `HumanOrcKindCount`, race-list fixtures) copied from AI-161a 98811fb so the merge lines up; `HumanOrcKindCount()` is defined in both `FirstMatchFixtureVerifier.Dwarf.cs` and `.Elf.cs`: keep one at merge.
- Elf rows (`FirstMatchRaces.Elf.cs`) recomputed from units.ts; Woodland Scout Pace 4 (round(693 / 162.8); the table above said 5), sight 10; Ballista Pace 7 (D-161-02). The Moon Sanctuary trains Ballista, Warden and Druid: a non-Hall producer's `hero` field now holds Support slot bits (the queue had only two kinds per building; old saves have 0 there).
- Ability hooks (`FirstMatchAbilities`): `Ability(..., lasts)` with `LastsOwnHits`; `ActiveById(s, unitId, kind)`; `HitBonus(s, attackerId, kind, target)` summed in `FirstMatchSimulation.Damage` (melee, retaliation and arrows at landing; `Damage` takes the attacker id). `Tick` keeps a fallen shooter's timer while its arrow flies. Add a `Lasts*` constant + read function + call site per new lasting effect.
- Command card: `UnitAbility` slot (first free of slots 1, 2; label name / "ACTIVE" / seconds), `AbilityCaster`, `UnitAbilityLabel`, `UnitAbilityState`, `CastUnitAbility` (one caster per tap, Phaser order); Runtime casts before the switch. Support units join the Army tab. Later-race TRAIN labels use `ShortName`.
- Missiles: a shooter with range > 127 (Sylvan Archer 140) gets the 12-tick flight cap (its far shots were dropped by `Ensure`).
- Validation: one green `RunOpeningEconomy` after two fix reruns (else-if chain in the elite card, Druid queue slot), marker ends `race_foundation=1 unit_abilities=1 elf_rows_match_ts=1 elf_playable=1 steady_aim=1`; pins 540 = 540, 0 diff. Preview `.tmp/ai161b/elf-kinds.png`.
- Open: Elf heroes still cast War Cry / Arrow Storm and get Deadeye / Iron Will (Phaser gates them to human/orc; AI-161d). Forest ambush AI-161g. Computer Elf AI-161f. Balance guard not extended.
- Next: coordinator merges AI-161b onto main after 98811fb, then AI-161d.

## Checkpoint AI-161b rebase (2026-12-14)
- AI-161b rebased onto be902ce (Dwarf + art + Undead). One `HumanOrcKindCount` (Dwarf.cs), Dwarf's `RaceKind` and single CardTap `default:`, `LoadAmount` the only gather hook. Undead's generic `UNIT ABILITY` button replaced by the AI-161b shared button: Raise the Fallen shows as "RAISE THE FALLEN" (label RAISE / FALLEN, cooldown seconds), `CommandCard.Caster` kept as the card's caster, `CastUnitAbility(s, casterId)` keeps the corpse refusal text and the selection overload calls it. Queue: the Crypt's Ranged bits (`cargo`) and the Moon Sanctuary's Support bits (`hero`) coexist. Woodland Scout Pace 4 noted in the Elf table.
- Validation: one `RunOpeningEconomy` after two compile/fixture fixes (a broken newline literal; the RAISE label read from an empty context now falls back to the card caster), exit 0, marker carries dwarf_*, elf_* and undead_* keys ending `raise_the_fallen=1`; pins 540 = 540, identical.
- 2026-12-15: rebased again onto f7c656c (AI-202 Undead art, no conflicts) as e412c18. One fixture run there: exit 0, marker carries race_foundation, unit_abilities, dwarf_* (6), elf_rows_match_ts, elf_playable, steady_aim, undead_rows_match_ts, undead_playable, corpse_dropped_for_land_unit_expires_34s, raise_the_fallen; `^AI\d+` pins 540 = 540 identical to pins-current.txt (excluding the timing line AI137_NAV_BUDGET and the marker). Next: coordinator merges lobby-20261213 into ai-004-first-unity-match.

## Checkpoint AI-161d (2026-12-15)
- Status: Done (pending coordinator merge). Code commit 36663aa on 164aae7 in `.tmp/settlement-unity-20261213`.
- Player-visible: Dwarf, Elf and Undead heroes show their race skill (STONEHEART AURA, SIEGE COMMAND, MOONSHOT, WINDSTRIDE, GRAVE CHILL, GRAVE MIGHT) on the shared unit-ability button instead of WAR CRY / ARROW STORM; the Stoneguard has SHIELD WALL, the Druid MEND; the Dwarf Foundry card has FORTRESS (CANCEL moves to slot 7). Deadeye, War Cry and Iron Will apply to Human / Orc heroes only (match.ts:1963-1972).
- Rules: new `Lasts*` hooks in `FirstMatchAbilities` (own hits + reach for Moonshot, own hits + 18 HP per kill for Grave Might, Shield Wall incoming x0.7 rounded on hits and skill hits, Stoneheart armor aura, Siege Command +12 vs structures, Windstride one extra movement tick when floor(tick x 20 / 100) advances); instant `Mend` and `GraveChill` effects. Fortress Engineering is an ordinary research job (kind `fortress`) at the Elite building, Dwarf only, one level; its completion is a team bit `MatchAbilities.fortress` (old saves without the key load as 0); `FirstMatchWalls.Fortified` gives wall / tower max HP x1.12 (tiers included, new walls build up to it), HP keeps its fraction, repair pulse 22. Ghoul +5 vs workers (`FirstMatchRaces.GhoulBonus`). Raised skeletons are skipped by `FirstMatchStats.Read` (army count and military gold, match-scoring.ts:52).
- Validation: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, marker carries `shield_wall=1 fortress_engineering=1 mend_heals_three_lowest_25hp=1 undead_summons_excluded=1 ghoul_worker_bonus=1 race_hero_abilities=1` after every earlier key; `^AI\d+` pins (minus AI137_NAV_BUDGET and the marker) 540 = 540, identical to `.tmp/pins-current.txt`. Three runs: one compile error (a newline literal), one fixture-only window off-by-one (tick 0), then green.
- Fixture-only changes to existing code: `Ai161DefaultAbilities` now ends `,"fortress":0`; the Elf "no other ability" check lists the Druid and both heroes.
- Deviations / open: hero XP is not excluded for summoned skeletons because Phaser does not exclude it (awardHeroExperience has no summoned check; :886 and :1440 are army templates and control sites, which Unity does not have). Windstride and Troop Speed add rather than multiply (1 + 0.05 L + 0.2 vs Phaser (1 + 0.05 L) x 1.2). The computer does not cast race skills or research Fortress yet (AI-161f). No Web build.
- Next: coordinator merges 36663aa into ai-004-first-unity-match, then AI-161f (computer race play).

## Checkpoint AI-161f (2026-12-15)
- Status: Done (pending coordinator merge), on 4238584 in `.tmp/settlement-unity-20261213`.
- Player-visible: a Dwarf, Elf or Undead skirmish computer now plays its race (computer.ts race branches): Dwarf builds a Tower before the Range, the Foundry at 50 s, always one Siege Cannon and researches Fortress Engineering when it can pay; Elf trains a Scout (walks to the enemy start: Unity Explore reads the player fog only), the Moon Sanctuary at 65 s, one Druid first, Range at ranged x2; Undead trains a fifth Thrall, a second Crypt at 30 s, the Dark Sanctum at 55 s, Necromancers there (one, two from an army of 14), Crypt order blade, ranged, blade, ranged, polearm plus the other Crypt alternating. Later-race order also adds Phaser's generic Tower after the Range and (not Easy) a Smithy at 100 s. Ready unit / hero race abilities are cast when a seen enemy is within max(radius, 144) px, Support always (Mend, Raise refuse with no cooldown). Support units walk after the lowest-id raider (they cannot take Raid / Advance in Unity).
- Gate: everything runs only when the computer race is not Human / Orc (`FirstMatchComputer.Later`); the Human / Orc paths are unchanged.
- Lobby: no change. `FirstMatchRaces.Opposite` keeps Human -> Orc, others -> Human (pinned). Every non-mirror pair, including Human / Orc vs a later-race computer, starts through `MatchSetup.opponentRace` (asserted in `matrix_no_stall`); there is no UI path to pick it until the picker card.
- Validation: one `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, marker ends `race_hero_abilities=1 computer_dwarf_builds_tower_first_researches_fortress=1 computer_elf_trains_scout_and_druid=1 computer_undead_two_crypts_necromancer=1 computer_casts_abilities=1 matrix_no_stall=1`. Pins: 542 = 542 identical to `.tmp/pins-current.txt`, plus 25 new `AI161F_MATRIX` lines (every pair ends in Defeat of the passive player between tick 2450 and 4973).
- Open: in the passive matrix the Undead computer wins before its Dark Sanctum stands (support=0) and the Dwarf before a Stoneguard (no Shield Wall cast); Phaser order, not a stall. Human / Orc computers still never cast War Cry / Arrow Storm (Phaser does; out of scope, gated). Phaser `strategy` (expansion / defensive / counter) not ported.
