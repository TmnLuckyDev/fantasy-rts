# AI-052 race balance measurements

The lab and its result files are on branch `codex/ai-052-race-table`, not on main, so links into `OpeningsLab` work only there.

## Why Elf wins and Undead loses in full matches

Elf’s lead was largest when both bots used the same opening. Slower Elf melee and lower Bladedancer damage explained about a third of that lead. Undead’s small worker loads and the bot spending on an unused range explained most of its deficit. No tested package passed. The closest scratch package slowed Elf melee (8 → 9 ticks per step), cut Bladedancer damage (20 → 17), increased Undead carry (23 → 25), and sped up the three Dwarf line troops (11 → 9 ticks per step). On fresh seeds, six of ten full-match pairings reached the 35–65% band. Dwarf pulled farther ahead of Undead, and Elf lost more ground to Human and Orc in equal-budget fights. No game rules changed.

The prior match table is the reference. This follow-up uses the Windows .NET SDK 5.0.401 Release lab targeting net5.0, with four isolated serial workers. The experiments change the lab's scratch rules for one race at a time and replay the same scenario in both seats. The Ashford Classic full-match simulation and open-ground arena use their existing entry points. Unity editor, target builds and human PvP are outside this run.

| Requested lever | Compiled values or test |
|---|---|
| Worker price and training | All five pay 60 gold and train in 95 ticks. Every cross-race swap is a no-op. |
| Gathering speed and carry | Work takes 84/96/120 ticks for gold/wood/stone, with worker movement at 8 ticks per cell step everywhere. Loads are 25/25/25, except Dwarf at 25/25/29 and Undead at 23/23/23. Substitute the donor's full load profile. |
| Building cost and time | Hall, barracks, range, farm and tower use the same respective material prices and build times in all five races. The bot never constructs the race-specific walls. |
| Building HP | Dwarf Hall HP is 1,725 versus 1,500 for the other races. The swap includes Hall HP and tower full/foundation HP. Human and Orc 460/92, Dwarf 552/111, Elf 414/83, Undead 390/78. The HP swap preserves tower armor. |
| Population buildings | Every race starts at 10 of 14 population with its hero, and a finished farm adds 10. |
| Training time and movement | Substitute the donor's values across the three roles the bots train, Blade, Polearm and Ranged, in separate tests. |
| Starting units | Each side gets a hall, three workers, three Blade, two Ranged, one Polearm and its hero. Counts and roles are identical. A spawn-only test borrows the donor's initial troop HP. The other troop stat tests apply to both starters and recruits. |
| Hero | Substitute the donor's corresponding hero combat stats, sight and pace. These scripts issue no hero abilities. |
| Additional differences | Test unit price, the Ranged producer, Blade damage, Ranged reach, other combat stats as a group, and Elf forest concealment. |

### Donor screen

The [compiled stats](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-audit.csv) and [768 screen matches](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-screen.csv) cover the race swaps in both directions. Each changed profile played the race that donated its values. There were three scenario seeds per swap, six per bot control, and two seats per seed. The screen reproduced all timing and outcome fields in the 40 control games with identical inputs in the previous table. Other controls use the same named plans and phases with different hero assignments. Wall time was 362 seconds.

Scores count draws as half. Changes below are pooled across the applicable rivals, in percentage points with a 95% paired bootstrap interval resampling scenario seeds across both seats and their shared matchups. Three-seed intervals describe this screen only. A zero-width interval means the measured outcomes never changed in those scenarios.

