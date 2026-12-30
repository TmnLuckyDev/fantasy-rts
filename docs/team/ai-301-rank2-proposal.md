# AI-301r2 · Standard hero kits at rank 2

**Ready for approval.** Owner Codex. Based on AI-301’s [numbers](ai-301-numbers-proposal.md), [hero buttons](ai-301i-hero-buttons.md) and [computer kit](ai-486-computer-kit.md) at `bcffc05c`. Spend one match skill point at hero level 3 (140 XP) or later to improve a skill you already know. Cast reach, cooldown and all other effects stay the same.

| Skill | What it does today | What rank 2 would do |
| --- | --- | --- |
| Warden · Rallying Horn | Nearby allied land troops move 15% faster for 5 seconds. | Move 20% faster. |
| Warden · Brace | The Warden takes 30% less damage from hits for 4 seconds. | Take 35% less damage. |
| Warden · Banner Plant | Nearby allied land troops take 2 less damage per weapon hit while near the banner, for 5 seconds. | The banner lasts 5¼ seconds. |
| Marksman-Captain · Quickdraw | Fires about 25% faster for 5 seconds. | Quickdraw lasts 5½ seconds. |
| Marksman-Captain · Spotter’s Flare | Reveals the chosen area for 6 seconds. | Reveal it for 7 seconds. |
| Marksman-Captain · Caltrop Line | Enemies crossing the line move 30% slower. The line lasts 6 seconds. | The line lasts 7 seconds. |
| Warchief · Blood Rush | Moves 20% faster and deals 5 more damage per weapon hit for up to 4 seconds, ending on a kill. | Deal 6 more damage per weapon hit. |
| Warchief · Thick Hide | Takes 2 less damage per weapon hit and moves 5% slower. Always active once learned. | Move 3% slower instead of 5% slower. |
| Warchief · Hurled Axe | Hits one visible enemy for 22 damage before armor. | Hit for 25 damage before armor. |
| Tusk Raider · Fire Pot | Hits up to four enemies in the blast for 14 damage before armor, then burns them for 3 per second for 3 seconds. | Hit for 15 initial damage before armor. |
| Tusk Raider · Scavenger | Recovers 6 health when the Raider lands a kill. | Recover 8 health per kill. |
| Tusk Raider · Pace Breaker | Breaks off combat and moves 30% faster for 4 seconds. | Move 35% faster. |

## Scratch lab results

Each computer row is 24 paired matches per column on Ashford Crossing Classic. The lab used both heroes per race, with 12 Average and 12 Good scripted player runs. Both sides got a Standard kit. First skill choices rotated in both columns, and the rank 2 column let each side spend one earned point on its first skill. Mean length includes matches still going at the 12-minute cap. Results are from the scripted player’s side.

| Match | Rank 1 only · wins / losses / held · mean | Rank 2 available to both · wins / losses / held · mean |
| --- | --- | --- |
| Human vs Orc · Normal | 12 / 11 / 1 (50%) · 6:14 | 15 / 7 / 2 (62.5%) · 6:17 |
| Human vs Orc · Hard | 12 / 12 / 0 (50%) · 4:40 | 12 / 12 / 0 (50%) · 4:35 |
| Orc vs Human · Normal | 12 / 9 / 3 (50%) · 6:01 | 12 / 8 / 4 (50%) · 6:32 |
| Orc vs Human · Hard | 12 / 12 / 0 (50%) · 4:24 | 12 / 12 / 0 (50%) · 4:27 |

Three Average Human losses became wins on Normal. The Good script won all its games in both columns. Both sides earned rank 2 in 60 of 96 eligible computer matches. One side earned it in the other 36.

**Mirrors.** Same race and hero, with the rush and economy plans swapping sides. Across 24 matches per race and column, the west seat won 12 (50%) with or without rank 2. Mean length was 2:26 → 2:26 for Human and 2:30 → 2:34 for Orc. Both sides earned rank 2 in 22 of 48 enabled games. In 48 more mirrors starting both heroes at level 3, both sides bought the upgrade in all 24 enabled games. West stayed at 6 wins out of 12 (50%) per race and column. Mean length was 2:26 → 2:46 for Human and 2:33 → 2:33 for Orc. The economy plan won every mirror, so these results check seat advantage for this opening pair.

**Single-skill check.** Across 136 paired fights, switching on only one side’s rank 2 produced zero winner changes, zero opening-cast kills and zero wins for an outnumbered side given rank 2. Twelve pairs reached the 40-second limit in both runs. The first Banner, Quickdraw and Thick Hide candidates changed winners in even fights, so the table uses the smaller effects above. These scenarios cover full-health formations with zero or two fewer soldiers and one initial cast per hero where applicable.

**Scope and evidence.** Scratch .NET SDK 5.0.401 on Windows, using Unity 6000.6.5f1 project sources. No Unity or online build ran. The full-match bots never cast rank 2 Flare, so its live match value remains unmeasured. The isolated fight results apply to the formations tested. Raw runs and the harness are in the worktree’s `.tmp-ai-301r2` directory. Only this report is proposed for the branch.

**Exact next action.** The user approves or revises the twelve rows before any implementation.
