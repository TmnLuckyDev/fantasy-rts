# AI-476 Hits you can feel

Branch `c/ai-476-hits` from `ed8b69c7`. Drawing only: no rules, hit timing, damage, saves or tap rules. Painted art only;
`?art=classic` takes none of the new paths. Not pushed, not released.

## Why nobody saw it

Measured at 360x640, opening zoom (one cell = 25 CSS px, a body about 30 to 45 px).

- A strike moved 0.42 cells (10 px) and was at full reach for 0.07 s.
- Two fighters strike on the same tick. The knock back (0.2 cells) ran at the same instant as the step forward and cancelled half of it:
  about 5 px of net movement.
- Fighting pairs are drawn about one cell apart, so bodies overlap and a small step happens inside the other body.
- The flash washed the whole body pale, seat colour and dark outline included.
- A hero skill was a thin dashed ring with no name.

## What the player sees now

| Part | Now |
| --- | --- |
| Melee strike | Draws back 0.22 cells and leans away before a blow at the same foe, steps up to 0.46 cells into it leaning 16 degrees (about 17 px in all, was 10) |
| Struck body | Thrown back 0.3 cells and tipped, after its own blow when the two trade, so they no longer cancel |
| Bow and thrower | Kicks back 0.26 cells (was 0.12) and leans back |
| Flash | Seat-coloured parts keep their colour; 36 percent towards white, 25 in a crowd (was 35 everywhere) |
| Fall | Thrown 0.55 cells off the blow with a small hop, seen over the living for 0.4 s, then fades as before |
| Hero skill | A large sign on the ground and one rising over the hero, shaped by kind (burst, shields, swirl, arrows, petals) in the ring's colour, and the skill's name under the fighters (gold own, red enemy) |

Crowd rule: all movement shrinks to half as a unit's density goes to 1; in a crowd the fall has no hop and stays under the living, and the
ground sign is smaller and fainter. Machines and ships do not lean. `FirstMatchCombatFx.ReducedMotion` switches the draw back, step,
lean, knock back, slide and the sign's growth off; the flash and the sign stay.

## Honest judgement

| | Before | After | Note |
| --- | --- | --- | --- |
| Duel | 4 | 5.5 | Bodies part, lunge and come apart again; visible in stills, not yet watched in motion by a person |
| 20 against 20 | 3 | 3 | No visible difference; calm, not better |
| Hero skill | 3 | 6 | The clearest gain |
| Fall | 4 | 4.5 | The slide is small and the killer often steps over the body |
| Combat effects, overall | 4 | about 5 | |
| Fun | 4 | 4 | Not shown to change |

## Checks

- `RunOpeningEconomy` on `fd5ddd3d`: `AI004_OPENING_FIXTURES_SUCCEEDED` with `hits=1`; pins 1046 of 1046, none changed. After that only the
  flash strength constants changed (`.48/.28` to `.36/.25`); `VerifyHits` run again alone. `uncalled.py`: only
  `VerifyAi095UnknownKindFallback`, not from this card.
- Web build 2 of 2 (of `fd5ddd3d`): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19219682`; `Web.wasm.unityweb` SHA-256
  `1ae3b7fcf2a548b4c380694c9e7453be78098b9a08fece294d6be85a2ccd0eca`, `Web.data.unityweb`
  `940bcd55988a6673f749aaeef8500650aaa3ec51b48d07865118860e0a11fed6`. Never release from an agent worktree build.
- Frame cost (`RunFightCost`, two alternated pairs, other Unity work on the machine), medians of four runs, before / after:
  40 units 2.50 / 2.72 ms, 100 units 5.26 / 5.55 ms. Runs of one side differ by up to 2 ms, so a cost of about 0.3 ms is neither shown
  nor ruled out. No per-frame allocation was added by reading (sprites made once, materials once per atlas and seat).

## Pictures

`.tmp/ai-400f/.tmp-lab/ai476/` (not committed), real Web builds in headless Chromium with the page clock stepped 50 ms at a time:
`sheet-strike-hit.png`, `sheet-fall.png`, `sheet-skill.png`, `sheet-20v20.png`; all frames in `shots/before`, `shots/after`
(`shoot.mjs`, `run.sh`, `compose.py`). "Before" is the frozen main build `cand-m469`. The after pictures show the stronger flash (.48), so
the final flash is less pale than pictured.

## Not verified

A person watching it move; phone and GPU; the final flash strength in a picture; reduced motion and `?art=classic` in a browser (fixture and
code only); skills other than War Cry and Windstride in pictures (Arrow Storm, shields, raise, heal, chill and the rest); Dwarf; online
view; the farther zoom levels; finger taps on a leaning body (the tap rect follows the drawn sprite as before).

## Weak points

- A big fight looks the same as before.
- Overlap at the moment of contact remains: a Grunt still covers a Footman.
- A flashing Undead or Orc body is still pale.
- The Windstride swirl is bright and large.
- The draw back assumes the next blow goes at the same foe; if the unit stops fighting while that foe lives, it draws back once and eases home.
- Seen in passing, also in "before": a purple checkered square with a question mark in the Elf against Undead 20 against 20.

## Next action

game-playtester watches a duel, a 20 against 20 and both hero skills in motion on a phone (build this branch from the release worktree, or
serve `.tmp/ai-400f/unity/Builds/Web` locally) and says whether the strikes read and whether the flash and the swirl are calm enough.
