# AI-353f: computer difficulty curve and determinism proof

Branch `c/ai-353f-tuning` (base 1500e3d8). Offline sim only (the computer has no Quantum seat). Integer only. No rule or knob changed; this card adds measurement and a determinism fixture.

## Curve (Human player, passive; computer Orc; AI-378 rules)

| Measure | Easy | Normal | Hard | Ordered |
|---|---|---|---|---|
| First wave tick | 2121 | 1501 | 1161 | yes |
| Hall-hit tick | 3603 | 2331 | 2050 | yes |
| Passive defeat tick | 4081 | 2933 | 2557 | yes |
| Army at minute 5 (tick 6000, Hall healed) | 21 | 29 | 45 | yes |
| Army at minute 8 (tick 9600, Hall healed) | 41 | 65 | 94 | yes |

Defeat, hall hit and first wave: Hall can fall, run to 12000. Army: the player Hall is healed every tick, so the computer keeps living; army = computer combat units alive. (The older AI094 Easy figure 8636 is a different scenario; Easy defeat in this harness is 4081.)

## Knobs: before and after

No knob was inverted or flat on these five measures, so none was changed.

| Knob | Easy | Normal | Hard | Before | After |
|---|---|---|---|---|---|
| AI-350 MarginPercent | 200 | 150 | 120 | same | same |
| AI-352 retreat percent | 33 | 33 | 33 | same | same |
| AI-373 wave sizes / worker targets | 5,6,8,10 / 6 | 7,9,11,13 / 10 | 10,12,15,18 / 14 | same | same |
| AI-353c MemoryTicks | 600 | 1800 | 3600 | same | same |
| AI-353d SoftPercent | 0 | 60 | 75 | same | same |
| AI-353e ScoutGap / StaleTicks | never | 2400 / 1200 | 1200 / 800 | same | same |
| ScoutLeadTicks / ScoutTimeoutTicks | 1200 / 900 | | | same | same |

Finding (not changed): in a passive match the computer's scout never leaves by itself (`first_scout=-1` on all three levels over 9600 ticks). The AI-353e rule needs a surplus unit above guard + next wave while no wave is live and the wave is within 1200 ticks of due; the computer launches as soon as it has units, so it never has one. It is a flat knob, but it does not touch any of the five measures, so it is left for a design decision (for example lowering the surplus requirement or a scout unit trained for the purpose).

## Matrix (AI-161F elf rows)

Probe (diagnostic, human passive, Normal): the Orc computer launches 7 at 1501 and the Hall is hit at 2331 (defeat 2933). The Elf computer launches 6 at 1501, that wave does not take the Hall (no hit until 5578), the next waves launch at 3361 (4 units) and 5121 (8 units), and the Hall falls at 5899. Per 600 ticks the reserve is Idle at the rally (idle 3 to 9, move 0 to 2), no unit is stuck in Move, and waves do launch. So there is no AI-378 stuck-at-rally regression. The movement is a knife-edge combat effect: the door spawn and rally change where and when the first Elf wave of 6 arrives, it loses against the Hall defence, and the follow-up waves are then paced by the AI-350 strength gate and the AI-353c memory of the defence it saw (HoldTicks fallback), one extra cycle of about 1300 ticks. I did not run a pre-AI-378 build, so the cause is a reading of the probe, not an A/B. Elf rows stay Defeat well inside the 20 minute limit.

## Idle audit of FirstMatchComputer.cs after AI-378

The reserve is "not Raid", so units walking to the default rally are included in waves. The wave top-up and the home-intruder answer use Idle only, so a unit on its 3-cell rally walk misses them for a few seconds. Scout logic still reads an Idle Scout (AI-378 keeps it Idle). No code change needed.

## Determinism (`computer_determinism=1`)

Passive player, Hall kept alive, raiders removed within 8 cells of it (AI-373 setup).

- Normal, 6000 ticks, two runs: both `bafe66432edf06f0`.
- Normal with a save and load (JsonUtility, IsValid checked) at tick 2500, scout out (`scout=30 scoutAt=2500`) and memory written (`version 1`): `bafe66432edf06f0`, equal to the uninterrupted run.
- Easy 3600 ticks and Hard 3000 ticks, save at half time: equal hashes (`313e11252874b997`, `76b37056aee06ff9`).

At tick 2500 the natural Normal run has no scout out (see finding above), so the fixture sends the lowest-id idle fighter on the computer's own scout order (a Move to the stalest approach sector, scoutId and scoutAt written) at tick 2500 in every run.

## Fixture

`computer_tuning=1` (curve ordered on all five measures) and `computer_determinism=1`, both appended to `AI004_OPENING_FIXTURES_SUCCEEDED` through `RaceCardKeys()`. `FirstMatchFixtureVerifier.RunComputerTuning` runs only these two plus the elf probe. Full `RunOpeningEconomy`: one run, exit green.

Pins: `ai-353f-pins-new.txt`. No existing pin changed against `.tmp/pins-current.txt`; added: four `AI353F_` lines and the marker. The extraction also shows lines the baseline did not capture (`MATCH_VIEW_SEAM`, `RUNTIME_ON_VIEW`, `QUANTUM_SHADOW`, `ONLINE_LOBBY`, `AI137_NAV_BUDGET` timing), which are capture differences, not rule changes.
