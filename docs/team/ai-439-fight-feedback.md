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

(filled in after the run)
