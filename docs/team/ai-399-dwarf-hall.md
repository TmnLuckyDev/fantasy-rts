# AI-399 Dwarf headquarters: a gate cut into a small mountain

## Checkpoint 2026-12-23 (Game Coder)

- Status: art done on branch `c/ai-399-dwarf-hall` (from `c/ai-400a-walls-settlements`). Not pushed. Blender and Python only; no Unity, `src/` or export script change. Art director review not done. Not seen in the game.
- Completed: a new Dwarf Hall atlas with every clip of the old one (idle, c1, c2, c3, d1, d2, rubble), team mask and shadow, under the same file names. Part 2 (Undead Crypt, Graveyard and Settlement roofs) is a separate commit, see below.
- Rebuild (repo root): `sh art/run399.sh` (full bake and checks), `sh art/run399.sh idle A|B|C` (design round), `python art/pipeline/sheet399.py [--variants]`, `python art/pipeline/iou399.py`. The sheets read the current Unity atlases from `.tmp/ai-339`; the bake reads the Footman reference atlas in `.tmp/ai-302h`.

## Design round

Three silhouettes at the final camera angle, all with the same gate (`art/out/ai399/sheets/variants_1x.png`, `variants_phone.png`, `variants_silhouette_40px.png`):

| Variant | Mountain | Verdict |
| --- | --- | --- |
| A | Three separate crags | Reads as rock, but the low shoulders blur into one dome-like lump at small size. |
| B | Flat-topped mesa | Weakest: the outline is close to a box, which is the old problem, and the pennant gets lost on the flat top. |
| C | One tall off-centre peak, a second lower summit, two low buttresses | Chosen: the two sharp points make a "mountain" outline that survives at 40 px, and no other Hall or Dwarf building has a peaked rock top. |

What changed against the old Hall: no roof at all. Faceted crags, a carved gate with tapered pylons, heavy lintel and bronze-bossed pediment, double doors ajar with forge glow, a forge chimney with smoke on the left flank, slit windows with glow, three team banners and a summit pennant. Damage is in the shape: d1 has a bite out of the rock, cracks, a smaller right buttress, a fallen beam and boulders; d2 has the main summit snapped off, a broken lintel, a fallen door, a torn banner and splintered beams. No flames. Original design; no third-party source.

## Results (`art/out/ai399/hall/`)

| | Old (AI-374) | New |
| --- | --- | --- |
| Cell / pivot / draw_scale | 300x300 / 150,294 / .943 | same |
| Shadow (size, offset) | 221x31 at 40,279 | same |
| Idle | 290x281 | 282x281 |
| c1 / c2 / c3 | 270x112 / 270x137 / 290x197 | 280x137 / 280x207 / 282x253 |
| d1 / d2 / rubble | 290x281 / 290x228 / 267x151 | 282x281 / 282x242 / 270x139 |
| Atlas | 640x780 | 640x888 |
| Colour + mask P8 + shadow | about 51 KB | 63 KB (checker limit 70 KB) |
| Team mask share, idle | at least 20 % | 23.8 % |
| 40 px overlap with Human / Orc / Elf / Undead (IoU) | .80 / .75 / .71 / .81 | .76 / .72 / .77 / .78 |

`checks_building.py` passes every gate (`hall/checks/metrics.json`), including 2 px clearance to the cell edge in all states. The IoU numbers come from `iou399.py`, which is my own reimplementation; AI-374 kept no script, so compare old and new within this table only.

Contact sheets: `art/out/ai399/sheets/halls_1x.png` and `halls_phone.png` (five Halls, Dwarf Barracks, old Hall), `states_1x.png`, `states_phone.png`, `art/out/ai399/hall/checks/seat_swap.png`.

## Import list for the Unity card

Copy from `art/out/ai399/hall/` over `unity/Assets/AshAndIron/Art/Wave2/Dwarf/Buildings/Resources/`, keeping the existing `.meta` files:

| Source | Target |
| --- | --- |
| `hall_atlas.png` | `dwarf_hall_atlas.png` |
| `hall_atlas_mask.png` (not `_p8`) | `dwarf_hall_atlas_mask.png` |
| `hall_atlas.json` | `dwarf_hall_atlas.json` |
| `hall_shadow.png` | `dwarf_hall_shadow.png` |

The atlas is 108 px taller than before; check that the importer's max size and non-power-of-two settings do not rescale it. The Hall portrait is taken from the atlas or drawn separately: check the selection card after import. No code change is expected.

## Weak points

- Judged on composited sheets only, not in the game or on a phone.
- The banners are large flat marigold fields; the one above the pediment can read as a hung sign more than cloth.
- The forge door is a single flat orange strip with no gradient; the smoke is three small puffs and is easy to miss.
- The rock is faceted but smooth: no moss, snow or strata, and it is the largest grey mass among the Halls. Grey rock near grey boulder terrain is untested.
- c1 is mostly rock and reads as "a quarry" more than "a building site".
- d1 is subtle at phone size (cave hole, cracks, beam); the summit and pennant do not change until d2.
- The building overlaps about the same screen area as before but is solid where the old roof was, so a unit walking behind it is hidden slightly more at the peak.

## Part 2: Undead roofs (ai-367 item 6c, AI-400a weak point)

Separate commit. Crypt: a flat roof of heavy stone slabs with a ridge of bone spikes; c3 shows open rafters. Graveyard: the hut has a grey-brown thatch lean-to instead of a second slate roof. Settlement: broken stone tiles with a hole and bare rafters, and two ragged team cloths thrown over them, instead of one dark panel. Output in `art/out/ai399/undead/{crypt,grave,settlement}/` (rebuild: `sh art/run399u.sh <name>`), sheet `art/out/ai399/sheets/undead_before_after_1x.png` / `_phone.png`.

| | Cell / pivot / shadow | Idle px before to after | Team mask share % | Colour + mask P8 + shadow KB |
| --- | --- | --- | --- | --- |
| Crypt | unchanged | 241x186 to 234x205 | 20.3 | 33 |
| Graveyard | unchanged | 211x232 to 211x232 | 26.1 | 26 |
| Settlement | unchanged | 223x176 to 201x176 | 27.2 (was 14.8) | 21 |

`checks_building.py` has no FAIL line on any of the three (mask floor 12).

Import: copy `<name>_atlas.png`, `_atlas_mask.png`, `_atlas.json`, `_shadow.png` over `unity/Assets/AshAndIron/Art/Wave2/Undead/Buildings/Resources/undead_<name>_*`. AI-400b imports the AI-400a Settlement; take the Settlement from this folder instead, or re-copy it afterwards.

Weak: the Crypt slabs are about as pale as the Undead stone walls, so the roof relies on the coffin fence and team cloth for separation; its height grew by 19 px. The thatch is a fairly even field at phone size. The Settlement cloth now covers much of the broken tiling. The d1/d2 flame blobs on all three are unchanged and render as pale tan shapes (these configs do not set `ember_keep`).

## Next action

Unity import card: copy the four Dwarf Hall files (table above) and the three Undead folders, then an art director look at the Hall in a Dwarf match on a phone-sized view.