| One changed factor | Elf score change | Undead score change |
|---|---:|---:|
| Carry profile | −16.7 [−50.0, 0.0] | +20.8 [0.0, 62.5] |
| Building HP | 0.0 [0.0, 0.0] | 0.0 [0.0, 0.0] |
| Troop train time | 0.0 [0.0, 0.0] | −12.5 [−25.0, 0.0] |
| Troop pace | −16.7 [−37.5, 0.0] | −4.2 [−50.0, 37.5] |
| Starting troop HP | +4.2 [0.0, 12.5] | −8.3 [−50.0, 25.0] |
| Hero profile | −4.2 [−12.5, 0.0] | −29.2 [−75.0, 0.0] |
| Ranged producer | 0.0 [0.0, 0.0] | +4.2 [−12.5, 25.0] |
| Trained troop price | 0.0 [0.0, 0.0] | −29.2 [−50.0, 0.0] |
| Blade damage | −16.7 [−50.0, 0.0] | +11.1 [0.0, 33.3] |
| Ranged reach | 0.0 [0.0, 0.0] | 0.0 [−12.5, 12.5] |
| Army combat stat bundle | −4.2 [−12.5, 0.0] | +20.8 [0.0, 62.5] |
| Forest concealment disabled | 0.0 [0.0, 0.0] | |

Elf carry covers only the Dwarf and Undead donor values. Its train time, producer and price differ only against the Undead donor. The army combat bundle changes troop HP, damage, armor, reach, size, strike cooldown and sight together. The smaller Blade damage swap changes only damage. The groups overlap and their effects cannot be added.

With the same rules and plans, applying the producer-aware policy to both seats moved pooled Elf score from 97.9% to 87.5% and Undead from 25.0% to 45.8%. Undead's improvement was 20.8 points [−2.1, 45.8]. This bot policy skips a range that trains none of its intended troops and tries the next planned unit when the first one cannot train. Giving the seats different plan families also brought Elf to 64.6%, a 33.3-point drop [−68.8, 2.1]. Race and plan roles were coupled in that screen, so this figure also includes the effect of getting the stronger plan for a given opening.

### Fresh checks on the causes and the bot

The [624 fresh matches](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-confirm.csv) used seeds 120, 124, 128, 129, 127 and 125, with fresh command phases and both hero picks flipped from the corresponding screen layout. Each change was compared with the current-rules result for the same seats, pair and scenario. Each row below uses 48 games, with 96 per race for the crossed plans. Brackets give paired 95% bootstrap intervals on the change in percentage points.

| Race and intervention | Match score | Change from current rules, same plans |
|---|---:|---:|
| Elf current, same plans | 97.9% | |
| Elf Blade and Polearm 8 → 9 ticks per step | 89.6% | −8.3 [−25.0, 0.0] |
| Elf Bladedancer damage 20 → 17 | 85.4% | −12.5 [−33.3, 0.0] |
| Elf speed and damage together | 81.3% | −16.7 [−31.3, −4.2] |
| Undead current, same plans | 10.4% | |
| Undead carry 23 → 25 | 46.9% | +36.5 [13.5, 59.4] |
| Undead, skip unused range only | 37.5% | +27.1 [6.3, 50.0] |
| Undead, skip unused range and retry failed training | 37.5% | +27.1 [6.3, 52.1] |
| Undead carry 23 → 25 and skip unused range | 64.6% | +54.2 [29.2, 81.3] |
| Elf current, crossed plans in both assignments | 67.7% | −30.2 [−47.9, −11.5] |
| Undead current, crossed plans in both assignments | 34.4% | +24.0 [8.3, 39.6] |

Elf scored 100%, 100% and 93.8% with both sides on rush, economy and towers respectively. Its lead therefore spans all three families when both bots use the same family. Giving the races different plans and then exchanging those plans between the races reduced Elf’s score in all four pairings. Elf still scored 62.5% against Human, 66.7% against Orc and Dwarf, and 75.0% against Undead. The equal-budget arena tests open-ground trades. Movement and damage can also matter in map fights, where reinforcement and approach timing vary. The intervention measures their full-match effect together and does not isolate those mechanisms. With both rule changes Elf still stood 31.3 points above even. With crossed plans and current rules it stood 17.7 points above even. We did not combine those interventions, so the two effects overlap by an unknown amount.

The range costs 100 wood, 40 stone and 155 build ticks. Bone Archers train at the Crypt and the tested mix uses no range-trained Undead unit. The policy was applied symmetrically and only skips a range when every intended troop trains elsewhere. The extra training retry gave the same pooled score as skipping the range alone. Raising carry still helped by 27.1 points [8.3, 47.9] even with the range skipped. Together the changes removed the pooled deficit and overshot even by 14.6 points. The resulting score interval was 33.3–91.7%, so individual matchup balance remains uncertain. The checks did not isolate the remaining map, formation or hero effects. Wall time was 350 seconds.

