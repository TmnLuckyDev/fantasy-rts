# AI-498 A better first look

Branch `c/ai-498-first-look`, base int/batch4 (53ad4210). Interface and camera only: no rules, state hash, save or online code.

## Changes

1. Lobby title at 412x915 with the PRACTICE row: when full cards left no room, the gaps close (10 to 6, padding 16 to 12) and each card gives up the second name line it kept free; the blurb now follows the name. 320x568 and 360x640 (compact cards) are not touched.
2. How to play: "Start:" removed, the four steps are one list with the Workers, Build, Recruit and Attack button pictures. No farm hint.
3. Practice end card: says what was learned and "Next: your first match, on Easy." above PLAY EASY.
4. First view: the Hall, own units and start mine and quarry are placed in the middle of the free part. At the top edge of a map the camera may now pass the edge by 30 % of the free height (also when panning); at the bottom it already could. Reads only own units, start sites and the explored grid.
5. Hidden units: outline only (dark rim, seat colour line, dark inner line, 12 % tint) instead of the 65 % shaded fill. Visibility, taps, roof fade, the builder lift (AI-410) and seat colours are unchanged. AI-494 changes unit materials and renderer RGB; the outline uses only alpha, so the two do not collide.

Not changed: the zoom. It is already the closest, so the amount of fog on a 412x915 screen stays; only its placement changes.

## Evidence

Layer: Unity Web in headless Chromium (d3d11), Windows, touch emulation, DPR 2. Not phone evidence. Before: frozen `.tmp/cand-joined2` (main 9a93c1b1, wasm SHA-256 `455f6a26…`), port 4331. After: this branch (Web build of c72be437).

Pictures in `c:/projects/Ash and Iron/.tmp/ai-498-pics/` (not in git):

- Lobby and how-to: `before-menu-*`, `final-menu-*`, `before-howto-*`, `after-howto-*` (320, 360, 412).
- First view, Ashford, five races: `before-sheet-*`, `after-sheet-*`. Nearly unchanged there.
- First view, Pinewatch corner, Undead: `pine-320.png`, `pine-360.png`, `pine-412.png` (before left, after right). The town moves to the middle.
- Worker behind the hall: `bef-strip.png` (pale blue patch), `fin-strip.png` (412), `fin320-strip.png` (final outline).

Fixture methods run alone with quick.sh, all passing: `VerifyStartView` (six maps, five races, both seats, three sizes; the town is within 0.3 of half the free part from its middle; log `unity/Logs/start_view.txt`), `VerifyHudDefects`, `VerifyMapMessages`, `VerifyQuickWins`, `VerifySmallScreens`, `VerifyHudPolish`, `VerifyComfort`.

## Not verified

- Real phone.
- The last change to the race card (title room 56 to 40, blurb moved up) was seen in the 412x915 picture, but `VerifyComfort`, `VerifyHudDefects` and `VerifySmallScreens` were last run before it; my rerun was still queued behind the full gate and was stopped. The full fixture runs them.
- The practice end card was not seen on screen (it needs a whole practice match); only compiled.
- Online match: the start view code reads the same local state, but no two-client run.
- Seat 1 corner (top right) is checked by the fixture only, not in a picture.
- Hammering worker behind a building, and hidden enemies, not staged; neither code path changed.
- Full fixture and pins (coordinator).

## Weak

- In a corner of a map a dark strip (off the map) now shows under the town until the first pan or selection covers it.
- At the top edge of a map the camera can now be panned up to 30 % of the free height past the map.
- The amount of fog is the same; only its place changed.
- Soldiers half covered by forest look hollower than before, because the covered part is outline only.

## Next action

Coordinator: merge `c/ai-498-first-look` into the joined version and run the whole fixture.
