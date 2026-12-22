# AI-336 Elf unit atlas import (technique D)

## Checkpoint 2026-12-22 (Game Coder)
- Status: committed on c/ai-336-elf-import (not pushed). Presentation only, behind `?art=atlas`.
- Art: art/out/ai333 (c/ai-333-elf-units 06356e0) -> unity/Assets/AshAndIron/Art/Wave2/Elf/Resources/el_<name>_atlas{.png,_mask.png,.json}, 11 units (heroes 150 px cell, rest 112/128, read from each JSON). Metas cloned from the Dwarf importer settings with fresh GUIDs. mask_p8 and shadow PNGs not imported (no reader). Names unchanged.
- Kind map (Atlases and KindList): Grove Tender=el_tender, Bladedancer=el_bladedancer, Thorn Guard=el_thornguard, Sylvan Archer=el_archer, Forest Sentinel=el_sentinel, Grove Warden=el_warden, Druid=el_druid, Woodland Scout=el_scout, Thorn Ballista=el_ballista, Faelar Swiftwind=el_faelar, Aelindra Moonwhisper=el_aelindra.
- Elf kinds without an atlas: none among units (only the Elf buildings and Grove Warship, which are out of scope). Atlases without a kind: none.
- Grove Tender: worker facing gate added with Peasant, Peon, Delver. Atlas clips are idle, walk, gather, attack, death (no gather_wood/gather_mine), so GatherClip uses the `gather` alias; the AI-325 resource-clip logic and AI-330 door stand apply unchanged.
- Seat colour: FirstMatchSeatColour (Elf hue 155 from AI-334), no change.
- Dev showcase: `?eshow=1` (same gate as ?oshow/?dshow): five-plus-six Elf units and heroes, Grove Tender beside Peasant / Peon / Delver, two gathering Tenders. Works with `?seat=elf,human`.
- Scope add (coordinator, from AI-334 art review): DwarfScale Rune Forge .54 -> .60, Stone Bastion .58 -> .62, Deep Mine default .71 -> .56 (new case). Draw only.
- Validation: RunOpeningEconomy exit 0, AI004_OPENING_FIXTURES_SUCCEEDED printed (no new rule, no new key); pins 602 lines, 0 diff vs .tmp/pins-current.txt (BOM/CR ignored). Dev web build, check-web and captures: see the report block below.
- Captures (412x915, unity/Logs/ai336-shots/, uncommitted): script unity/scripts/shot-elf-atlas.mjs.
- Results: dev web build AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=61392610; served on port 4260 (stopped); check-web --mobile ?art=atlas PASS in 16590 ms. Provisional until the SHA is frozen.
- Captures in unity/Logs/ai336-shots/: elf-showcase (default Human seat, so Tenders sit beside Peasant/Peon/Delver in blue), elf-showcase-seat (?eshow=1&seat=elf,human, teal), elf-match (Elf player, normal match, gameplay zoom on meadow), dwarf-bshow (?art=atlas&seat=dwarf,human&bshow=1, new building scales).
- Weak spots: Tender has no gather_wood/gather_mine clips (alias used); showcase spacing of 2 cells overlaps wide units; the elf-match shot shows only starting units, a full Elf army on grass is only in the showcase-seat shot; Elf buildings and Grove Warship still default art.
- Next: art director review of the captures (teal against grass, Tender vs Peasant/Peon/Delver, Dwarf building scales).
