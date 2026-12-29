# AI-504 Matches with a second half

**Measurement complete · Codex · Depends on AI-493.** Scratch simulation of `53ad4210` on Ashford Crossing Classic with fixed starts and Standard hero kits, using .NET SDK 5.0.401 Release on Windows x64 at 20 ticks/s. Unity 6000.6.5f1 project, headless .NET only. Each row repeats the same 225 computer matches (25 ordered race pairs per difficulty and script, fixed start offset), plus 60 mirrored rush, economy or tower matches. Each trial changes one rule for both seats. Twelve minutes is the observation cap. The 1,425 main rows and 24 tower-opening rows are in the local `.tmp-ai-504` scratch lab.

## Why the hall falls

The baseline median was **4.0 minutes**, and **6/200** reached ten minutes outside Easy New. In **82/92 Normal or Hard defeats**, the script had at most one fighter alive when its hall first took damage. New peaked at a median seven fighters before the hall was hit in defeats on both difficulties. The counts show collapse before the hall fight, whether through one wipe or several exchanges. The 2,000-HP hall fell a median **19 seconds** after its first hit in defeats. In wins the enemy hall lasted **5 seconds**, and Good won in **3.2 minutes** on every difficulty at the median.

Median cash at the first hall hit in those defeats was **1,993 gold**. None had under 75 gold, 73 had ready production and only 20 had a soldier queued. Basic training work is about 5–6 seconds for common troops. New, Average and Good first completed a recruit at about 2.4, 0.8 and 0.3 minutes respectively. The opening Normal and Hard raids left at median **75 and 58 seconds** and took about **28–32 seconds** from departure to their first damaging hit when observed. The halls are 77 cells apart in a straight line. The measured interval includes movement and target acquisition, and distance was held fixed.

## Single-rule trials

Win percentages are ordered **New / Average / Good**, with 25 matches per percentage. Holds count toward ten minutes and give no win. The second pacing column excludes Easy New (200 matches per row).

| Trial | vs computer min / ≥10 | Excl. Easy New min / ≥10 | Easy win % | Normal win % | Hard win % | Mirrored min / ≥10 / west score |
| --- | --- | --- | --- | --- | --- | --- |
| Base | 4.0 / 13.3% | 3.5 / 3.0% | 0 / 96 / 100 | 0 / 20 / 100 | 0 / 0 / 100 | 2.8 / 15.0% / 45.0% |
| Train | 4.0 / 13.3% | 3.5 / 3.0% | 0 / 96 / 100 | 0 / 20 / 100 | 0 / 0 / 100 | 2.8 / 15.0% / 47.5% |
| Tower | 4.0 / 13.3% | 3.5 / 3.0% | 0 / 96 / 100 | 0 / 20 / 100 | 0 / 0 / 100 | 2.9 / 16.7% / 45.8% |
| Guard | 4.0 / 13.8% | 3.5 / 3.5% | 0 / 92 / 100 | 0 / 20 / 100 | 0 / 0 / 100 | 2.9 / 18.3% / 50.8% |
| Gold | 3.5 / 13.3% | 3.4 / 3.0% | 0 / 96 / 100 | 0 / 8 / 100 | 0 / 0 / 100 | 2.8 / 5.0% / 50.0% |

- **Train.** Double work on already queued basic soldiers for 20 seconds after the hall takes damage. A new player with an empty queue would rarely feel it. An average player with orders in might get a replacement out sooner. A good player could keep a defence going while pushing elsewhere. Zero computer results changed.
- **Tower.** Add eight damage to tower shots landing in the first five minutes. A new player has to build a tower in time. An average player might find a safe place to rally. A good player could use a tower to control a route. The standard scripts never build towers. A separate tower opening landed boosted hits in 12/12 games against Normal and Hard, with six wins per difficulty in both arms, 2.7-minute medians and zero reaching ten.
- **Guard.** Halve hall damage while two living non-hero combat units are within six cells. A new player who loses the army gets little benefit. An average player might gain time by retreating survivors. A good player might leave a small garrison or face a harder finish. Only one extra computer match reached ten minutes, an Easy win that became a hold.
- **Gold.** Start each side at 450 gold instead of 300. A new player has more to spend while the computer can also recruit sooner. An average player may face stronger follow-up pressure. A good player can put the extra money into opening tempo. The overall median shortened by half a minute.

**Normal and Hard waves.** Wave rules stayed fixed. Train, Tower and Guard matched the baseline's first two observed departures, headcounts and strength scores. Gold changed actual departures and sometimes produced later or weaker waves through the existing AI rules. It offers no pacing gain worth that trade.

## Seat and race checks

First race score (%) as **west / east**, from three mirrored openings per seat. Each win scores one and each draw or hold half. A single result can shift a seat by 33 percentage points.

| First race vs second | Base | Train | Tower | Guard | Gold |
| --- | ---: | ---: | ---: | ---: | ---: |
| Human–Orc | 100/83 | 67/83 | 67/100 | 100/83 | 50/33 |
| Human–Dwarf | 83/100 | 100/83 | 100/83 | 83/83 | 67/100 |
| Human–Elf | 17/33 | 17/33 | 17/17 | 17/17 | 0/33 |
| Human–Undead | 33/33 | 67/33 | 33/33 | 100/100 | 100/100 |
| Orc–Dwarf | 67/100 | 83/83 | 100/100 | 83/100 | 100/67 |
| Orc–Elf | 17/17 | 0/17 | 17/0 | 17/17 | 17/0 |
| Orc–Undead | 33/67 | 67/67 | 33/67 | 100/100 | 67/67 |
| Dwarf–Elf | 17/0 | 0/17 | 17/17 | 17/0 | 33/33 |
| Dwarf–Undead | 67/100 | 67/100 | 50/100 | 100/100 | 67/67 |
| Elf–Undead | 100/100 | 100/100 | 100/100 | 100/100 | 100/100 |

Every mirrored match that reached ten minutes used the tower opening (baseline 9, Train 9, Tower 10, Guard 11, Gold 3). Guard raised west score from 45% to 51%, but Human, Orc and Dwarf all swept Undead with it. Elf swept Undead under every rule. A west score near 50% can coexist with large race gaps in this small sample.

**Limits and handoff.** The bots repeat fixed openings and don't show how players read pressure, save troops with touch controls, improvise a comeback, or choose research and bigger units when given time. The lab measures time available for those choices. Unity, devices and network play were outside this run. The report is the only tracked change. Next action is to record the player's yes or no on the question below.

**Should we test a hall that takes longer to destroy even after its defenders are gone, to see if you get a real chance to rebuild or counterattack?**
