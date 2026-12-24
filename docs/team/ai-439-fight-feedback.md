# AI-439 See friend, foe and orders in a fight

Presentation only. No rule, save or button changes.

## Why only a sliver of the move marker showed

Three causes together:

1. `IssueGroupOrder` called `ShowMarker` once per unit on its formation spot, and there is only one marker object, so the marker sat on the last unit's spot, not on the finger.
2. With painted art the marker sprite was drawn at `BehindOrder` (under units and buildings) and shrunk to 60 percent, so a building hid most of it.
3. The group move never added the AI-305 ripple (only single and card orders did), so nothing else answered the tap.

## Changes

- Health bars: enemy bars end in two red diamonds with a dark rim and are red at any health; own bars are green, yellow, orange (never red). Painted unit bars are about 4 px high at 412x915. Team 0 is the local seat also online, so both seats and mirror matches work. Selection rings unchanged.
- Damage numbers: at most 4 on screen, one per target (hits within 0.3 s add up), hits on the own side push out others. Smaller: about 10 (enemy) and 13 (own) layout units instead of 14. Projectiles, tower shots included, are untouched.
- Order marker: a 36 px ring with three iron arrowheads closing inward, gold for move and red for attack or attack-move, 0.8 s, drawn in the HUD layer above all buildings and units, at the tapped spot (on the target cell when the order snaps to a building, deposit or enemy, or comes from a minimap). Shown when the order is accepted (within one tick). A refused tap gets none; a later online rejection clears it. The old purple refusal glyph is unchanged.
- Minimap: deposits are small dim diamonds, mine ground is duller, units are round dots 4 px, buildings squares 6 px, headquarters 7 px. Fog rules unchanged.

## Evidence

- Fixtures: `AI004_OPENING_FIXTURES_SUCCEEDED` on the final tree, new keys `friend_foe_bars=1 few_numbers=1 order_marker=1 minimap_quiet_deposits=1`. Log `unity/Logs/ai439-fix.log`.
- Pins: 787 lines. Against the baseline of this branch (777 lines, tree 6d82d013): 10 added, 0 removed. The current baseline (780 lines, tree 0cc89521) also has three AI130J_SHEET close lines from AI-441, which this branch does not contain yet. All 10 are log lines of the new fixtures (AI023_ORDER, AI023_REJECT, AI029_GROUP_ORDER, AI087_ORDER, AI110_TAP, AI302B_ATLAS_LOADED).
- Old fixtures updated: CombatHud (ripple tests became marker tests; number tests use separate targets), minimap size pin 6/5/3 to 7/6/4.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED bytes=22326320`; Web.wasm.unityweb SHA-256 2289a98883cc48a5c6cc69a56846a8a36563022d2c47f2957321035bc75c6ca0, Web.data.unityweb 0c82251e0a5352c0ca5a1aea80ace29c1dbb8085a245d6a6621990202333279d. Built from the working tree that was then committed.
- Screenshots (not committed) in `.tmp/ai-439-shots/`: Chromium software GL, touch, DPR 2, 412x915 and 360x640, staged saves. `after-*` files, grayscale sheets `c_marks2.png`, `c_fight.png`, `c_fight360.png`, map `c_map.png`. Before pictures are the AI-145 ones in `.tmp/ai-145-shots/art/` (main 0bb89a5e; no separate before build was made, so there is no before picture of a tap at 360).
- Seen: gold marker on the tapped spot at both sizes, over buildings and soldiers; red marker on an attacked enemy (360 Undead); diamonds readable in grayscale; far fewer numbers; round unit dots and dim deposit diamonds on the large map.

## Not verified

- A real phone (marker timing and bar size in sunlight).
- An online match (both seats and mirror): relies on the view already putting the local seat at team 0; no two-client run.
- A tower actually firing in a screenshot.
- A red marker screenshot at 412x915.

## Weak

- The enemy diamonds are small (about 7 px); in grayscale the shape is there but not loud. `EnemyCap` in AshAndIronPresentation is the knob.
- The small minimap has about 1 px a cell, so units in a base still pile up over each other.
- The small duplicate minimap in the bottom bar stays (verdict finding 7 mentions it; not in this card).
- Online, a refused order shows the marker until the rejection arrives.
- The old purple refusal glyph is still shown on a refused world tap.

## Next action

game-art-director: retake `human-412-fight`, `undead-412-fight`, the order tap and the map on this branch and judge findings 1, 2 and 7.
