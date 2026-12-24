# AI-408: both seats get the same result for mirrored orders

## Cause

The last tie-break between equal cells was "lower y, then lower x" for both seats. The seats are mirror images, so seat 0 and seat 1 picked different cells and walked different distances.
All five map files are exactly point-symmetric (0 tile mismatches, mirrored bases, main deposits and start units) and First Land's terrain is x-mirrored, so no map explains a gap.

## Rule

Group gather (`StandsBefore`): of equally near stand cells the one with the shorter haul to the nearest Hall or finished Settlement wins; only then `SeatOrder`.
The haul step also applies to seat 0, so its gather cells can change. Mirroring alone gave 0 gap too, but left both seats at 124 ticks for the first gold on the three small maps
(the slower seat's value); with the haul step both get 108.

`FirstMatchSimulation.SeatOrder` / `WorldSim.SeatOrder`: ties between equal cells are "lower y, then lower x" in the seat's own frame: unchanged for seat 0, point-mirrored for seat 1 on a map, x-mirrored on First Land.
No speed, yield, cost or distance rule changed, and workers still start only on an order.

Applied to:

- group gather standing cells (the card's case)
- group Move and Advance slots
- the door fan for trained units (its y offsets turn for seat 1) and the nearest-free spawn fallback
- arrival and idle spreading, the default-rally fallback
- deposit order at equal distance from a base (finite stock and worker limits pick among these)
- the worker tools: a rally beside two deposits, and ALL IDLE TO WORK's nearest deposit

## Loads, ticks to first / third / tenth load

Three workers sent to the seat's deposit, same race on both seats, no computer. "Gap" is the largest difference of the three.

| Map | Resource | Order | Before seat 0 | Before seat 1 | Gap | After seat 0 | After seat 1 | Gap |
|---|---|---|---|---|---|---|---|---|
| First Land | gold | single | 114/158/498 | 114/158/498 | 0 | 114/158/498 | 114/158/498 | 0 |
| First Land | gold | group | 114/162/498 | 114/158/498 | 4 | 111/166/495 | 111/166/495 | 0 |
| First Land | wood | single | 126/169/581 | 126/169/581 | 0 | 126/169/581 | 126/169/581 | 0 |
| First Land | wood | group | 126/169/578 | 126/169/578 | 0 | 126/169/578 | 126/169/578 | 0 |
| First Land | stone | single | 169/221/727 | 169/221/727 | 0 | 169/221/727 | 169/221/727 | 0 |
| First Land | stone | group | 166/221/724 | 183/221/767 | 43 | 166/221/724 | 166/221/724 | 0 |
| Ashford (classic) | gold | single | 157/165/619 | 157/165/619 | 0 | 157/165/619 | 157/165/619 | 0 |
| Ashford (classic) | gold | group | 157/176/627 | 157/176/609 | 18 | 157/165/609 | 157/165/609 | 0 |
| Ashford (classic) | wood | single | 145/156/481 | 145/156/481 | 0 | 145/156/481 | 145/156/481 | 0 |
| Ashford (classic) | wood | group | 142/159/489 | 148/153/489 | 6 | 145/159/481 | 145/159/481 | 0 |
| Ashford (classic) | stone | single | 150/158/639 | 150/158/639 | 0 | 150/158/639 | 150/158/639 | 0 |
| Ashford (classic) | stone | group | 147/166/639 | 150/150/576 | 63 | 150/150/576 | 150/150/576 | 0 |
| Ashford (expanded) | gold | single | 157/165/619 | 157/165/619 | 0 | 157/165/619 | 157/165/619 | 0 |
| Ashford (expanded) | gold | group | 157/176/627 | 157/176/609 | 18 | 157/165/609 | 157/165/609 | 0 |
| Ashford (expanded) | wood | single | 145/156/481 | 145/156/481 | 0 | 145/156/481 | 145/156/481 | 0 |
| Ashford (expanded) | wood | group | 142/159/489 | 148/153/489 | 6 | 145/159/481 | 145/159/481 | 0 |
| Ashford (expanded) | stone | single | 150/158/639 | 150/158/639 | 0 | 150/158/639 | 150/158/639 | 0 |
| Ashford (expanded) | stone | group | 147/166/639 | 150/150/576 | 63 | 150/150/576 | 150/150/576 | 0 |
| Pinewatch | gold | single | 122/138/437 | 122/138/437 | 0 | 122/138/437 | 122/138/437 | 0 |
| Pinewatch | gold | group | 124/133/442 | 108/149/426 | 16 | 108/149/426 | 108/149/426 | 0 |
| Pinewatch | wood | single | 139/145/490 | 139/145/490 | 0 | 139/145/490 | 139/145/490 | 0 |
| Pinewatch | wood | group | 128/153/464 | 134/150/470 | 6 | 134/150/470 | 134/150/470 | 0 |
| Pinewatch | stone | single | 128/139/554 | 128/139/554 | 0 | 128/139/554 | 128/139/554 | 0 |
| Pinewatch | stone | group | 128/139/554 | 128/139/554 | 0 | 128/139/554 | 128/139/554 | 0 |
| Ironbreak | gold | single | 122/138/437 | 122/138/437 | 0 | 122/138/437 | 122/138/437 | 0 |
| Ironbreak | gold | group | 124/133/442 | 108/149/426 | 16 | 108/149/426 | 108/149/426 | 0 |
| Ironbreak | wood | single | 139/145/490 | 139/145/490 | 0 | 139/145/490 | 139/145/490 | 0 |
| Ironbreak | wood | group | 128/153/464 | 134/150/470 | 6 | 134/150/470 | 134/150/470 | 0 |
| Ironbreak | stone | single | 128/139/554 | 128/139/554 | 0 | 128/139/554 | 128/139/554 | 0 |
| Ironbreak | stone | group | 128/139/554 | 128/139/554 | 0 | 128/139/554 | 128/139/554 | 0 |
| Twinmere | gold | single | 122/138/437 | 122/138/437 | 0 | 122/138/437 | 122/138/437 | 0 |
| Twinmere | gold | group | 124/133/442 | 108/149/426 | 16 | 108/149/426 | 108/149/426 | 0 |
| Twinmere | wood | single | 139/145/490 | 139/145/490 | 0 | 139/145/490 | 139/145/490 | 0 |
| Twinmere | wood | group | 128/153/464 | 134/150/470 | 6 | 134/150/470 | 134/150/470 | 0 |
| Twinmere | stone | single | 128/139/554 | 128/139/554 | 0 | 128/139/554 | 128/139/554 | 0 |
| Twinmere | stone | group | 128/139/554 | 128/139/554 | 0 | 128/139/554 | 128/139/554 | 0 |

## Mirrored-match scenarios (Human against Human, both seats given mirrored orders)

| Scenario | Before (file maps) | After (file maps) |
|---|---|---|
| Group Move of the soldiers | seats differ from tick 9 (small maps) or 35 (Ashford) | identical for 700 ticks |
| Train 5 workers | identical | identical |
| Train 3 with a unit on the door cell | not measured | identical for 3000 ticks |
| Both armies Advance into each other | differ from tick 9 to 937 | Ashford classic and expanded still differ (1 and 9 hp apart at the end, from the approach cell, item 1); Pinewatch, Ironbreak, Twinmere differ from tick 652 to 1054 |

## Remaining asymmetries (for cards)

1. **The attacker's approach cell breaks ties by lower y, then lower x, for both seats** (`ApproachCell`, offline and `WorldSim`).
   Mirroring it was built, measured and taken out again. With it, the two Ashford clashes ran identically; without it they end 1 and 9 hp apart, so no real seat advantage was measured.
   But the computer is seat 1, and with it the computer's first hit on a passive player's Hall on Ashford came later: Normal 2305 to 2393, Hard 1965 to 2220 ticks (13 s), measured in the harness and by reverting each change alone.
   That is a solo difficulty change. A card should mirror it together with a curve retune, or only when both seats are human.
2. **Actors are stepped in list order, so seat 0 moves and strikes first. This is a real advantage.** Reversing only the order in which the seats' units are stepped, in the mirrored clash (measured with item 1 mirrored):
   Pinewatch flips from seat 0 winning (1424 hp left against 496) to seat 1 winning; Ironbreak and Twinmere flip which seat keeps the extra unit (hp 1665/1695 to 1695/1665).
   A fix needs a design choice (simultaneous damage, or alternating the first seat by tick) and moves every combat pin.
3. **Idle acquire cadence is `(tick + id) % 4`.** Mirrored units have different ids (seat 0 Blades 5 and 6, seat 1 11 and 16), so one looks for enemies up to 3 ticks before its mirror.
   Read from the code; not isolated in a run. Not systematic for one seat.
4. **Path step ties are not mirrored** (A* open list by cell index, fixed neighbour order in the fallback and the flow field).
   On open routes it hardly shows: 1 of 400 mirrored routes per map took different cells (0 of 400 on Twinmere), none differed in cost.
   With the step order reversed to cancel item 2, mirrored units still ended on different cells on four maps (first difference tick 321 to 795), so crowds are probably affected.
5. **First Land's roster is not mirrored:** seat 0 starts with Blades at 8,12 and 8,14; seat 1 has only the mirror of 8,12. This is the old tutorial start. PvP on First Land is unfair until that changes.
6. Not changed: ferry and ship landing sorts (naval), computer build sites (computer only, PvP has none), the Skirmish-ruleset group slots in `SkirmishNav` (scale prototype).

## Harness

The before and after numbers come from a dotnet harness that links the rule sources; it is not committed. `seat_fairness=1` keeps the load comparison, the group Move and the held-door training in the fixture.

## Validation

