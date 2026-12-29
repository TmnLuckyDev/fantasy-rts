# AI-512 The last block-shaped buildings get their own outline

Branch `c/ai-512-outlines-3`, from `int/batch6` (a2712137). Art only: no rules, code, saves, scales, footprints or meta files. 2026-12-29.

## What the player sees

| Building | New outline |
| --- | --- |
| Human Town Hall | a castle: a great keep with a tall pointed roof and flag, two smaller spires, a gate between |
| Human Blacksmith | a great water wheel beside the forge house and a tall chimney |
| Human Barracks | as before, plus a great upright sword between the towers |
| Dwarf Foundry | a gantry with one huge crucible, a domed kiln beside it |
| Dwarf Deep Mine | a great winding wheel on a tall headframe (broken when badly damaged) |
| Undead Fleshworks | a giant cleaver over a chopping block, a hook gallows at the side |
| Elf hall | one great pointed leaf over a low ivory hall, two curved lantern stems |

All states rebaked. The Elf hall has no tree, moon or ancient shape. The Orc, Dwarf and Undead halls are unchanged.

## Sources and pictures (untracked, only copies, in `.tmp/ai-424`)

- `art/ai512/art/<race>/<name>/build_<name>.py`; `sh art/ai512/run.sh <race> <name> [idle]`. Before the edits the idle frames matched the game's alpha (0 differing pixels; Human smithy 1). The barracks source is AI-506's.
- `.tmp-lab/ai512/`: `before-col.png`, `before-sil.png`, `after-col.png`, `after-sil.png`, `after-states.png` (composed from the atlases at game scale); `shots/bases.png`, `shots/fars.png`, `shots/lists.png` (captured in the game).

## Size

Art PNGs of the seven: 281,335 to 240,867 bytes. Raw texture memory: -0.26 MB over all races (the Human smithy atlas grew, 328 to 444 px high). Team cloth left on badly damaged buildings: 48 % to 84 % (limit 30 %).

## Checks

- One run of `VerifySiteDressing`, `VerifyArtByRace`, `VerifyTapArea`, `VerifyArtRelease`, `VerifyArtDefault` and, after `FirstMatchAtlasArt.Force(true)`, `VerifyStartLayout`: `ONE_TEST_OK site_dressing=1 damaged_cloth=1 art_by_race=1 tap_area=1 art_release=1 art_default=1 start_layout=1`, exit 0.
- Development web build: `AI018_WEBGL_BUILD_SUCCEEDED bytes=70744693`. At 360x640 (scale 2, headless Chromium, port 4292): all five showcase bases, normal and zoomed out, and all five build lists.
- The first Unity run failed to compile: the generated Quantum file in this worktree was older than `int/batch6` (`WKeep`). `Quantum.CodeGen.Core.cs` was copied from `.tmp/ai-419`, whose `.qtn` files are identical. It is not in git.

## Weak

- The sword is thin in the Human Barracks list icon (about 25 px); the two tall towers still carry most of the difference from the Wall.
- The Elf hall's lantern stems are fine detail and get lost behind units; the leaf does the work.
- The Fleshworks has more small parts than the other new shapes; zoomed far out it is mainly the cleaver blade.
- The Human smithy wheel is taller and wider than the old house.

## Not verified

The whole fixture and pins; release build; Android; phone; placement silhouettes of these seven; construction and damage states in the running game (composed sheet only). The lobby race cards on this build show a unit, not the hall (checked at 360x640); any other menu hall picture was not looked at.

## Next action

The coordinator merges `c/ai-512-outlines-3` into the joined version, runs the whole fixture there.