### Proposal screen

The [six-seed grid](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-grid.csv) tested all ten different-race pairs with both seats for each setting. The two-field packages each moved Undead carry from 23 to 25 per resource. Pairing that with Elf Blade damage 20 → 17, or pairing it with Elf Blade/Polearm movement from 8 to 9 ticks per step, left eight pairs outside 35–65% in each case.

The closest tested package made both Elf changes and moved Dwarf Blade/Polearm/Ranged movement from 11 to 9 ticks per step. Four pairs still missed. Human scored 83.3% against Orc and 25.0% against Elf. Orc scored 33.3% against Elf and Dwarf scored 29.2% against Elf. Against the same six scenarios in the existing baseline, Dwarf improved from 0.0% to 29.2% against Elf [4.2, 62.5 points] and Orc improved from 4.2% to 33.3% [0.0, 62.5 points].

### Full matches on seeds held out from package selection

The [480 full matches](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-holdout.csv) replayed the current rules and the closest package on seeds 120–131. The package was selected using the earlier grid before any of these results were available. All 12 opening layouts and both seats were represented in each pair. The table gives the score of the first race. Brackets give paired 95% bootstrap intervals on the change in percentage points. Wall time was 293 seconds.

| Race pair | Current | Package | Change in first race’s score |
|---|---:|---:|---:|
| Human vs Orc | 50.0% | 50.0% | 0.0 [0.0, 0.0] |
| Human vs Dwarf | 72.9% | 58.3% | −14.6 [−45.8, 16.7] |
| Human vs Elf | 12.5% | 35.4% | +22.9 [4.2, 45.8] |
| Human vs Undead | 83.3% | 56.3% | −27.1 [−54.2, −4.2] |
| Orc vs Dwarf | 64.6% | 41.7% | −22.9 [−52.1, 6.3] |
| **Orc vs Elf** | 10.4% | **16.7%** | +6.3 [−4.2, 20.8] |
| Orc vs Undead | 83.3% | 58.3% | −25.0 [−45.8, −8.3] |
| **Dwarf vs Elf** | 4.2% | **33.3%** | +29.2 [12.5, 45.8] |
| **Dwarf vs Undead** | 70.8% | **75.0%** | +4.2 [−8.3, 16.7] |
| **Elf vs Undead** | 95.8% | **75.0%** | −20.8 [−45.8, 0.0] |

The package cut the number of failing pairs from eight to four. Orc still scored only 16.7% against Elf. Dwarf gained 29.2 points against Elf and missed by 1.7 points. Undead improved against Human, Orc and Elf and lost another 4.2 points against Dwarf, with considerable uncertainty on that loss. Human vs Orc scored 83.3% in the discovery subset and 50.0% on fresh seeds, under either ruleset. That difference shows how much the result can depend on the sampled opening and hero scenarios. No package tested met the full-match gate.

### Equal-budget check on fresh arena seeds

The [720 current bouts](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-arena-current.csv) and [720 package bouts](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/causes-arena-package.csv) use the ten race pairs, seeds 120–155, both seats and the same 2,640 gold-plus-wood troop budget and hero setup as the arena baseline. The pairings used identical arena, army mix, starting gap, hold order and heroes for both rulesets. Wall times were 69 and 37 seconds.

No pair met the existing clearly-worse threshold of a widening of at least 10 points with its paired 95% interval excluding zero. Human’s arena lead over Elf grew from 13.5 to 18.3 points, a widening of 4.9 [0.6, 8.9]. Orc’s lead over Elf grew from 7.0 to 13.6, a widening of 6.6 [−1.1, 11.6]. Dwarf went from trailing Elf by 7.3 points to leading by 0.3. Elf’s lead over Undead shrank from 8.7 to 3.0. The proposed carry change leaves army stats intact, and Undead’s arena scores against unmodified Human and Orc were identical in both runs. The full-match misses rule out the package even though it passed the arena threshold.

