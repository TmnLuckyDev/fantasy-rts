# AI-339 Elf building atlas import (technique D)

## Checkpoint 2026-12-22 (Game Coder)
- Status: Done, committed on c/ai-339-elf-buildings-import (not pushed). Presentation only, behind `?art=atlas`.
- Art: art/out/ai335 (c/ai-335-elf-buildings 98904cb) -> unity/Assets/AshAndIron/Art/Wave2/Elf/Buildings/Resources/elf_<name>_{atlas.png,atlas_mask.png,atlas.json,shadow.png} (28 files, metas cloned from the Dwarf importer settings with new GUIDs). Names unchanged. Cells and pivots read from each JSON; draw_scale 0.943, clips idle, c1-c3, d1, d2, rubble on all seven.
- Kind map (Elf-only ids, HasBuilding needs an Elf seat, race decided by the `elf_` prefix): hall = Ancient Grove (288x300), circle = Blade Circle (Barracks, 320x256), tree = Sacred Tree (Farm, 288x288), watch = Living Watchtower (Tower, 256x320), lodge = Ranger Lodge (Range, 320x224), atelier = Leafweave Atelier (Smithy, 288x256), sanctuary = Moon Sanctuary (Elite, 320x300). No atlas: Briar Wall, Willow Harbor (Port), Grove Warship (default art; Settlement and Leaf Ferry likewise). Every atlas has a kind.
- Code: FirstMatchAtlasArt.cs only (BuildingAtlases, BuildingList, `elf_` race check, ElfScale as the DwarfScale default branch). ?bshow is race-aware by Role, so bshow=1 shows Circle, Watchtower, Atelier, Lodge, Tree and Sanctuary around the Grove; bshow=2 shows the states. Seat colour (Emerald), stencil 1, states, ghost, rubble use the shared paths.
- Scales (idle frame x scale x draw_scale, world px; Human at .71):

| Elf kind | w x h at .71 | Human counterpart w x h | chosen | w / h at chosen | w ratio | h ratio |
|---|---|---|---|---|---|---|
| Ancient Grove | 165 x 171 | Town Hall 167 x 174 | .73 | 170 x 176 | 1.02 | 1.01 |
| Blade Circle | 177 x 124 | Barracks 136 x 123 | .63 | 157 x 110 | 1.15 | .89 |
| Sacred Tree | 162 x 150 | Farm 114 x 90 | .57 | 130 x 120 | 1.14 | 1.33 |
| Living Watchtower | 115 x 198 | Guard Tower 82 x 133 | .51 | 83 x 142 | 1.01 | 1.07 |
| Ranger Lodge | 187 x 119 | Archery Range 131 x 123 | .62 | 163 x 104 | 1.24 (banner props, 1.25 cap) | .85 |
| Leafweave Atelier | 165 x 131 | Blacksmith 115 x 98 | .57 | 132 x 105 | 1.15 | 1.07 |
| Moon Sanctuary | 176 x 160 | Town Hall (no Human Elite atlas) | .70 | 174 x 158 | 1.04 | .91 |

  Living Watchtower height is .81 of the Ancient Grove (142 / 176) and is no narrower than the Guard Tower. Blade Circle and Ranger Lodge cannot meet both the width cap and the never-shorter rule (the art is wide and low); width wins, they come out .89 and .85 of the Human height.
- Validation: RunOpeningEconomy exit 0, AI004_OPENING_FIXTURES_SUCCEEDED printed (no new rule or key); `^AI\d+` pins 602 = 602, 0 diff vs .tmp/pins-current.txt (CR, BOM, NAV_BUDGET ignored). Dev build AI018_WEBGL_BUILD_SUCCEEDED bytes=61848423; port 4262; check-web --mobile `?art=atlas` PASS in 23291 ms. Provisional until the SHA is frozen.
- Captures (412x915, dpr 2, unity/Logs/ai339-shots/, not committed): bshow-elf (incl. units behind and in front of the Grove), bshow-elf-states, elf-base (normal match, Elf units), elf-silhouette (cshow=1), human-bshow (same camera). Script unity/scripts/shot-elf-buildings.mjs.
- Weak spots: the Circle and Lodge are shorter than their Human counterparts; widths and heights measured from idle frames, not on-screen pixels; Tree and Sanctuary have no direct Human peer; footprints unchanged; Wall, Harbor and Warship stay default art; building names pending the user rename decision.
- Next action: art-director review of the captures (serve-web from .tmp/ai-339 on 4262), confirm the scale table, then merge.
