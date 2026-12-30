# AI-541: scenery for the campaign maps (2026-12-29)

Branch `c/ai-541-campaign-props`, from `c/ai-521-first-map` (b5c4c332). Painted art only, original designs, no team colour, no colliders.

## The pieces

Sheet `Art/Wave2/Env/Resources/campaign_*`: 22 pictures, 1024x544, baked like the landmarks. Sources outside git in `.tmp/ai541-keep` (`props/run.sh`). All pictures on one sheet: `.tmp/ai-541-shots/all-pieces.png`.

| Prop name | Cells (blocks) |
|---|---|
| `belfry_silent`, `belfry_restored` | 3x2 (yes) |
| `pen_front`, `pen_side` | 1x1 (yes) |
| `pen_gate_open`, `pen_gate_closed` | 2x1 (no) |
| `campfire`, `loot` | 1x1, 2x1 (no) |
| `tent_large`, `tent_small`, `tent_leader` | 3x2, 2x1, 4x2 (yes) |
| `cart_closed`, `cart_open` | 2x1 (yes) |
| `house_b`, `house_c`, `well` | 3x2, 3x2, 1x1 (yes) |
| `shrine_stone`, `shrine_stone_lit`, `spring_calm`, `spring_glow`, `lookout` | 2x2 (yes) |

Both states of a pair have the same size. **No mission code swaps a prop yet.**

## Map placement

Not committed: AI-526 places the props on its larger map. The placement used for the pictures (old 56x36 map, without the leader's tent, lookout and spring) is in `.tmp/ai541-keep/millbrook-placement.patch`; with it the map tool said `CAMPAIGN_MAP_OK`. It draws the pen's two stone walls as closed grass plus `pen_side`, and closes five more cells (small tent, cart, well).

## Memory and download

Sheet, table and shadow: about 97 KB of source files. Development Web build 70,917,559 bytes, 127,375 more than AI-521's (with 18 of the 22 pictures). Texture memory 2.13 MiB (RGBA32 in WebGL), loaded only when a map names one of these pieces.

## Checks

- `VerifyCampaignMaps` alone, now with "every prop has its picture" over the whole list: `ONE_TEST_OK campaign_map=1`, exit 0.
- One development Web build (`AI018_WEBGL_BUILD_SUCCEEDED`), looked at 360x640 and 412x915, scale 2, port 4292: `.tmp/ai-541-shots/a-*.png`. The belfry, houses, well, pen, tents, cart and shrine read at 360. The campfire was dull there and was rebaked brighter afterwards.

## Weak and not verified

- Not seen in the game: the brighter campfire, `tent_leader`, `lookout`, both springs, every second state (restored bell, closed gate, open cart, lit stone).
- The 412x915 pictures were taken but not judged; only the 360 ones were looked at.
- The small tent is partly covered by the grunts standing beside it. The loot pile is pale and small. The pen's side pieces leave a small step at the lower corners.
- Not run: the whole fixture suite, pins, a phone, Android, a release build.

## Exact next action

AI-526 places the props on the larger map and looks at the leader's tent, lookout, spring and campfire in one development build.