**Checkpoint — AI-052, Complete.** Owner Codex. The report, lab controls and CSVs record the tested settings and both decisions. The .NET 5.0.401 Release scratch build passed on Windows with the existing unused Plan.Elites warning. Checks confirmed scenario counts, both seats, paired arena and full-match inputs, and exact Human–Orc replay across the held-out settings. Local quota data was unavailable. The measured effects apply to scripted play on Ashford Classic and the open arena. Human PvP, Unity and alternative maps were outside this check. **Next action:** rerun the current-rules full-match race table with the range-aware bot before using it as a balance gate.

### Reproduce this follow-up

Run in the lab directory with no LAB_ tuning variables set. The runner uses four isolated processes and only changes rules in the ignored scratch build.

~~~powershell
node race-tuning.mjs build
node race-tuning.mjs run causes-screen causes screen
$package = 'elf:blade-damage:17+elf:pace:human+undead:carry:25+dwarf:pace:human'
node race-tuning.mjs run causes-grid causes grid 'elf:blade-damage:17+undead:carry:25' 'elf:pace:human+undead:carry:25' $package
$cases = Import-Csv results/race-table/causes-confirm.csv | ForEach-Object { "$( $_.raceA )/$( $_.raceB )/$( $_.change )/$( $_.policy )" } | Select-Object -Unique
node race-tuning.mjs run causes-confirm causes confirm @cases
node race-tuning.mjs run causes-holdout causes holdout current $package
node race-tuning.mjs run causes-arena-current cause-arena current
node race-tuning.mjs run causes-arena-package cause-arena $package
node causes-report.mjs confirm causes-confirm
node causes-report.mjs holdout causes-holdout
node causes-report.mjs arena causes-arena-package causes-arena-current
~~~

## Previous baseline and counter study

**No safe package was found.** Early attacks won 6 of 320 games with starting heroes. Elf and Undead basic melee had no strong counter in the six-mix screen. Elf led every race in full matches, and Undead trailed every race.

The tested package created Elf and Undead melee counters and narrowed the Orc–Elf full-match gap. It widened three arena gaps and still left Elf and Undead rushes below the target. No game numbers changed.

## Numbers in the combined scratch package

| Race | Basic melee gold | Basic ranged damage | Basic ranged HP |
|---|---|---|---|
| Human | Footman 75 → 85 | Archer 13 → 19 | 66 |
| Orc | Grunt 75 → 85 | Spearman 13 → 19 | 66 |
| Dwarf | Ironbreaker 75 → 85 | Thunderer 17 → 21 | 74 |
| Elf | Bladedancer 75 → 85 | Sylvan Archer 17 → 18 | Sylvan Archer 56 → 50 |
| Undead | Skeleton Warrior 60 → 64 | Bone Archer 13 → 16 | 56 |

Worker train time is 95 → 160 ticks for all races. [Current stats](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/current-numbers.csv) and [combined stats](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/candidate-numbers.csv) come from the compiled lab rules.

## Step 1. Opening baseline with starting heroes

**Status: complete. No rules package recommended.** AI-052 depends on the AI-052 openings lab and the AI-459 starting-hero rules at source `ac96af38` (current-main parent `0376c4f3`). Release build passed with .NET SDK 5.0.401 on Windows, targeting net5.0. No Unity or browser. Up to four parallel matches.

The lab passes the two resolved hero picks into the same simulation start used by the game. It asserts the expected race and hero per seat on every match. The [start check](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/starts.csv) covered both picks and both seats in all five races. Each seat starts at 10 of 14 population on Ashford Classic, with 300 gold, 180 wood and 120 stone. The bot commands the hero as part of the army and counts it toward its attack threshold.

Each cell covers all 16 opening-variant combinations in both seats, with the four hero pairings balanced across variants. Entries are first-plan wins / second-plan wins / draws, from the older hero-free run to the new run.

