# AI-506 Human, Dwarf and Undead buildings by their outline

Branch `c/ai-506-outlines-2`, from `int/batch5`. Art only: no rules, code, saves, scales, footprints or meta files. 2026-12-29.

## What the player sees

| Building | New outline |
| --- | --- |
| Human barracks | two crenellated towers with a low gate hall between them |
| Human stables | round arched barn and a whole saddled horse standing beside it |
| Dwarf range | one great cannon on a wheel, small shed behind |
| Dwarf smithy | a great anvil on a low furnace block, hammer beside it |
| Undead range | a great drawn bone bow with an arrow, small shed beside it |
| Undead smithy | a round cauldron on legs, small shed with a crooked chimney |
| Undead farm | a graveyard: one large round-headed gravestone, two small ones, a bare tree |
| Orc range | same shape; the pale floor slab is now dark |

Construction, damage and rubble states rebaked too. Halls unchanged.

## Sources and pictures (untracked, only copies, in `.tmp/ai-424`)

- Sources: `art/ai506/art/<race>/<name>/build_<name>.py`, `sh art/ai506/run.sh <race> <name> [idle]`, output `art/ai506/out`. Before the edits all eight reproduced the game's idle alpha exactly (0 differing pixels). The Human barracks source came from `.tmp/ai-312/art` (`build_barracks2.py`).
- Sheets in `.tmp-lab/ai506/`: `before-col.png`, `before-sil.png`, `after-col.png`, `after-sil.png`, `after-states.png`. They are composed from the atlases in Python at game scale, not captured.

## Size

Art PNGs of the eight: 281,033 to 228,749 bytes. Raw texture memory: -1.7 MB over all races. Web download not measured.

Team cloth left on badly damaged buildings: 59 % to 99 % (limit 30 %).

## Checks

- One run of `VerifySiteDressing`, `VerifyArtByRace`, `VerifyTapArea`, `VerifyArtRelease`, `VerifyArtDefault` and, after `FirstMatchAtlasArt.Force(true)`, `VerifyStartLayout`: `ONE_TEST_OK site_dressing=1 damaged_cloth=1 art_by_race=1 tap_area=1 art_release=1 art_default=1 start_layout=1`, exit 0. The whole fixture was not run; pins not compared.
- Development web build (`ASH_DEV_BUILD=1`, `AI018_WEBGL_BUILD_SUCCEEDED bytes=70701125`), 360x640 at device scale 2, headless Chromium, served on port 4292 (4291 was taken by another server). Seen: the showcase base of all five races, the build lists, and placement silhouettes (Barracks, Rune Forge, Bone Arsenal, Hunting Grounds, Blade Circle). Pictures in `.tmp-lab/ai506/shots/` (`bases.png`, `lists.png`, `ghosts.png`, `human-*.png`); script `.tmp-lab/ai506/cap.mjs`.

## Weak

- The Human barracks list icon (two crenellated towers) is close in kind to the Human Wall icon; in the field they differ clearly by size.
- Human hall and smithy, Dwarf foundry and Undead Fleshworks are still blocks with a roof or clutter. The Dwarf barracks and Deep Mine icons are both small orange-and-grey blocks.
- The Undead cauldron and its shed partly merge in the black outline.
- The build hint banner covers the top of the placement silhouette (existing behaviour, not changed).

## Not verified

No phone, no Android, no release build. The showcase does not show the Human Stables or other buildings under construction in the game; those states were checked on the composed sheet only.

## Next action

The coordinator merges `c/ai-506-outlines-2` into the joined version and runs the whole fixture there.
