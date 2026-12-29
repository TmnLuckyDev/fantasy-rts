# AI-513 Big fights and corners read clearly

Branch `c/ai-513-clear-fights` (base int/batch6). Drawing only: no rule, save, checksum, HUD, result page or building art change.

## Changes

- **Trails.** A melee trail now wears the striker's seat colour, lifted or lowered to the same lightness for every seat, with a wider body and a
  stronger dark rim; it no longer shrinks in a big fight. The limits are unchanged (10, 6 in a big fight). The blows of one tick are now chosen
  after all are known: the side with fewer trails goes next, a hero first, then the nearest to the screen's middle. Before, the unit list order
  decided, so the player's side could take every slot (`FirstMatchCombatFx.Fall.cs`).
- **Dark strip.** Cause: the camera may pass the map edge (AI-498 top slack; at the bottom the tall panel is the limit while a fresh panel is
  shorter), and nothing was drawn there but the clear colour. The ground and fog planes now reach 14 cells further on all four sides, mirrored
  from inside the map (`FirstMatchApron.cs`), the ground past the edge at 66 % light. The ground's fade to the backdrop colour and the darker
  mist rim at the edge are gone. The ground uses `Sprites/Default` for the shade. Mirrored fog shows nothing the map itself does not show.

## Checks

- `quick.sh ai-410`: `ONE_TEST_OK clear_fights=1 swing_fall=1 big_fight=1 tap_drawn=1 crowd_wash=1 soft_fog=1 fog_leak=1 ground_detail=1
  ground_ahead=1 art_default=1 start_view=1`. Whole fixture and pins not run.
- Development Web build of `0a89f1da`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=70827051`.
- Cost, staged 20 against 20, stepped clock, WebGL draw calls counted in the browser, two runs per size:

  | | draw calls per frame (mean) | indices per frame |
  |---|---|---|
  | before 360x640 | 247.2, 249.5 | 4927, 4981 |
  | after 360x640 | 247.3, 248.9 | 5227, 5234 |
  | before 412x915 | 247.6, 247.9 | 4959, 4959 |
  | after 412x915 | 246.2, 246.6 | 5206, 5226 |

  Draw calls are not higher. About 270 more indices per frame (the two larger meshes). No object or renderer was added and the trail limits are
  the same; objects were not counted separately. Frame time was not measured.
- "Before" is the release build `.tmp/cand-batch5c` (main); it lacks AI-503, 509 and 510, which do not draw fights or ground.

## Pictures (not in git)

`c:/projects/Ash and Iron/.tmp/ai-513-shots/`: `pair-ho-360.png`, `pair-ho-412.png`, `pair-hh-360.png`, `pair-hh-412.png` (before left, after
right); `pair-corner-bl-*.png`, `pair-corner-tr-*.png` (First Land, both corners); `corner-ash*-after.png` (Ashford Classic, both corners).

## Not verified

- A phone, or a person watching a fight move. The pictures are single stepped moments.
- Pinewatch, Ironbreak, Twinmere, Ashford Expanded and `?art=classic` corners (same code path). Online view. Android.

## Weak

- Trails are easier to see and to tell apart, but a 20 against 20 heap is still crowded; a blue trail over blue soldiers is the weakest case.
- Past the edge the land is a mirror image: a rock rim shows as a doubled ridge or a flat grey slab, and could look like ground to walk on.
  Forest trees stop at the edge and grass continues.

## Next action

Coordinator: merge the branch, run the whole fixture and pins, and let the user look at one corner and one fight on a phone.
