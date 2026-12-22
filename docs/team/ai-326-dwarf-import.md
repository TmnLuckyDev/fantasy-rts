# AI-326 Dwarf unit atlas import (technique D)

## Checkpoint 2026-12-22 (Game Coder)
- Status: Done, committed on c/ai-326-dwarf-import (not pushed). Presentation only, behind `?art=atlas`.
- Art: art/out/ai318 (c/ai-318-dwarf 87cd23d) -> unity/Assets/AshAndIron/Art/Wave2/Dwarf/Resources/dw_<name>_atlas{.png,_mask.png,.json}, 8 units, metas cloned from the Orc importer settings. mask_p8 and shadow PNGs not imported (no reader; units use the shared soft shadow, as Orc).
- Kind map (FirstMatchAtlasArt.Atlases and KindList, death ghosts use KindList): Delver=dw_delver, Ironbreaker=dw_ironbreaker, Hammerguard=dw_hammerguard, Thunderer=dw_thunderer, Runebolt Gunner=dw_gunner, Stoneguard=dw_stoneguard, Thorin Stoneheart=dw_thorin, Bromm Thunderforge=dw_bromm. Name Thorin kept.
- Dwarf kinds without an atlas (stay on default art): Siege Cannon, Tunnel Pathfinder (and the Dwarf buildings and Iron Warship). Atlases without a kind: none.
- Delver: facing gate added next to Peasant and Peon. The atlas has only the `gather` alias (no gather_wood/gather_mine), so GatherClip falls back to it.
- Seat colour: AI-319 FirstMatchSeatColour (Dwarf = Marigold), no change needed.
- Dev showcase: `?dshow=1` (same gate as ?oshow; Application.isEditor || Debug.isDebugBuild, no session). Rows: six Dwarf units, Thorin and Bromm, Delver beside Vesha / Peasant / Peon, two gathering Delvers. Works with `?seat=dwarf,human`.
- ?oshow fix: the showcase looked for a "Town Hall" only, so it never spawned for a non-Human seat (AI-325 report). Both showcases now use any race headquarters.
- Validation: RunOpeningEconomy exit 0, AI004_OPENING_FIXTURES_SUCCEEDED printed (no new rule, no new key); pins (^AI\d+ minus NAV_BUDGET and marker) 587 lines, 0 diff vs .tmp/pins-current.txt. Dev web build AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=58747110; served on port 4253 (stopped afterwards); check-web.mjs --mobile ?art=atlas PASS in 13517 ms. Provisional until committed SHA is frozen.
- Captures (412x915, Pixel-like Chromium swiftshader, dpr 2) in unity/Logs/ai326-shots/: dwarf-showcase-412x915.png, dwarf-showcase-seat-412x915.png (dshow + seat=dwarf,human), dwarf-match-412x915.png (Dwarf player normal match), delver-vs-vesha-zoom.png (crop of the showcase, 2x nearest). Script: unity/scripts/shot-dwarf-atlas.mjs.
- Weak spots: Dwarf units are wide, so the 2-cell showcase spacing overlaps them; Mountain Hall and buildings are still default art; Delver vs Vesha in one seat colour reads by silhouette and skin (Delver front-on helmet and beard, Vesha green) but stays the closest pair; no Dwarf unit has a Dwarf-only attack/gather clip variant beyond the baked ones.
- Next: art director review of the captures; then Dwarf building atlases.
