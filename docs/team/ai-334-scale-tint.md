# AI-334: Dwarf draw scale, silhouette tint, Elf seat colour

Branch `c/ai-334-scale-tint` from 4ca3414. Presentation only; no footprint or sim change.

## 1. Dwarf BuildingScale (idle-frame width x scale x draw_scale, world px; Human counterpart at .71)
| Dwarf kind | before (.71) | brief value | final | Human | ratio before / final |
|---|---|---|---|---|---|
| Mountain Hall | 194 | .64 | .64 (175) | Town Hall 167 | 1.16 / 1.05 |
| Iron Barracks | 161 | .64 | .64 (145) | Barracks 136 | 1.19 / 1.07 |
| Stone Bastion | 114 | .66 -> 1.30 | .58 (93) | Guard Tower 82 | 1.40 / 1.14 |
| Rune Forge | 173 | .62 -> 1.31 | .54 (131) | Blacksmith 115 | 1.50 / 1.14 |
| Powder Hall | 171 | .62 | .62 (150) | Archery Range 131 | 1.31 / 1.15 |
| Deep Mine | 185 | stays .71 | .71 | Farm 114 | 1.63 (kept per brief, not comparable) |
| Foundry | 185 | stays .71 | .71 | none | - |

Bastion .66 and Forge .62 missed the 1.15x target, so they were lowered to .58 and .54 (used values). Widths are computed from the atlas JSON, confirmed by eye on the 412x915 captures.

## 2. Occlusion silhouette
The fill was already a flat seat colour (not the sprite colours) but lightened 35 percent toward the pale tone, which made Marigold read as Hall tan. It now uses the saturated seat tone (`Seats[c][1]`) at the existing `SilhouetteAlpha` .35, outline unchanged, all races. cshow captures: the Dwarf silhouette is clearly orange against the tan stone; the Orc one is a single red shape with no stacked block (Pass Zero intact).

## 3. Seat colours (mid tone RGB, hue)
- Emerald (Elf): 2FA862 (47,168,98) hue 145 -> 1FA86C (31,168,108) hue 155. Dark 0F5F3A -> 0E5F40, light 8FE8A8 -> 86EBB8. Default-art Sylvan ramp M (86,164,104) -> (60,164,116), L/D shifted alike.
- Teal (spare): 1FA3B5 (31,163,181) hue 187 -> 1BA0C8 (27,160,200) hue 194; dark 0D5A7A, light 8ED8F2. Default-art Teal ramp M (40,164,182) -> (30,150,200).
Cobalt (hue about 220) stays apart from Teal by saturation and value; a Cobalt-vs-Teal side-by-side was not captured.

## Validation
- `FirstMatchFixtureVerifier.RunOpeningEconomy`: AI004_OPENING_FIXTURES_SUCCEEDED, `seat_colours=1` present. Run before the Bastion/Forge scale values were lowered (draw constants only; the rules do not read them).
- Pins: 601 = 601, 0 diff against `docs/team/ai-350-pins-new.txt` (the base's baseline; origin/main was not merged). `.tmp/pins-current.txt` had moved to 602 lines for AI-352.
- Dev web build (`ASH_DEV_BUILD=1`), `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=59796275` (first) / 59796275 (final), port 4260, `check-web --mobile`: PASS (both builds).
- Captures (not committed): `unity/Logs/ai334-shots/` bshow-dwarf (before tweak of Bastion/Forge), bshow-dwarf-after, bshow-human, cshow-dwarf, cshow-orc, elf-default-art (`?seat=elf,human&cshow=1`), elf-atlas.
