# Art provenance register (art wave 2)

Assignment: AI-302a. Date: 2026-12-21. Applies to every shipped image, model, texture, sprite sheet, sound and font from AI-302b onward. Earlier procedural art (C# painters, Phaser exports) is covered by the existing code history and stays outside this register unless it is replaced.

## Rules (from D-302-01..04 and the AI-302 provenance rules)

1. One row per asset (or per asset set when the files share one author, tool, source and licence; list every output file path in the row).
2. A row must be complete before the asset is committed. No row means no merge. The art director checks the register at every card gate, and AI-302k audits all rows.
3. Source files are kept: .blend files, painted textures (.psd, .kra, .png layers), bake config and the exact bake script commit. Large sources go under `art-src/` (Git LFS, or a documented external store whose path and checksum are in the row). Build outputs go under `unity/Assets/AshAndIron/Art/`.
4. **Commissioned work:** signed work-for-hire or full copyright assignment stored with the source files (path in the row); the artist delivers layered or 3D source.
5. **AI involvement policy (D-302-04):** AI output is allowed only as **concept or texture input** that a human repaints, cleans and approves. It never ships as a final sprite, model or texture without that human repaint. The row records: tool name and exact version, licence text or URL (and a saved copy of the licence at that date), the full prompt text, seed (if available), the generated file path, and what the human changed. The tool licence must allow commercial use with no third-party character or style claim.
6. Prompts must not contain franchise names, game names, unit names from other games, or living artists' names. No img2img or reference upload of third-party art. No Warcraft, Age, Total War or similar assets, extractions or traced shapes. No inspiration boards in the repo.
7. **Third-party assets** (models, textures, brushes, fonts, sounds) only if CC0 or a paid licence that allows commercial redistribution and modification. Record the licence URL, a copy of the licence and the purchase or download proof.
8. Tools: record the exact version of Blender, bake script commit, Python, Pillow and any texture painter. Blender output rendered by our own scripts from our own models is our work and has licence `Proprietary (Ash & Iron)`; Blender and Python are not redistributed in the build.
9. The art director performs an originality check against the AI-040 watch list and signs in the approver column. A second check (game-architect or coordinator) is only needed if AI was involved.
10. Revoking: if an asset is later found to be unclear in provenance, mark the status `withdrawn`, replace it, and keep the row.

## Allowed values

- **Licence:** `Proprietary (Ash & Iron)`, `Work-for-hire (contract id)`, `CC0`, `Paid licence (id/url)`, `OFL` (fonts). Anything else needs coordinator approval.
- **AI involvement:** `none`, `concept-only`, `texture-base` (human repainted). `final` is not allowed.
- **Status:** `draft`, `approved`, `shipped`, `withdrawn`.

## Register template

Copy the header row and add one row per asset. The first row below is an example to be replaced by AI-302b.

| id | asset and output paths | author | tool and version | source files path | licence | AI involvement and prompt record | human repaint note | approver | date | status |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| A2-0000 (example) | `unity/Assets/AshAndIron/Art/Human/human_footman_atlas.png` (+ mask, meta) | game-coder (Claude) with art direction | Blender 4.5.x LTS (record exact), bake script commit `abc1234`, Python 3.x, Pillow x.y | `art-src/human/footman/footman.blend`, `footman_albedo.png`, `bake_config.json` | Proprietary (Ash & Iron) | none | n/a (hand-painted in-repo) | Art Director, initials | 2026-12-22 | draft |
| A2-0403 | `art/out/ai399/hall/` (Dwarf headquarters, replaces the AI-374 Hall) | game-coder (Claude) | Blender 4.5 LTS, Python 3.9.7, Pillow 11.3.0 | `art/dwarf/hall/`, `art/run399.sh` | Proprietary (Ash & Iron) | none (no generated images; scripted models) | n/a | pending Art Director | 2026-12-23 | draft |
| A2-0404 | `art/out/ai399/undead/{crypt,grave,settlement}/` (roof rework) | game-coder (Claude) | same | `art/undead/{crypt,grave,settlement}/`, `art/undead/common_undead.py`, `art/run399u.sh` | Proprietary (Ash & Iron) | none (no generated images; scripted models) | n/a | pending Art Director | 2026-12-23 | draft |
| A2-0410 | `art/out/ai400c/units/{orc_scout,orc_siege,dw_cannon,dw_pathfinder}/` | game-coder (Claude) | Blender 4.5 LTS, Python 3.9.7, Pillow 11.3.0 | `art/spike302h/units/{orc_scout,orc_siege,dw_cannon,dw_pathfinder,k400c}.py`, `art/spike302h/{d_unit,d_post,draw400c}.py`, `art/run400c.sh` | Proprietary (Ash & Iron) | none (no generated images; scripted models) | n/a | pending Art Director | 2026-12-23 | draft |
| A2-0411 | `art/out/ai400c/units/{hu,orc,dw,el,un}_{transport,warship}/` | game-coder (Claude) | same | `art/spike302h/units/{ship_kit,ship_anim,*_transport,*_warship}.py`, `art/run400c.sh` | Proprietary (Ash & Iron) | none (no generated images; scripted models) | n/a | pending Art Director | 2026-12-23 | draft |
| A2-0412 | `art/out/ai400c/{human,orc,dwarf,elf,undead}/harbor/` | game-coder (Claude) | same | `art/<race>/harbor/`, `art/pipeline/harbor400c.py`, `art/run400c_harbor.sh` | Proprietary (Ash & Iron) | none (no generated images; scripted models) | n/a | pending Art Director | 2026-12-23 | draft |
| A2-0413 | `art/out/ai400e/fx_atlas.png`, `fx_atlas_mask.png`, `fx_atlas.json` (projectiles, hit effects, fire, smoke, dust, carried loads, ability marks) | game-coder (Claude) | Python 3.9.7, Pillow 11.3.0 | `art/effects/paint_fx.py` | Proprietary (Ash & Iron) | none (no generated images; shapes written in our own script) | n/a | pending Art Director | 2026-12-23 | draft |

### Prompt record format (use inside the AI column when AI involvement is not `none`)

```
tool: <name> <exact version or model id>, licence: <url> (copy saved at art-src/licences/<file>)
prompt: "<full text>"
seed/params: <seed>, <size>, <other settings>
output: art-src/concepts/<file>
used as: concept | texture-base
```

## Asset id scheme

`A2-NNNN` sequential, never reused. Unit sprite sets use one id per race and kind; buildings one id per race and building; FX one id per sheet; fonts and sounds also use this register from AI-302k.

## Audit checklist (AI-302k and each card gate)

- Every file under `unity/Assets/AshAndIron/Art/` (wave 2 folders) appears in some row's output paths.
- Every row has an approver and date; every `texture-base` row has the full prompt record and a repaint note.
- Licence copies exist for all non-proprietary rows.
- No franchise or artist names in any prompt record (grep the register).
