# AI-497 New soldiers stand free of buildings and of each other

Branch `c/ai-497-spawn-place` from `53ad4210`. Rules change in both simulations. Room version `ai497-1`.

## Why they heaped up

- The default rally was 3 cells beside the producer, on its own row. In a base that row holds other buildings.
- The overflow took the nearest free cell by distance, so soldiers went to the cells behind buildings (screen up, +y) and to edge neighbours, where one drawing covers the next.
- Not the cause: shared cells (0 measured) and the exit cell (units leave it at once).

## Rule

For a player's seat only (not the computer), at the moment a soldier is trained (`FirstMatchSpread.Muster`, `WorldSim.Muster`):

- A rally the player set is taken exactly while it is free. The next soldiers take the nearest good cell around it.
- With no rally the point is in front of the building: 1 cell toward the map centre, 2 cells down (was 3 cells beside it).
- Good cell, in this order: not behind a building, tree, rock or mine; not on a straight line from the Hall to its deposits; no soldier on an edge neighbour. Then the distance to the point. Search is the cells walkable from the point within 8.
- Workers, scouts, ships and the computer's army are unchanged. Units never block paths, so no exit can be closed (from the existing design, not re-tested).

## Measured

Scripted bots (both seats players, two Barracks and a Range, 24 soldiers per seat, no attack), Ashford, both seats summed. "Behind" uses the box in the rule: a building covers 1 column each side and 2 rows behind (Hall 2 and 3). "Covered" means a unit stands on the cell directly in front. Values are the same at 5 and at 10 minutes (the army is full by 5).

| Race | Soldiers | No rally, before: behind / covered / either | No rally, after | Rally set, before | Rally set, after |
|---|---:|---|---|---|---|
| Human | 48 | 24 / 26 / 35 | 3 / 0 / 3 | 1 / 38 / 39 | 1 / 4 / 5 |
| Orc | 48 | 24 / 26 / 35 | 3 / 0 / 3 | 1 / 38 / 39 | 1 / 4 / 5 |
| Dwarf | 48 | 24 / 26 / 35 | 3 / 0 / 3 | 1 / 38 / 39 | 1 / 4 / 5 |
| Elf | 48 | 25 / 25 / 35 | 3 / 0 / 3 | 1 / 38 / 39 | 1 / 4 / 5 |
| Undead | 50 | 27 / 27 / 37 (26 covered at 5 min) | 3 / 0 / 3 | 1 / 40 / 41 | 1 / 4 / 5 |

Shared cells: 0 in every case, before and after. The soldiers left behind or covered are ones that stood there before (start units, a building put up in front of them) or were moved by the old settle rule.

## Computer waves

- With a player that trains no soldiers, departure ticks and sizes over 30,000 ticks are identical before and after on Easy, Normal and Hard. The computer's rules are untouched.
- With a player army standing at home the later waves move, because the fights at the base differ: first wave identical, Easy identical, sizes identical, Normal and Hard later waves move by up to about 1,400 ticks (in this lab the soldiers no longer replace losses the same way). This is interaction, not a plan change.

## What moves

- Parity oracle output, old against new (83 replays, both computer modes): 18 scripts differ, all of them ones that train soldiers or heroes: `p1-build-*` (3), `p1-hero-start-*` (3), `p1-heroes-*` (5), `p1-loadout-*` (7). `p1-combat-*` and `p1-movement-*` are equal.
- Goldens: the six `skirmish-*.golden` come from the combat and movement scripts, so none should move.
- Pins: not measured (no full fixture run). Expect the traces and identity hashes that train soldiers (opening, troops, Hall, army rally groups).
- New scripts: `p1-muster-{ashford,pinewatch,first-land}.replay` (`gen-p1-muster.mjs`).

## Fixture

New key `spawn_place=1` (inside `VerifySpawnAndSpread`). Re-pinned: the default rally in `spawn_spread` and in `VerifyStartLayout` (marked AI-497).

## Evidence

- World parity: `WORLD_PARITY_OK scripts=83 areas=match,units,bank,buildings` (both simulations agree, `--computer=off`).
- One-method Unity run of `VerifySpawnAndSpread` (with `spawn_place`), `VerifyArmyRally`, then `VerifyStartLayout`: the first two ran through. `VerifyStartLayout` stopped with `ArgumentNullException: shader` in `FirstMatchAtlasArt.Load`, called from its Hall-drawing check, before the changed assertion. The run therefore logged no `ONE_TEST_OK` and no keys.
- The changed default-rally assertion of `VerifyStartLayout` was checked in dotnet instead: 60 of 60 (every selectable map, five races, both seats).

## Not verified

- The full fixture run and its pins.
- `VerifyStartLayout` in Unity (see above). The coordinator's full run shows whether the shader error is only an effect of running it alone.
- How it looks in the drawn game: no build and no screenshots. "Behind" and "covered" are a cell box, not drawn pixels.
- Online play and a phone.

## Weak

- A soldier moved by the old settle rule or the Idle spread can still end behind a building.
- "In front" means down the screen for both seats, so the two seats are not exact point mirrors at home.
- The workers' road is a straight line, not the path they walk.
- Cells are chosen at training time. A building put up later can cover them.

## Next action

Join the branch, run the full fixture, re-pin the groups that train soldiers, then look at the pics/65 scene in a build.
