# AI-440: damaged halls and building sites keep their colours

Branches: import `c/ai-440-import` (worktree `.tmp/ai-400f`, from `3c56df7a`, ai-004 merged through AI-439), render `c/ai-440-render` (worktree `.tmp/ai-400e`, holds `art/`; never merge it into the game). From AI-145 art verdict findings 3 and 4.

## What the player sees

- A building below 35 % HP keeps torn, scorched team cloth and what names its race: the Elf hall keeps its tree (fewer leaves, bare boughs) and cloth, the Undead hall its bone arch (two ribs snapped), the Orc hall its horned standard with a torn flag.
- A construction site stands inside a timber scaffold with a flag and a rope of pennons in the seat colour. The finished building shows faintly behind it from the start; from the second stage its lower part (42 %, then 68 %) stands solid. The scaffold rises 40 %, 68 %, 100 % of the finished height. The progress bar sits on the faint outline and, in the last stage, on the scaffold top.
- A wall line shows the faint shape on every segment and a small flag only on the segment being worked.
- `?art=classic` is unchanged.

## Damaged buildings that lost their race or colour (team-mask pixels of d2 against idle)

| atlas | before | cause | now |
| --- | --- | --- | --- |
| all 7 Elf and 7 Undead buildings in d2 (hall, unit and research buildings, tower; not harbour, settlement, wall) | 0 % | `if not burnt:` removed cloth, tree crown, rib cage | at least 57 % |
| Dwarf barracks, foundry, mine | 29, 25, 14 % | same | 38 % or more |
| Orc hall | 81 % but the standard was gone | `cap=False` in d2 | standard back |

Kept as they were (they already read): Human buildings, the other Orc buildings, the Dwarf hall (44 %), bastion (52 %), all harbours, settlements and walls. The new fixture key `damaged_cloth` asks every non-wall building atlas for at least 30 %.

## How

- Damaged states: `art/*/common_orc.py` has a `TORN` switch set by `idle()` of a damaged building; flaps, pennants, standards and banners are drawn short, ragged and scorched instead of being left out. Only the `d2` frame was replaced (`art/pipeline/splice_clip.py`); every other frame keeps its pixels, and cell, pivot and shadow are unchanged. The new idle render of all 18 buildings matched the game's idle alpha (0 differing pixels). The Undead crypt and graveyard scripts and configs came from AI-399 (`2e19fe44`), because the render branch base predates it.
- Sites: no per-building art. `FirstMatchSiteDressing.cs` draws the finished atlas picture faintly and, cut at the stage height, solid, plus one kit for all races and footprints (`sitekit_atlas`, 512x204: post, beam, flag, pennon rope; `art/site/build_sitekit.py`). Post and beam are stretched to the building. The old `c2`/`c3` frames are no longer seen (they stay in the atlases).
- Reproduce on the render branch: `sh art/run440.sh "<import worktree>/unity/Assets/AshAndIron/Art/Wave2"`.

## Size

- PNG sources: +97 KB. Downloaded build: see Evidence.
- Texture memory: +2.1 MB over all atlases of the five races (taller atlases for the new d2 frames plus 0.5 MB site kit). A match loads only its two races, so about 1 MB of it.

## Evidence

- Full fixture `FirstMatchFixtureVerifier.RunOpeningEconomy` on the merged tree (`unity/Logs/ai440-fix6.log`): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `site_dressing=1 damaged_cloth=1`.
- Pins: 790 lines, 2 differ from `.tmp/pins-current.txt` (the AI-439 baseline), both in the `AI302B_ATLAS_LOADED` group because the atlas grew with the new d2 frame: `elf_hall` 640x684 to 640x772, `undead_hall` 640x676 to 640x756.
- Web build (release, same tree except the fixture call order, which is editor code): `AI018_WEBGL_BUILD_SUCCEEDED bytes=22442505`. `Web.data.unityweb` 13,733,870 bytes against 13,620,568 in `.tmp/gate-build` (main `0bb89a5e`): **+113,302 bytes**; `Web.wasm.unityweb` +7,097 bytes (includes AI-439 code). Under the 1.0 MB limit.
- Screens, 412x915 DPR 2, headless Chromium with touch, staged saves, port 4282, all five races, second seat included: `.tmp/ai-440-shots/s-halls.png`, `s-cons.png`, their `-gray.png`, and `art/{before,after}-<race>-{halls,cons}[-far].png`. Atlas-level before and after of all damaged states: `.tmp/ai-400e/.tmp-440/dmg-halls.png`, `dmg-rest.png`, `dmg-crypt.png` (made before the atelier and sanctum loom fix).

## Not verified and weak

- No phone test; software rendering only. Scenes are staged, not built in play; the collapse of a site, harbour sites (wet and dry), online seats and save and resume of a site were not watched.
- The faint finished building is the only hint of the upper shape. It is soft on dark grass, reads much like the placement silhouette, and in grayscale the flag and pennons read by shape only (ownership in grayscale still comes from the AI-439 enemy bar).
- In the first two stages the progress bar sits above the faint outline, a little apart from the solid part.
- The cut walls have a straight top edge under the deck beam; a few buildings (Elf tree, graveyard) show floating cloth parts at the cut.
- The flag can cover part of a low building, and large ghosts cover what stands north of a site (mine, rocks, other buildings).
- Human building scripts are not on the render branch; Human art was not rebaked (its damaged states kept colour).

## Checkpoint 2026-12-24

Status: ready for review and merge. Exact next action: the coordinator merges `c/ai-440-import` into `ai-004-first-unity-match`, runs the merged-tree fixture if the base moved past `761d4fa6`, and takes the two atlas-size pin lines as the new baseline.
