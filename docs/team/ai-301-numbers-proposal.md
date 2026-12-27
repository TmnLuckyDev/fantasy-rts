| Skill | What the player sees it do | Proposed number | Why |
| --- | --- | --- | --- |
| 22 Shoulder Charge | The Warden rushes a visible enemy, hits for 20 and slows it for 1 second. | **25% slower**. Keep the 4-cell dash and 12-second cooldown. Require an open path into melee reach. | A normal Unity hero loses about half a cell of movement, so the dash closes a gap without giving the stronger melee hero a long lock. |
| 27 Spotter’s Flare | A flare lights up fog in an 8-cell circle for 6 seconds. Cooldown 20 seconds. | **5-cell cast range (160 px)**, including into fog. The reveal counts as scouting. | It can scout up to 13 cells from the hero, like Phaser’s scout, but the hero has to move forward to probe farther. |
| 28 Caltrop Line | Spikes slow enemies crossing a 4-cell line by 30%. The line lasts 6 seconds. Cooldown 18 seconds. | **4 cells to the line’s midpoint (128 px)**. Preview the line across the aim direction, snapped to the grid. | The captain has to approach the choke, and the enemy can go around the ends. |
| 29 Marked Quarry | A visible enemy unit is marked and takes 4 extra damage per hit from your units for 6 seconds. Cooldown 14 seconds. | **4-cell cast range (128 px)**. | The captain steps inside normal bow reach before giving the whole army a focus-fire bonus. |
| 35 Fire Pot | A pot bursts on visible ground, hits up to four visible enemy land units for 14 and burns each for 3 per second for 3 seconds. Cooldown 14 seconds. | **4-cell cast range (128 px), 2-cell blast radius (64 px)**. | The small splash is forgiving to aim and rewards hitting a clump without using the draft’s much wider blast. |
| 37 Pace Breaker | The Raider breaks off its own fight and runs 30% faster for 4 seconds. Cooldown 12 seconds. | **4 seconds without automatically attacking or chasing**. Clear its current attack or chase, keep a move order, and let an explicit attack resume fighting early. | The speed boost buys about 2.7 cells on open ground while enemies can still chase and hit. |
| 38 Raider’s Mark | A visible worker or building takes 25% extra damage from your units for 6 seconds. Cooldown 16 seconds. | **3-cell cast range (96 px)**. | The Raider has to close on the economy and expose itself to any nearby tower before boosting the raid. |
| 39 Hamstring Dart | A dart hits a visible enemy unit for 12 and cuts its speed in half for 2 seconds. Cooldown 8 seconds. | **4-cell cast range (128 px)**. | It reaches three cells less than Pinning Shot because the slow is stronger and comes back sooner. |

## First fights and thumb aiming

Phaser has fixed signatures and no counterpart for these eight skills. Unity shares its 30/158 px melee/bow base ranges and 13/11-second War Cry/Arrow Storm cooldowns. Unity Human and Orc heroes take 9 ticks per straight cell at 20 ticks per second. Workers take 8 and scouts 5. The Pathfinder sees 6 cells and the scout 9. Unity’s tower has 205 px of base reach, and Pinning Shot and Hurled Axe reach 224 px with 9- and 10-second cooldowns. [Phaser heroes](../../src/shared/heroes.ts), [Phaser units](../../src/shared/units.ts), [Phaser sight](../../src/server/visibility.ts), [Unity heroes](../../unity/Assets/AshAndIron/Simulation/FirstMatchHeroes.cs), [Unity unit stats](../../unity/Assets/AshAndIron/Simulation/FirstMatchRaces.cs), [Unity scout](../../unity/Assets/AshAndIron/Simulation/FirstMatchScout.cs), [AI-301 design §7](ai-301-hero-customisation-design.md), [Implemented and pending skills](ai-301d-skills.md)

