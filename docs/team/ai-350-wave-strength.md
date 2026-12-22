# AI-350: computer wave logic by strength (2026-12-22)

Branch `c/ai-350-wave-strength` from main 8555827. Skirmish computer only (`FirstMatchComputer.Maneuver`); the first-land AI-009 script is unchanged. Every race shares the logic.

## The rule

- Strength of a unit or tower = HP x damage (`FirstMatchComputer.Strength`). The wave strength is the sum over the units that would leave now (the same `n` units the old code sent).
- Seen defence (`SeenDefence`) = strength of every enemy combat unit and finished tower the computer sees this think (`TeamSees`, the computer's live sight). No memory, no vision bonus, no resource bonus, nothing read from the player's fog. Workers do not count.
- A wave that is due (`tick >= nextAssault`, reserve >= guard + 4, no raiders alive) leaves only when `wave x 100 > defence x MarginPercent`, or when `HoldTicks` have passed since it was due (timer fallback).
- Reinforce: while any raider lives, idle reserves above the guard are sent to the raid target, at least two at a time (or the last free slot), never past the cap = wave size (+1 per seen tower once 2 or more are seen, the existing AI-187 growth). A live wave is never started twice, so a second full wave can no longer stack on the first.
- No save field was added: the hold is read from the Hall's existing `work` (nextAssault); `Plan` gained two constants.

| Difficulty | Margin (percent) | Hold after due | Wave cap |
|---|---|---|---|
| Easy | 200 | 3600 ticks (3 min) | 5 |
| Normal | 150 | 2400 ticks (2 min) | 7 |
| Hard | 120 | 1800 ticks (1.5 min) | 10 |

An unseen defence is 0, so a computer that has not seen the player's army still leaves on its normal tick (first-wave ticks below are unchanged). The strength gate only bites when the computer sees the army: its units or buildings out in the field, or a wave in contact.

## Fixture `wave_by_strength=1` (`FirstMatchFixtureVerifier.WaveStrength.cs`, pin `AI350_WAVE_STRENGTH`)

Skirmish at tick 1500, Normal, 10 computer army units (wave = the first 7, 9598), player Footmen (1440 each) standing 7 to 8 cells from the Hall in a computer unit's sight: 12 Footmen, no wave and `nextAssault` untouched; 4 Footmen, the wave of 7 leaves and `nextAssault` moves one interval; 12 Footmen out of sight, wave leaves (fog-honest); 12 Footmen held until 1 tick before the 2400 fallback, sent on the fallback tick; Easy holds against 4, Normal holds against 5, Hard sends 6 against 4 and holds against 7; reinforcement: 4 raiders plus 2 idle join (6), then more idle units stop at the cap (7).

## Runs

`FirstMatchFixtureVerifier.RunOpeningEconomy`: 2 runs (run 1 a temporary log-only mode that listed every moved assertion, since reverted; run 2 strict and green). Marker `AI004_OPENING_FIXTURES_SUCCEEDED ... wave_by_strength=1`, exit 0.

## First wave tick before and after

| | Easy | Normal | Hard |
|---|---|---|---|
| Skirmish first raid (`AI117B_RAID`, passive and map runs) | 2121 / 2121 | 1501 / 1501 | 1161 / 1161 |
| First-land (`AI094_*`, `AI211`) | unchanged | unchanged | unchanged |

Before and after are identical because nothing is seen at the first departure. What moved is everything after the first wave (below).

## Pin diff against `.tmp/pins-current.txt` (600 lines) to `docs/team/ai-350-pins-new.txt` (601 lines)

24 lines changed, 1 new (`AI350_WAVE_STRENGTH`). One cause for all of them: a live wave is topped up at once from newly trained units instead of a second full wave leaving one interval later, so the passive and defended matches end earlier or later in both directions. First-land pins, economy, hash-table and save pins did not move.

- `AI135_SKIRMISH_PASSIVE` (2 lines): Normal passive waves `1501,2061` sizes `7,4` become `1501,2141,2181` sizes `7,1,2` (orc) and `1501,2141,2181,2201` sizes `7,1,1,1` (human): the second wave is now top-ups within the cap of 7. Defeat 2720/2712 to 2756/2742.
- `AI143_SKIRMISH_RUN`: Defeat 2712 to 2742, same cause.
- `AI130_PROGRESSION_BASELINE`: Defeat 5272 to 2788; the passive player falls before the Hall reaches tier 3 and Weapons 1 (3900). The assertion is rewritten (label AI-350): Blacksmith and Hall 2 required, Weapons 1 unless Defeat comes first.
- `AI187_COMPUTER_PASSIVE` (2 lines): Normal Defeat 2720 to 2756; Hard 2854 to 2425 and the Heavy is not trained before the end (`heavy=-1`).
- `AI117B_RAID` (one line, six values): first Hall hit Human Easy 3531 to 3480, Hard 2320 to 2008, Orc Easy 3524 to 3488, Hard 2304 to 1984; Normal unchanged. Reinforcements keep a wave at cap so it breaks the starting defence sooner on Easy and Hard. `MapRaidPin` rewritten (AI-350).
- `AI161F_MATRIX` (16 lines): Defeat ticks move both ways, for example elf vs dwarf 4259 to 3878, human vs undead 3115 to 3346, dwarf vs dwarf 3419 to 3263.
- `AI221_REPLAY`: chain and final hash follow the new fights; command counts, tamper tick and first-diff tick are unchanged.

## Quantum port list (not edited here)

- `Plan`: add `MarginPercent` and `HoldTicks` (Easy 200/3600, Normal 150/2400, Hard 120/1800).
- `Strength(unit)` = `hp * row.Damage` in `long` (integer, no float), and `SeenDefence` over live enemy combat units and finished towers that the computer team sees (the Quantum equivalent of `TeamSees`; same per-think evaluation, no stored memory).
- `Maneuver`: compute `raiders`; `raiders > 0` skips the due/reserve test and runs the top-up (idle reserves, at least `min(2, free)`, `free = Wave + towerGrowth - raiders`, bounded by `reserve - Guard`); else the old due test, then the strength gate with the fallback `tick < nextAssault + HoldTicks`. `nextAssault` is still written only when a wave leaves.
- Re-baseline: the skirmish replays and every pin listed above.

## Weak spots

- No memory: the computer judges only what it sees at that think, so a wave that has just left and stands in contact sees the defence, a wave still at home usually does not. In practice the gate decides on armies near the computer's units, not on a defence behind the player's base. A persistent last-seen defence (a Hall field) would make the rule stronger and is an Architect call on the save format.
- No retreat: a wave that meets a bigger army still fights to death (AI-352).
- Top-ups trickle in groups of two; a lone reinforcement can meet the enemy piecemeal.
- Passive-player matches now end sooner; the Hard heavy training is skipped in the passive Hard run.
- First-land stays on the AI-009 script (no strength logic), by choice, to keep those pins.
