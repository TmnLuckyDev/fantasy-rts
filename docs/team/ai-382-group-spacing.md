# AI-382 group formation spacing

## Checkpoint 2026-12-23

**Status:** implemented and verified in fixtures; not playtested in a Web build.

**Rule** (offline `FirstMatchSpread.Spaced`, Quantum `WorldSim.Spaced`, both Skirmish and Oracle rulesets), for a group Move or Attack Move. Free slots are taken in the existing order (path cost, squared distance, lower y, lower x):
- 2 to 12 units: at least one free cell between any two slots, diagonals included.
- 13 to 24 units: no two slots share an edge (diagonal neighbours allowed).
- 25 or more units, and Retreat: unchanged (dense).
- Slots that do not fit fill in the next tighter pass, ending at any free cell, so spacing never refuses an order.
- A single unit still takes the tapped cell. Nearest unit still takes the first slot.

**Melee distinct cells:** not changed. `ApproachCell` already skips cells held by another unit. Stacking a unit that is already in reach would need it to walk before striking, which changes fight timing.

**Re-pinned** (`// AI-382`): slot list; "queues at the passage" moved from group run 1 to run 3 (run 1 no longer crowds the passage, run 3 still holds); the held-wait test crowds the passage with six single Moves instead of a group Move. New key `group_spacing=1`.

**Pin changes** (`ai-382-pins-new.txt`, 681 lines): `AI029_GROUP_PASSAGE` (3), `AI029_GROUP_REDIRECT`, `AI029_GROUP_RETREAT`, `AI029_GROUP_HEAD_ON`, `AI029_GROUP_SLOTS` (new spaced slots and the walk times and holds that follow), `AI221_REPLAY`, `AI222_TWO_SEATS`, `AI223_QUEUE` (state hashes of scripts that issue group orders).

**Results:** `RunOpeningEconomy` run 3 of 3, exit 0, marker with `group_spacing=1`, zero `SOFTFAIL`. That run had `True` and `Equal` logging instead of throwing, to collect every failure in one run; the throwing bodies were restored afterwards and not re-run. `WORLD_PARITY_OK scripts=32`. Skirmish goldens rewritten (`AI248A_SKIRMISH_OK checks=4200`). `*.expected.jsonl` regenerated from the current oracle; part of that diff may predate this card.

**Next:** game-playtester replays AI-379 issue 3 (6 and 12 Footmen, one Move and one Attack Move) on the next Web build.