| Race | Rush vs economy | Rush vs towers | Economy vs towers |
|---|---|---|---|
| Human | 0/32/0 → 3/29/0 | 0/32/0 → 0/32/0 | 13/19/0 → 19/13/0 |
| Orc | 2/30/0 → 3/29/0 | 0/32/0 → 0/32/0 | 12/20/0 → 18/14/0 |
| Dwarf | 0/32/0 → 0/32/0 | 0/32/0 → 0/32/0 | 10/22/0 → 16/16/0 |
| Elf | 1/31/0 → 0/32/0 | 1/31/0 → 0/32/0 | 10/22/0 → 13/18/1 |
| Undead | 0/32/0 → 0/32/0 | 0/32/0 → 0/32/0 | 11/21/0 → 14/18/0 |

Median game length fell in all 15 cells compared with the earlier rounded times. Undead economy vs towers fell from 4.9 to 3.18 simulation minutes. The earlier figures use a different source revision. In the 96-game [same-build Human control](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/openings-control-human.csv), disabling the starting-hero package reproduced the earlier Human win counts exactly. Enabling it gave rush three wins against greed and moved economy from 13 to 19 wins against towers. The median first attack order in both Human rush pairings moved from 0.60 to 0.41 simulation minutes. The control isolates the starting-hero package, including its initial population cap. The older source and its limitations are recorded in [the opening report](ai-052-openings.md).

The [opening CSV](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/openings-heroes.csv) has 480 results. One Elf match reached the 25-minute limit. Wall time was about 4½ minutes.

## Step 2. Current-rules race tables

The full match test pairs each race with itself and each other race. Each unique pairing uses 12 deterministic scenario seeds and flips seats while holding the scenario fixed. Seeds vary the opening variant, hero selections and the command phase. Both bots run the same plan in each match. Each cell represents 24 matches, with 360 unique matches across the triangular table. The diagonal is labeled-side performance in mirror matches and is included as a control. Off-diagonal cells below the diagonal show the complementary result from the same matches. Row score gives a win one point and a draw half a point. Intervals are approximate 95% Wilson intervals using 12 seat-pair seeds as the effective sample size.

The combat table uses 36 seeds per unique pairing and the same seat flip, for 72 battles per cell and 1,080 unique battles. The full cross of six mixes (Blade, Polearm, Ranged, Heavy, Blade plus Ranged, Polearm plus Ranged) costs about 2,640 gold plus wood per army, rounded within half a unit, with one starting hero per side. The seed varies hero picks, starting gap, open arena and who initially holds. The score is the difference in the fraction of initial army value left, weighted by health. Starting heroes participate and their listed unit costs count in this score. The budget applies to the remaining troops. Brackets give a 95% bootstrap interval resampling entire seat pairs. These intervals describe variation among scripted scenarios.

### Full matches under current rules

Row’s match score in percent [interval]. The west seat won 181 and east won 174, with five draws. Elf led every matchup, including 24 wins out of 24 against Dwarf. Undead lost ground to every other race. The point estimate for Dwarf vs Undead is uncertain.

| Row / column | human | orc | dwarf | elf | undead |
|---|---|---|---|---|---|
| human | 45.8 [22.3, 71.4] | 66.7 [39.1, 86.2] | 83.3 [55.2, 95.3] | 18.8 [5.7, 47.0] | 83.3 [55.2, 95.3] |
| orc | 33.3 [13.8, 60.9] | 62.5 [35.4, 83.5] | 79.2 [50.9, 93.3] | 8.3 [1.5, 35.4] | 81.3 [53.0, 94.3] |
| dwarf | 16.7 [4.7, 44.8] | 20.8 [6.7, 49.1] | 54.2 [28.6, 77.7] | 0.0 [0.0, 24.3] | 62.5 [35.4, 83.5] |
| elf | 81.3 [53.0, 94.3] | 91.7 [64.6, 98.5] | 100.0 [75.7, 100.0] | 37.5 [16.5, 64.6] | 91.7 [64.6, 98.5] |
| undead | 16.7 [4.7, 44.8] | 18.8 [5.7, 47.0] | 37.5 [16.5, 64.6] | 8.3 [1.5, 35.4] | 56.3 [30.3, 79.2] |

### Equal-budget combat under current rules

