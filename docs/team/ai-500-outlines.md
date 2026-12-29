# AI-500 Farm, barracks and hall by their outline

Branch `c/ai-500-outlines`. Art only: no rules, no code, no saves, no scales, footprints or meta files.

## Judgement (all five races at game zoom, 360x640, colour and black outline)

| Race | Hard to tell apart before | Action |
| --- | --- | --- |
| Orc (worst) | farm, barracks, range, smithy: the same flat wide block with a red stripe; hall only by its standard | rebaked hall, farm, barracks, range, smithy |
| Elf | barracks and range: the same sagging roof with two pennants | rebaked both |
| Dwarf | barracks: a plain block, close to range and smithy | rebaked barracks |
| Human | hall, barracks, stables share the blue roof, but tower, chimney and size differ | left alone |
| Undead | ribs (hall), spikes (barracks), dead tree (farm), gallows: already apart | left alone |

## What the player sees

| Building | New outline |
| --- | --- |
| Orc hall | two great bone tusks curving up from the flanks (standard stays) |
| Orc farm | round hut with a pointed roof and an open meat rack with three hams, boars in the pen |
| Orc barracks | tall gable facing the player with crossed beam ends, rack of two axes and a spear beside it |
| Orc range | low shed on the left, a large round target standing free on a tripod on the right |
| Orc smithy | low roof and a tall stone chimney (broken off when badly damaged) |
| Elf barracks | no roof: a court with five pointed blade stones as a crown, team cloth on three |
| Elf range | shorter lodge and one great oval leaf target standing free |
| Dwarf barracks | two war axes crossed above a lower roof |

## Sources and pictures (untracked, only copies, in `.tmp/ai-424`)

- Build scripts: `art/ai500/art/<race>/<name>/build_<name>.py` (copied from `.tmp/ai-400e/art`, Human helpers from `.tmp/ai-400c/art/human`). `sh art/ai500/run.sh <race> <name> [idle]`, output `art/ai500/out`. The untouched sources reproduced the game's idle alpha exactly (0 differing pixels, five Orc buildings).
- `.tmp-lab/ai500/`: `before-col.png`, `before-sil.png`, `after-col.png`, `after-sil.png` (all five races), `orc2.png`, `orc2-sil.png`, `ed.png`, `after-states.png` (construction, damage, rubble; made before the broken-chimney fix). `sheet.py`, `install.py`, `check.py`.
- The sheets are composed from the atlases in Python (game scale, seat colour as in TeamSprite), not captured from the game.

## Size

- Art PNGs in the repository: 298,673 to 271,532 bytes (-27 KB). Web download not measured (no build).
- Raw texture memory: +1.1 MB over all five races, at most about +0.9 MB in one match (Orc and Elf). No new atlas.
- Team cloth in the badly damaged state: every rebaked building keeps 60 % or more (limit 30 %).

## Checks

One method at a time with `.tmp/coordinator/quick.sh ai-424 <method>` on the final art (commit d31270d1), all exit 0: `VerifySiteDressing` (site_dressing=1 damaged_cloth=1), `VerifyArtByRace`, `VerifyTapArea`, `VerifyArtRelease`, `VerifyArtDefault`, `VerifyStartLayout`. The last one fails on its own with a null shader because nothing has turned the painted art on; it passes (start_layout=1) when run after `FirstMatchAtlasArt.Force(true)`, as it is in the full run. Logs `unity/Logs/ai500-*.log`. The whole `RunOpeningEconomy` was not run and pins were not compared.

## Weak

- Human barracks, hall and stables still differ mostly by size, tower and chimney, not by overall shape. Undead range (skull rack) is the plainest of its race.
- Dwarf hall, range, smithy and foundry were not changed; the barracks is apart from them only by the axes.
- The Orc range keeps a pale floor slab under the shed; the farm hut's team stripe is bold.
- The Orc smithy chimney and Dwarf axes and Elf stones are taller than before: health bars sit a little higher and more of what stands north is covered.
- Elf barracks now has gaps between the stones; taps between them were not tried by hand.

## Not verified

No Web or Android build; nothing seen in the running game (build list icons, placement silhouette, lobby hall card and damage fires use the same atlas frames but were not looked at); no phone.

## Next action

The coordinator merges `c/ai-500-outlines` into the joined version, runs the whole fixture there, and looks at the Orc base and the Elf barracks in a Web build.