Both sides start at level 1 with their signature and existing innate passive where applicable. Keep kit skills locked until manually learned at level 2 (60 XP), which can happen during a fight. AI-459 already measured a clear Vanguard advantage. Shoulder Charge and Hamstring Dart can secure the first hero kill, Marked Quarry can decide a focus-fire race, and Fire Pot or Caltrop Line can swing a packed fight at a choke. Raider’s Mark can swing an early base raid. Flare changes what players know, and Pace Breaker can save the Raider. Watch Arrow Storm plus Fire Pot at level 2 and Pinning Shot plus Marked Quarry from level 3. [Starting-hero measurements](ai-459-start-hero.md), [Learning rules](ai-301c-loadout-rules.md)

Use 48-point minimum buttons, a range ring and a target or footprint preview. Snap to the closest eligible visible target under the reticle and highlight it before release. A missed or cancelled cast spends no cooldown. [Design §8](ai-301-hero-customisation-design.md)

## Standard kit and rank 2

**Standard / Auto** should equip three preset skills to learn later, alongside the hero’s current signature and innate passive where applicable. Warden gets Rallying Horn, Brace and Banner Plant. Marksman-Captain gets Quickdraw, Flare and Caltrops. Warchief gets Blood Rush, Thick Hide and Hurled Axe. Tusk Raider gets Fire Pot, Scavenger and Pace Breaker. Other races use their current signature. Keep talents and relics out of this slice. Auto stays useful throughout the match and all gameplay options follow the same play rules for both players, with zero purchases or ads. [D-301 decisions and Standard kit draft](ai-301-hero-customisation-design.md), [Standard kit conflict](ai-301c-loadout-rules.md)

**Rank 2** is a later balance pass. Spend one match point at level 3 (140 XP) or later to upgrade a known skill. Propose one modest improvement per skill and keep its other numbers, including cast reach and cooldown. This limits burst and control stacking compared with the draft’s roughly 40% boost plus a rider. [Design §§6–7](ai-301-hero-customisation-design.md)

- **Signatures:** War Cry +10 damage. Arrow Storm 28 power.
- **Warden:** Horn +20% speed, Brace 35% damage reduction, Charge 24 damage, Banner 6 seconds, Last Stand heals 25% max HP.
- **Marksman-Captain:** Pinning Shot 22 damage, Quickdraw +30% attack speed, Flare 7 seconds, Caltrops last 7 seconds, Quarry +5 damage per hit.
- **Warchief:** Blood Rush +6 damage, Cleave 35% splash, Thick Hide reduces hits by 3, Roar lasts 5 seconds, Axe 26 damage.
- **Tusk Raider:** Fire Pot 17 initial damage, Scavenger heals 8 HP, Pace Breaker +35% speed, Raider’s Mark +30% damage taken, Dart 15 damage.

## Main menu

1. **Recommended.** Keep the sixth **Your Hero** card. Inside its existing picker, put a **Kit: Auto** button beside the hero choice when a hero has a skill pool. Tapping it opens a bottom sheet with five skills and three selections, then returns to the same picker. Keep **Pick for me** on Auto for whichever hero is rolled.
2. Keep the same card and let the existing picker switch between **Hero** and **Kit** tabs. Show Auto and the three selected skills on the Kit tab. In either version, **Play Now** stays in place. In PvP each seat chooses privately before ready, and kits are shown at spawn. [Current hero picker](../../unity/Assets/AshAndIron/Runtime/FirstMatchFlow.Hero.cs), [Online picker plan](ai-301-hero-customisation-tech-plan.md)

**AI-301 checkpoint.** Owner Codex. Status ready for user decision. Depends on AI-270 and the landed AI-301c/d and AI-459 rules. Changed this report only. Acceptance evidence is the eight decisions above, checked against Phaser, design and Unity source on `codex/round-20261227c`. Balance, phone aiming and PvP were not tested. **Exact next action:** user accepts the proposal as written or names the rows to revise before implementation.