Row’s remaining-value advantage in percentage points [interval]. The full-match Elf lead does not carry over to staged fights. Human has a positive interval against Dwarf and Undead in this sample.

| Row / column | human | orc | dwarf | elf | undead |
|---|---|---|---|---|---|
| human | 3.4 [-10.5, 17.2] | 8.0 [-6.2, 21.7] | 13.7 [0.6, 26.4] | 9.1 [-3.5, 21.2] | 15.2 [1.3, 28.2] |
| orc | -8.0 [-21.7, 6.2] | 1.5 [-12.4, 15.2] | 10.0 [-3.2, 22.6] | 5.0 [-7.4, 17.0] | 9.8 [-4.3, 23.3] |
| dwarf | -13.7 [-26.4, -0.6] | -10.0 [-22.6, 3.2] | 2.8 [-10.1, 15.8] | -6.8 [-19.8, 6.5] | 2.6 [-11.1, 16.5] |
| elf | -9.1 [-21.2, 3.5] | -5.0 [-17.0, 7.4] | 6.8 [-6.5, 19.8] | 0.5 [-12.7, 13.5] | 3.8 [-10.3, 17.6] |
| undead | -15.2 [-28.2, -1.3] | -9.8 [-23.3, 4.3] | -2.6 [-16.5, 11.1] | -3.8 [-17.6, 10.3] | 1.5 [-13.7, 16.1] |

Evidence: [360 full matches](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/race-current.csv), 257 wall seconds. [1,080 arena bouts](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/arena-current.csv), 63 wall seconds. Release build passed with the existing unused `Plan.Elites` warning.

## Step 3. Scratch candidates

A melee counter passed the initial screen when a mix beat Blade by more than 10 points, another mix beat that mix by more than 10, and pure Ranged lost at least one fight by more than 10. The six-mix screen used four seeds in both seats for each of the 15 distinct mix pairs (120 bouts per set), at the same 2,640 budget as the race table. The search started with one changed field and added a second lever where needed. It sampled stated settings rather than trying every integer or combination.

For the early-attack check, the target is to win 30–70% against worker-first economy and under 30% against each of the early-barracks and tower defenses. A credible rush must punish a gamble on economy while leaving deliberate defenses viable.

For race safety, a pair gets clearly worse if its score moves at least 10 percentage points farther from even and the 95% paired bootstrap interval for that widening excludes zero. The same test applies to the arena score’s distance from zero. The bootstrap keeps both seats of a seed together and compares the same seed across packages. It does not adjust for multiple comparisons, so borderline results need confirmation.

### What the screen found

- **Elf.** Today Blade beats pure Ranged by 28.9 points. A 5-gold Blade increase left a 10.3-point Blade lead. Extra ranged damage or HP and a lower ranged price often left pure Ranged without a solid loss. The smallest passing package found by amount of change raised Blade gold by 10, raised Ranged damage by 1 and cut Ranged HP by 6. Pure Ranged beat Blade by 43.4 points and lost to Polearm plus Ranged by 11.5. The alternative with two fields changed (Blade +15 gold, Ranged −9 HP) gave a 24.1-point win and a 13.1-point loss. The combined test uses the smaller price and HP movements.
- **Undead.** Blade +4 gold with Bone Archer +3 damage was the smallest passing package tested. Pure Ranged beat Blade by 33.9 points and lost to Heavy by 13.8. Blade +8 and ranged +2 missed the screen by itself. At +8 and +2, cutting Bone Archer gold by 3 or adding 3 HP also passed, with an additional changed field.

Evidence: [Elf first screen](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/screen-elf.csv) and [Elf follow-up](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/screen-elf-more.csv). [Undead first screen](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/screen-undead.csv) and [Undead follow-up](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/screen-undead-more.csv). Together they contain 3,720 staged bouts across 31 settings, including the two current-rule settings.

The expanded 12-mix check repeated the Elf and Undead counter chains at the same budget, with 528 bouts each. Elf Ranged also lost to Heavy plus Marksman by 16.3 points. Undead Ranged still lost to Heavy by 13.8. [Elf expanded check](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/counters-candidate-elf.csv) and [Undead expanded check](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/counters-candidate-undead.csv).

