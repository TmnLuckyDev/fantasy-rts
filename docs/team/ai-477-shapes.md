# AI-477 Sword, spear and bow by their shape

Branch `c/ai-477-shapes`. No rules, hash or saves; one tap detail changed (below); `?art=classic` unchanged. Not pushed, not released.

## Why they looked alike

At the opening zoom (360x640) one cell is 25 CSS px and a body is about two cells wide. Silhouettes of the 15 basic troops
(`.tmp-lab/ai477/before-sil.png`): the sword was lost in side views (a plain blob), Human and Elf spear heads read as a flag or hammer,
Orc and Dwarf sword and spear were the same bulk (overlap of outlines E view 0.73 and 0.81), and all spears barely cleared the helmets.
Mean overlap of two roles' outlines in one race: about 0.57 before, 0.43 after.

## What the player sees now (all five races)

- Sword: the wide, low one. A broad shield with a pale rim low in front, the blade out to the side.
- Spear: the thin, tall one. A narrow body and an upright shaft about twice a helmet's height, standing over the crowd.
- Bow or thrower: a slim body with a tall bow held out; Orc two spare axes in a V; Dwarf a long gun pointing up and out.
- A soldier with nothing to do turns to the camera after half a second (workers, heroes and ships keep their facing).
- Taps: round a sword, spear or bow soldier the finger-sized area is made from body and shield, not the weapon. A visible pixel still wins,
  except a spear over its owner's head, which now gives way to the soldier it crosses (without this the start view's Footman could not be tapped).
- The hit point bar stays over the head, not at the spear tip; a long weapon is cut off in the small picture of the kind.
- In a crowd the wide sword bodies shrink to 77 percent (others 82, as before).

## Pictures, real phone size (`.tmp-lab/ai477/`, not committed; "before" is the AI-476 build, whose unit art equals this branch's base)

`pair-ho-fight.png`, `pair-ho-idle.png`, `pair-ho-back.png`, `pair-de-fight.png`, `pair-de-idle.png`, `pair-eu-fight.png`; outline
sheets `before-sil.png` and `after-sil.png`.

| Can you tell the three apart? (1 to 10, my judgement) | Before | After |
| --- | --- | --- |
| Human and Orc army standing or marching | 4 | 6 |
| Human against Orc, 20 against 20 | 3 | 4.5 |
| Dwarf, Elf and Undead fights | 3 | 3.5 to 4 |

## Weak points

- The centre of a big fight is still a heap: spears show, a sword or bow in the middle often does not. Dwarf heaps stay one mass.
- Overlap is **not** smaller. In a Python block of 20 (one per cell, no crowd shrink) the visible share of bodies is about the same
  (55 to 64 percent, within 2 points) and fewer bodies are at least half visible (52 to 60, was 60 to 72): shields are wide and thin
  weapons are easily covered. The extra crowd shrink of the sword was not measured in the game.
- Spear shafts are thin brown lines, weak against dark ground and bark.
- Side views still hide the sword blade (the shield carries the role there).

## Checks

- Fixtures, run one by one or in small groups, all green on the final code or one tap/lookup commit earlier: alerts, art (by race, default,
  ships, release), attacked building, builder view, comfort (CLEAR colours), crowd ground, crowded base, fight feedback, fog leak, painted FX,
  goal, hidden buildings and deposits, idle explored, HUD icons and polish, landmarks, melee pileup, menu halls, site dressing, start layout,
  touch flow, walk, wall pieces, fight read, hits, tap area, big fight (`tap_drawn=1`), and the new `troop_shapes=1`. The whole `RunOpeningEconomy` was **not** run (base not yet green).
  Expected pin change: the `AI302B_ATLAS_LOADED` lines of the 15 troops (new atlas size and cell).
- Web build 3 of 3 (final code): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19313922`; wasm SHA-256 `20a31ffd...d45408`, data
  `d62c854d...d56a95`. Never release from an agent worktree build. The pictures are from build 2 (same art and drawing, older tap code). Painted unit PNGs 1.07 to 1.12 MB (+4 percent).
- Bake sources are in the untracked `art/` folder of this worktree (`art/spike302h/units`, copied from `.tmp/ai-400g-render`);
  `.tmp-lab/ai477/bake.sh unit:base:cell` rebakes, output in `art/out/ai477`. Keep the worktree or copy the folder before removing it.

## Not verified

A person watching it move; phone and GPU; attack and death clips frame by frame (the longer spears tilt less in a thrust); finger taps;
`?art=classic` in a browser; CLEAR colours page in a browser (its fixture ran).

## Next action

Run the whole fixture on this branch once the base is green, then game-playtester watches Human against Orc 20 against 20 on a phone.

# AI-484 Orc soldiers clean from the side (2026-12-28)

**Cause.** Not quantising or the mask file. From the side and behind the Orcs showed many small parts of different materials
(hide, leather, olive skin, cloth) crossing each other, little of it cloth after AI-477, and the baker's noise patches and
per-part value jitter broke each part up further. Orc units now bake without that noise, the back, arms and flanks are one
seat colour, and the skin is a purer green. Footman, Pikeman, Sylvan Archer, Thorn Guard and Ghoul got seat-colour backs,
flaps or sleeves. Outlines unchanged.

**Seat share (idle and walk, side / behind), before AI-477 -> now:** Grunt .23/.33 -> .34/.37, Spearman .31/.33 -> .32/.45,
Axe Thrower .24/.27 -> .33/.40, Footman .40/.40 -> .41/.46, Pikeman .42/.54 -> .42/.55, Sylvan Archer .18/.25 -> .31/.36,
Thorn Guard .27/.27 -> .36/.47, Ghoul .22/.32 -> .27/.41. Front: Footman .48 -> .39 and Axe Thrower .25 -> .23, the rest as before or more.

**Pictures (`.tmp-lab/ai477/`, not committed):** `sheet484.png` (sprites, walk and attack; top before, bottom after),
`pair484.png` (Human against Orc at 360x640). My score for the Orcs' cleanness: single sprite 3 -> 6 of 10, in a packed fight
3 -> 4. In a heap, green heads and hands of neighbours still sit on top of red backs and read as speckle.

**Checks.** TapArea, TouchFlow, BigFight, TroopShapes, ArtByRace, ArtRelease, FightRead OK. Atlas and mask PNGs of the eight
units 598 -> 645 KB (+8%). Web build 19,343,965 bytes, data SHA-256 c5de02d3...294b9ce. Not run: whole fixture, real phone.
