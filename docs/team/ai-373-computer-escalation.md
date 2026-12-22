# AI-373 Computer escalation (AI-367 audit item 7)

Rules: `unity/Assets/AshAndIron/Simulation/FirstMatchComputer.cs` (offline Skirmish computer only; first-land script and Quantum untouched).

## Final numbers

| | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Opening workers (until the second wave leaves) | 4 | 4 (+1 at tier 3 from tick 4000) | 5 (+1) |
| Worker target after wave 2 leaves (or first wave + HoldTicks) | 6 | 9 (+1 = 10) | 13 (+1 = 14) |
| Second production building (Barracks) from tick | 8400 | 4800 | 3600 |
| Third production building from tick | never | never | 8400 |
| Wave size by wave number (1, 2, 3, 4 and on) | 5, 6, 8, 10 | 7, 9, 11, 13 | 10, 12, 15, 18 |
| Wave cap (top-up and tower bonus rule unchanged) | 10 | 13 | 18 |

- A wave leaves with `min(size, reserve - guard)`. Waves 1 and 2 keep the AI-135 gate (reserve at least guard + 4) so the opening and the passive-defeat pins are unchanged. From wave 3 the reserve must reach guard + ceil(2/3 x size), or HoldTicks past the due time (then guard + 4). AI-350 strength gating and the HoldTicks fallback, and AI-352 retreat, are unchanged.
- Wave number is stored on the computer Hall as `targetX - x` (a Hall never walks and is created with targetX = x, so old saves read wave 0). The Hall is already saved and hashed; no save format change.
- Workers past the fourth gather gold 3 : wood 2 : stone 1. Farms follow the existing supply rule, so the target is capped by food.
- Home guard: a seen non-worker enemy within 7 cells of the Hall or of any computer structure pulls every idle reserve unit that is more than 3 cells from it; a wave still within 14 cells of the Hall turns back (Advance); a wave farther out keeps going. No wave leaves while an intruder is there.
- Announcement: `Runtime/FirstMatchWaveNotice.cs`, called from `FirstMatchRuntime.Tick` (offline only). When the computer's Raid units go from none to some, the notice reads "Enemy force approaching from the <direction>"; the direction is the wave's mean cell relative to the player's HQ (8 compass names, north = +y). A top-up of a live wave stays quiet. Not saved, not hashed.

## Measurement (VerifyComputerEscalation: passive Human player whose Hall cannot fall, raiders removed within 8 cells of it, 12000 ticks; Before = `FirstMatchComputer.Before`)

| diff | workers 5 min (6000) before / after | workers 10 min (12000) | production 5 min | production 10 min | wave sizes (peak, first 8) after |
| --- | --- | --- | --- | --- | --- |
| Easy | 4 / 6 | 4 / 6 | 3 / 3 | 3 / 4 | 5,6,8,10,10,10,10 (before 5 x 10) |
| Normal | 5 / 10 | 5 / 10 | 3 / 4 | 3 / 4 | 7,6,11,13,13,13,13,13 (before 7,6,4,5,4,4,7,5,...) |
| Hard | 6 / 14 | 6 / 14 | 3 / 4 | 3 / 5 | 10,4,15,18,18,18,18,18 (before 10,4,6,4,8,4,6,4,...) |

Production counts finished Barracks, Range and Elite buildings. Waves launched in 12000 ticks: Easy 7 (was 10), Normal 8 (was 12), Hard 9 (was 11): fewer, larger waves. Defeat ticks of the computer-vs-passive pins (AI094, AI130, AI135, AI187, AI117B and every AI161F matrix row except Elf vs Elf) are identical before and after: they end before the second wave leaves, ahead of the escalation. Hard is exactly as fast as before.

## Pin diff (baseline `.tmp/pins-current.txt`, 603 lines; new `ai-373-pins-new.txt`, 610 lines)

- Changed (5): `AI161F_MATRIX` computer=elf x4 (the Elf computer's games run past wave 2, so more units are trained: human 17 -> 22, orc 13 -> 17, dwarf 15 -> 21, elf 24 -> 31; defeat ticks the same except Elf vs Elf 6044 -> 5934, faster); `AI221_REPLAY` (commands 459 -> 460, chain and final hash): the replayed computer match launches a wave and the Hall's targetX (wave number) is hashed.
- Added (6 lines): `AI373_ESCALATION` x3, `AI373_BEFORE` x3 (the table above) and `AI373_HOME_GUARD` (7 lines in total).
- Unchanged: AI094, AI117B, AI130, AI135, the other AI161F rows, AI187, and everything else.
