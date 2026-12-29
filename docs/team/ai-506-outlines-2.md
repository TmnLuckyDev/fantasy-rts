# AI-506 Human, Dwarf and Undead buildings by their outline

Branch `c/ai-506-outlines-2`, from `int/batch5`. Art only: no rules, code, saves, scales, footprints or meta files. 2026-12-29.

## What the player sees

| Building | New outline |
| --- | --- |
| Human barracks | two crenellated towers with a low gate hall between them |
| Human stables | round arched barn and a whole saddled horse standing beside it |
| Dwarf range | one great cannon on a wheel, small shed behind |
| Dwarf smithy | a great anvil on a low furnace block, hammer beside it |
| Undead range | a great drawn bone bow with an arrow, small shed beside it |
| Undead smithy | a round cauldron on legs, small shed with a crooked chimney |
| Undead farm | a graveyard: one large round-headed gravestone, two small ones, a bare tree |
| Orc range | same shape; the pale floor slab is now dark |

Construction, damage and rubble states rebaked too. Halls unchanged.

## Sources and pictures (untracked, only copies, in `.tmp/ai-424`)

- Sources: `art/ai506/art/<race>/<name>/build_<name>.py`, `sh art/ai506/run.sh <race> <name> [idle]`, output `art/ai506/out`. Before the edits all eight reproduced the game's idle alpha exactly (0 differing pixels). The Human barracks source came from `.tmp/ai-312/art` (`build_barracks2.py`).
- Sheets in `.tmp-lab/ai506/`: `before-col.png`, `before-sil.png`, `after-col.png`, `after-sil.png`, `after-states.png`. They are composed from the atlases in Python at game scale, not captured.

## Size

Art PNGs of the eight: 281,033 to 228,749 bytes. Raw texture memory: -1.7 MB over all races. Web download not measured.

Team cloth left on badly damaged buildings: 59 % to 99 % (limit 30 %).
