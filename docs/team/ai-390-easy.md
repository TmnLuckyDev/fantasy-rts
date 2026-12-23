# AI-390: Easy is winnable for a new player on Ashford Classic

Branch `c/ai-390-easy` (base e0ce0797). Offline computer only; no Quantum or online change. Not pushed.

## Checkpoint 2026-12-23 (Game Coder)

### Measurement
`Editor/FirstMatchEasyBot.cs` plays the Human seat on Ashford Classic (Human vs Orc, tiers off) with orders through `FirstMatchCommands.Apply`. It reads its own units, enemies its seat sees and the public base cells. No random numbers; five start offsets (0, 47, 93, 141, 187 ticks). A match stops at 24000 ticks (20 min); "held" means the Hall still stands then.

| Script | Behaviour |
| --- | --- |
| new | decides every 6 s; all 3 workers on gold (moves one to wood/stone only after a building was unaffordable for 30 s); idle builder noticed after 16 s; Farm only when capped; one Barracks at 2:00; a Footman every 20 s at best; army stays home |
| average | every 3 s; 6 workers 4:2:1; Barracks at 0:30, Range at 3:00; one soldier every 10 s; attacks from 5:00 with 16+ and twice the seen enemy |
| good | every 1 s; 9 workers; Barracks at once and a second at 1:00; continuous training; attacks from 2:30 with 14+ |

These are scripts, not people. Batch entry: `-executeMethod FirstMatchFixtureVerifier.RunEasyCurve` (`AI390_MATRIX` lines, about 4 minutes).

### Before (e0ce0797 knobs), five offsets
| Level | Script | Won / lost / held | Alive at 8 min | End tick | Waves | Hall HP at end |
| --- | --- | --- | --- | --- | --- | --- |
| Easy | new | 0/5/0 | 0/5 | 4214-4909 | 1 | 0 |
| Easy | average | 4/0/1 | 5/5 | 7195-24000 | 3-15 | 1500 |
| Easy | good | 5/0/0 | 5/5 | 3816-3995 | 1-2 | 1500 |
| Normal | new | 0/5/0 | 0/5 | 2933-3132 | 1 | 0 |
| Normal | average | 0/5/0 | 2/5 | 7945-11067 | 3-7 | 0 |
| Normal | good | 5/0/0 | 5/5 | 3768-4094 | 1 | 1500 |
| Hard | new | 0/5/0 | 0/5 | 2527-2573 | 1 | 0 |
| Hard | average | 0/5/0 | 0/5 | 5601-6669 | 3 | 0 |
| Hard | good | 5/0/0 | 5/5 | 3805-4031 | 2 | 1500 |

(For a match shorter than 8 minutes that was won, "alive at 8 min" counts it.)

### After
| Level | Script | Won / lost / held | Alive at 8 min | End tick | Waves | Hall HP at end |
| --- | --- | --- | --- | --- | --- | --- |
| Easy | new | **0/0/5** | **5/5** | 24000 | 11 | 1500 |
| Easy | average | **5/0/0** | 5/5 | 6998-12395 | 3-5 | 1500 |
| Easy | good | 5/0/0 | 5/5 | 3827-3990 | 1 | 1500 |
| Normal | all | unchanged | | | | |
| Hard | all | unchanged | | | | |

### Easy knobs changed (FirstMatchComputer.cs)
| Knob | Before | After |
| --- | --- | --- |
| Ticks between waves | 760 | 2000 (`IntervalTicks` 760 + new `Rest` 1240) |
| Wave sizes (cap, growth) | 5, 6, 8, 10 | 5, 5, 5, 5 |
| Worker target | 6 | 4 |
| Reinforcing a live wave | pairs, or 1 into the last slot | never (new `TopUp`) |

`IntervalTicks` itself is exported to `rules-export.json` and the generated Quantum tables, so it was left at 760 and the extra pause is a separate column. Readers of the export see 760 for Easy.

Why each one (Easy only, new held / average won, of 5): original 0 / 4. No top-up alone 0 / 1. All four except the longer pause 1 / 3. All four except no top-up (pause 1800) 0 / 5. All four but growth 5,6,6: 3 / 2. All four but target 6: 5 / 3 (two 20-minute holds). All four: 5 / 5.

A passive Easy player still loses: first wave tick 2121 (same), first Hall hit 3603 to 4805, defeat 4081 to 5195. Easy < Normal < Hard stays strict on every AI353F_CURVE measure.

### The trickle of single units
`FirstMatchComputer.Maneuver` (line numbers at e0ce0797):
- 456: a new wave launches only when no unit has order `Raid`.
- 463-469: while any raider lives, every think (Easy 2 s, Normal/Hard 1 s) sends idle reserves after it, with no distance or time check.
- 467: `more < Math.Min(2, free)` lets exactly one unit go when one slot is free, which is the state right after each death.

So one wave never "ends": replacements walk across the map in ones and twos, and since the wave counter only moves on a new launch, waves do not grow. Easy now never reinforces. Normal and Hard are unchanged.

Measured on Normal and Hard (average script, won of 5; alive at 8 min on Normal):
| Variant | Normal | Hard |
| --- | --- | --- |
| Current | 0 (2/5) | 0 |
| Never a single (groups of 2+) | 1 (2/5) | 0 |
| Groups of 4+ | 0 (1/5) | 0 |
| Never reinforce | 0 (0/5) | 0 |

The trickle weakens the computer: full waves instead make Normal harder. Proposal (not applied): "never a single" on all levels if the look bothers players; it barely changes the balance.

### Normal proposal (not applied)
The average script never wins Normal; it lasts 6.6 to 9 minutes. If Normal should be winnable for that player: worker target 9 to 6, waves 7/9/11/13 to 7/7/8/9, second Barracks tick 4800 to 6000, and 640 ticks of `Rest`. Measured: 1 win, 4 losses, 4/5 alive at 8 min. Recommendation: keep Normal until a person has played it.

### Finding
The good script wins every level in about 3 minutes (Hard included): early continuous production and an attack at 2:30 beats the computer before its escalation matters.

### Fixtures and pins
- `easy_curve=1`: new script to 8 minutes (5 offsets, at least 4 still standing) and average script (3 offsets, all won). About 40 s in Unity.
- `computer_escalation`: the exact Easy expectations changed to target 4 and waves 5,5,5,5 (`// AI-390`).
- `computer_reaches_base_every_site`: Easy Hall-hit ticks 3603/3604 to 4805/4815 (`// AI-390`).
- Pins: `ai-390-pins-new.txt`. Moved against `pins-current.txt`: the Easy parts of `AI117B_RAID`, `AI353F_CURVE`, `AI353F_DETERMINISM` (easy hash), `AI373_BEFORE`, `AI373_ESCALATION`; added `AI390_EASY_NEW`, `AI390_EASY_AVERAGE`. `rules-export.json` is unchanged.

### Not verified
No person, device or Web build has played the new Easy.

### Next action
game-playtester: one new-player Easy match on a Web build of this branch (Ashford Classic), checking that the waves every 100 s feel like an attack and not like nothing.
