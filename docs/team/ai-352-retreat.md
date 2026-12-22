# AI-352: computer waves retreat and regroup on losses (2026-12-22)

Branch `c/ai-352-retreat` from main 360a6bb. Skirmish computer only (`FirstMatchComputer.Maneuver`); the first-land AI-009 script is unchanged. Every race and difficulty shares the rule; it reads only the computer's own units (fog-honest, no bonus).

## The rule

- Departure strength = HP x damage sum (`Strength`) of the units sent. It is stored in the computer Hall's `movement` field (a Hall never walks, so it was always 0; the field is already saved and hashed, so no new field, no JSON change, no hash change for old saves). Top-ups add their strength; it is cleared when the wave retreats or ends.
- Wave members = units on "Raid" plus siege engines bombarding on "Attack" (the same set `Maneuver` already treats as the wave).
- Every think (`Retreat`, first thing in `Maneuver`): if the members' current strength x 100 < departure x `WaveRetreatPercent` (40), every member turns back. Else any member under `WoundedPercent` (25) of its max HP (`FirstMatchProgression.MaxHp`) turns back alone.
- Turning back is a plain `Move` to the rally cell (the nearest free cell beside the computer Hall, `TrySpawnCell`). A Move unit never auto-acquires and has no AI-320 fight overlay, so it does not stop to fight; on arrival it is Idle and a reserve again (counts for the next wave, normal acquire at home). Healing is whatever the game already has; nothing was added.
- Both constants are private on purpose: public consts of `FirstMatchComputer` are exported to `rules-export.json` and would move the AI-282 legacy export hash.

## Fixture `wave_retreat=1` (`FirstMatchFixtureVerifier.WaveRetreat.cs`, pin `AI352_WAVE_RETREAT`)

Wave of 7 Grunts leaves against 4 Footmen with departure 9598 stored; 3 of 7 (43 percent) keep raiding; 2 of 7 (29 percent) all turn to Move in the same think, to one rally cell, strength cleared, no fight overlay; an enemy Footman beside them does not stop the walk (20 ticks); a unit just under 25 percent HP falls back alone (6 keep raiding, the one at exactly 25 percent stays, departure kept); all five races (own Blade kind, 8 units, 5 left raid, 2 left retreat).

## Runs

`FirstMatchFixtureVerifier.RunOpeningEconomy`: 4 runs. Run 1 strict (stopped at the first moved pin); run 2 log-only with a new saved field (killed: it moved the default-JSON length and hash, so the field was dropped for Hall `movement`); run 3 log-only (found one moved pin and a rules-export hash from public consts, made private); run 4 log-only, zero assertions moved, marker `AI004_OPENING_FIXTURES_SUCCEEDED ... wave_retreat=1`, exit 0. The temporary log-only mode was then reverted without a fifth run (budget); the reverted lines are the two throws in `True` and `Equal`.

## Pin diff against `.tmp/pins-current.txt` (601) to `docs/team/ai-352-pins-new.txt` (602)

One new line (`AI352_WAVE_RETREAT`), 36 changed. One cause: a wave under 40 percent of its strength (or a unit under 25 percent HP) falls back instead of fighting to death, so passive-player matches last longer and the computer keeps more units; first-land, economy, save, hash-table and JSON pins did not move.

- `AI117B_RAID` (4 of 6 values): first Hall hit Human Easy 3480 to 3513, Orc Easy 3488 to 3470, Orc Normal 2253 to 2254, Orc Hard 1984 to 1995; first raid ticks unchanged. `MapRaidPin` rewritten (AI-352).
- `AI143_SKIRMISH_RUN`: Defeat 2742 to 2863, 21 units.
- `AI135_SKIRMISH_PASSIVE` (2): Orc 3 waves to 6 waves (`1501,2141,2181,2261,2441,2561`, sizes `7,1,2,2,1,1`), Defeat 2756 to 3127; Human waves `...2221` sizes `7,1,2,1`, Defeat 2742 to 2863. Retreated units rejoin, so more top-up waves.
- `AI130_PROGRESSION_BASELINE`: Defeat 2788 to 3025 (Hall 3 and Weapons 1 still not reached).
- `AI187_COMPUTER_PASSIVE`: Heavy 2720 to 3100, Defeat 2756 to 3127.
- `AI161F_MATRIX` (25 lines, 24 changed on tick or counts): Defeat ticks move both ways, for example human vs elf 2609 to 3702, elf vs elf 5574 to 4193, orc vs elf 2751 to 4000; trained counts and the elf casters count move with the longer fights.
- `AI221_REPLAY`: chain and final hash follow the new fights; command counts, tamper tick, first-diff tick unchanged.

## Weak spots

- No memory of the loss: after a retreat the next wave is gated only by the AI-350 rules, so the computer may go out again with the same reserve into the same defence if it sees none. A "defeated recently" hold is an Architect call.
- A wave that is broken far from home walks back unscreened and can be chased down; the force Move does not shoot back beyond `StrikeInReach`.
- A retreated wounded unit that is Idle at the rally cell can be picked for the next wave while still under 25 percent HP (it then falls back again at once); there is no healing rule to wait for.
- Departure strength is a count of sent units' current HP; a wave sent already wounded sets a low basis.
- The percentages are not in the rules export (private); the Quantum port needs the same two constants and the Hall `movement` use, or a proper field.

## Quantum port list (not edited here)

- `Maneuver`: call `Retreat` before the intruder test; set the departure strength when a wave leaves, add top-up strengths, clear on retreat or when no wave unit lives.
- `Retreat`: members = Raid units and bombarding siege; `now x 100 < departure x 40` sends all, else units under 25 percent of max HP, to the cell `TrySpawnCell` gives beside the Hall, as a plain Move.
- Re-baseline the skirmish replays and every pin listed above.
