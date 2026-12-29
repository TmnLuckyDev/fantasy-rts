# AI-498 A better first look

Branch `c/ai-498-first-look`, base int/batch4 (53ad4210). Interface and camera only: no rules, state hash, save or online code.

## Changes

1. Lobby title at 412x915 with the PRACTICE row: when full cards left no room, the gaps close (10 to 6, padding 16 to 12) and each card gives up the second name line it kept free; the blurb now follows the name. 320x568 and 360x640 (compact cards) are not touched.
2. How to play: "Start:" removed, the four steps are one list with the Workers, Build, Recruit and Attack button pictures. No farm hint.
3. Practice end card: says what was learned and "Next: your first match, on Easy." above PLAY EASY.
4. First view: the Hall, own units and start mine and quarry are placed in the middle of the free part. At the top edge of a map the camera may now pass the edge by 30 % of the free height (also when panning); at the bottom it already could. Reads only own units, start sites and the explored grid.
5. Hidden units: outline only (dark rim, seat colour line, dark inner line, 12 % tint) instead of the 65 % shaded fill. Visibility, taps, roof fade, the builder lift (AI-410) and seat colours are unchanged. AI-494 changes unit materials and renderer RGB; the outline uses only alpha, so the two do not collide.

Not changed: the zoom. It is already the closest, so the amount of fog on a 412x915 screen stays; only its placement changes.
