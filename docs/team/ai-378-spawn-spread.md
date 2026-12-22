# AI-378 spawn at the door, default rally, separation

Branch `c/ai-378-spawn-spread` (base 836f80b2). Covers item 4 of the AI-367 audit and the "one ball" part of the art response.

## Rules (offline `FirstMatchSpread.cs`, Quantum `WorldSpread.cs`; integer only, ties by lower y then lower x, then lower id)
- **Door cell.** Every trained land unit (workers, scouts, heroes included) spawns on the first free cell of the AI-263 fan: 2 cells out toward the map centre (`TryHeroSlot`, offline; `SpawnCell`, Quantum), else the old nearest-free search. Ships keep the water search.
- **Default rally.** With no rally entry, a trained non-worker, non-scout, non-ship unit gets a Move to 3 cells out on the same side (nearest passable cell if blocked). Workers keep AI-369 auto-gather; an explicit rally wins; a Scout stays Idle (the computer's scout logic reads Idle).
- **Separation, Move.** A Move walker within 3 cells (Chebyshev) of a target cell held by another unit (not walking away) or a structure retargets to the nearest free passable cell within 4 rings (squared distance, y, x), skipping cells that are the target of another Move/Advance and the First Land passage. Applied when a stride is due, in `Walk`. Skipped in Quantum for Skirmish group walkers (they own a slot).
- **Separation, Idle.** An Idle combat unit with no fight target that shares a cell with a lower-id friendly unit (not walking away) steps to the nearest free cell within 3 rings as a plain Move. Attacking, Advance, Raid, Defend and Guard units are never touched.
- **Presentation.** HP bars already draw last: `BarOrder = 40` is above the occlusion silhouette (30) and the y-sorted units (10). No change.

## Fixture
`VerifySpawnAndSpread` (key `spawn_spread=1`): Footman on the door cell (bar.x+2), Move to the default rally (bar.x+3), arrives Idle; an explicit rally wins; 8 units given one Move end on 8 distinct cells within 4 of it; an Idle stack of two spreads (higher id leaves).

## Re-pinned assertions (`// AI-378`)
spawn_offset (three cells), group baseline single Move (now 6 distinct cells, one on the tap), the three "Idle after" checks (Idle or stepping off a shared cell), UpgradeHall gold (the door-spawned Peasant delivers no load within 480 ticks), identity hashes (passive, opening, hall, troops, state-move golden), passive Defeat 6840 to 6836, Easy 8640 to 8636, Hard 3789 to 3785, AI117B_RAID hall hits.

New pins: `ai-378-pins-new.txt` (639 lines; baseline 638 plus the nav-budget timing line).