The opening check at 125 worker ticks produced two rush wins in 16 against greed in each race and zero against each deliberate defense. That is below the early-attack target.

### Early attacks during the worker timing sweep

Each entry is rush wins out of 16 against worker-first economy. Across the six timings, rush won 0 of 16 in every cell against each race’s early-barracks and tower defenses. The sweep used eight scenarios mirrored across seats, with four rush variants and two defense variants.

| Worker ticks, today 95 | Elf vs greed | Undead vs greed |
|---|---:|---:|
| 125 | 2 | 2 |
| 140 | 2 | 2 |
| 160 | 2 | 3 |
| 190 | 2 | 3 |
| 220 | 2 | 3 |
| 260 | 4 | 3 |

None reached the target in either race. The raw `early-*-elf-undead.csv` files are in the [lab results](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table). The combined table uses **160 ticks** (8 seconds vs 4.75 today). It gave the same wins as 190 and 220 and was a smaller pacing change than 260, which still fell short.

### Measurement integrity

The first 190-tick attempt exposed a shared terrain-cache race in the parallel lab. The game’s cache is single-thread owned. The lab now runs four serial shards in separate .NET processes and restores the original row order. No simulation source was edited for the fix. The 190-tick replay completed. Replaying all 360 current full matches and 1,080 current bouts in isolated processes reproduced every CSV field. All 480 hero opening games also reproduced every CSV field. The 96 selected 160-tick opening checks and both 528-bout expanded counter checks also reproduced every field in isolated replays.

### Full matches with the combined package

Row’s match score in percent [interval]. Same 12 seeds and seat swap, 24 matches per cell and 360 unique games. West won 174 and east won 184, with two draws.

| Row / column | human | orc | dwarf | elf | undead |
|---|---|---|---|---|---|
| human | 47.9 [23.8, 73.0] | 62.5 [35.4, 83.5] | 72.9 [44.8, 89.9] | 37.5 [16.5, 64.6] | 91.7 [64.6, 98.5] |
| orc | 37.5 [16.5, 64.6] | 50.0 [25.4, 74.6] | 70.8 [42.8, 88.7] | 33.3 [13.8, 60.9] | 95.8 [69.9, 99.6] |
| dwarf | 27.1 [10.1, 55.2] | 29.2 [11.3, 57.2] | 50.0 [25.4, 74.6] | 12.5 [2.9, 40.2] | 62.5 [35.4, 83.5] |
| elf | 62.5 [35.4, 83.5] | 66.7 [39.1, 86.2] | 87.5 [59.8, 97.1] | 45.8 [22.3, 71.4] | 87.5 [59.8, 97.1] |
| undead | 8.3 [1.5, 35.4] | 4.2 [0.4, 30.1] | 37.5 [16.5, 64.6] | 12.5 [2.9, 40.2] | 41.7 [19.3, 68.0] |

Orc vs Elf moved toward even from 8.3% to 33.3% Orc score, an improvement of 25.0 points [4.2, 41.7]. Human vs Elf improved by 18.8 points [−2.1, 35.4] and Dwarf went from 0 to 3 wins out of 24 against Elf. The trade-off was Undead vs Orc, where Undead fell from 18.8% to 4.2%. That widened the gap by 14.6 points [0.0, 33.3], right on the uncertainty cutoff. Undead lost ground to Human as well, from 16.7% to 8.3%. No distinct-race full-match pair met both parts of the clearly-worse test.

### Equal-budget combat with the combined package

Row’s remaining-value advantage in percentage points [interval]. Same 36 seeds and seat swap, 72 bouts per cell and 1,080 unique bouts.

| Row / column | human | orc | dwarf | elf | undead |
|---|---|---|---|---|---|
| human | 4.9 [-5.6, 14.7] | 11.0 [0.4, 20.8] | 31.4 [22.6, 39.2] | 32.5 [22.2, 41.9] | 21.8 [10.0, 33.5] |
| orc | -11.0 [-20.8, -0.4] | 3.0 [-8.6, 14.3] | 20.4 [9.9, 30.3] | 25.9 [14.1, 36.6] | 18.8 [6.5, 30.9] |
| dwarf | -31.4 [-39.2, -22.6] | -20.4 [-30.3, -9.9] | 3.1 [-7.8, 14.2] | 2.5 [-9.6, 14.3] | -8.7 [-20.0, 3.3] |
| elf | -32.5 [-41.9, -22.2] | -25.9 [-36.6, -14.1] | -2.5 [-14.3, 9.6] | 1.9 [-10.4, 13.7] | -9.1 [-21.9, 3.8] |
| undead | -21.8 [-33.5, -10.0] | -18.8 [-30.9, -6.5] | 8.7 [-3.3, 20.0] | 9.1 [-3.8, 21.9] | 1.8 [-12.3, 15.7] |

Three pairings met the clearly-worse test. All figures below are percentage points.

| Pair and favored race | Current arena lead | Candidate arena lead | Widening [paired 95% interval] |
|---|---:|---:|---:|
| Human vs Dwarf | 13.7 | 31.4 | 17.7 [3.9, 31.3] |
| Human vs Elf | 9.1 | 32.5 | 23.4 [12.8, 33.2] |
| Orc vs Elf | 5.0 | 25.9 | 20.9 [7.8, 29.6] |

Dwarf vs Elf moved 4.3 points closer to even, with a wide interval [−10.7, 14.8] on that improvement. The package is rejected on the three clear deteriorations and the unmet early-attack target. The successful local Elf and Undead counter chains are leads for further measurement only.

Evidence: [360 candidate full matches](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/race-candidate.csv), 215 wall seconds, and [1,080 candidate arena bouts](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/arena-candidate.csv), 44 wall seconds. The isolated current runs took 218 and 101 wall seconds, respectively.

## What these bots cannot tell us

The full-match bots use fixed build plans and read enemy positions directly. Players need to scout through fog, interpret what they find, and change course. The bots issue group advances and can raid workers in one plan. They do not kite, focus fire deliberately, retreat tactically, cast active abilities, build walls or research upgrades. They do not recruit Heavy or Marksman in these plans, so the arena counters are tests of combat trades when those armies are already available. Arena fights remove terrain from the battle strip, so chokepoints and approach routes can change the outcome in a map fight. The opening checks sample the full starting-hero package, including its initial population cap.

The Human, Orc and Dwarf unit changes came from the earlier work and were tested here in the combined race tables. The local Elf and Undead counter chains were only checked at the 2,640 budget. This is the shared C# rules simulation in .NET on Windows. Human PvP, touch controls, player perception of fairness, Unity runtime and online Quantum behavior were outside the measurement environment. The intervals describe this bot schedule on this map.

## Reproduce the race tables

From the worktree root in PowerShell, with .NET SDK 5.0.401 and Node 24:

```powershell
$l = 'unity/QuantumSim/Tools/OpeningsLab'
dotnet build $l -c Release -m:1
node "$l/race-tuning.mjs" current race-current race-table
node "$l/race-tuning.mjs" current arena-current arena-table
node "$l/race-tuning.mjs" build
$env:LAB_WT = '160'
$env:LAB_BLADE = '10'
$env:LAB_RD_HUMAN = '6'
$env:LAB_RD_ORC = '6'
$env:LAB_RD_DWARF = '4'
$env:LAB_BLADE_ELF = '10'
$env:LAB_RD_ELF = '1'
$env:LAB_RHP_ELF = '-6'
$env:LAB_BLADE_UNDEAD = '4'
$env:LAB_RD_UNDEAD = '3'
node "$l/race-tuning.mjs" run race-candidate race-table
node "$l/race-tuning.mjs" run arena-candidate arena-table
```

The runner writes CSVs in the lab and selects four isolated .NET worker processes. The scratch rules compile under the lab’s ignored `obj/` folder. This branch changed only the lab and this report. `unity/Assets/` and Phaser are identical to the starting revision.

**Next action:** review the report and decide whether to test the Elf and Undead counter changes in human PvP.
