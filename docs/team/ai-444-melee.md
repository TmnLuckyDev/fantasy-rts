# AI-444: melee ownership and heavy hits

## Checkpoint 2026-12-24 (Game Coder)

Status: done on `c/ai-444-melee`, not merged, not pushed. Effects art source is on `c/ai-444-render`. Presentation only: no Quantum, rule or save change. Painted art only; `?art=classic` is unchanged.

### What the player sees
- An enemy unit that is striking or being struck stands on a broken ring: four ember-red arcs with a dark rim, gaps on the diagonals. It stays for 2 s after the last blow and does not blink. Own units never have it, and neither does a unit outside combat or out of sight.
- Own painted health bars are about 5 CSS px at 412x915 closest zoom (the default). Enemy bars keep their old height and diamonds. Bars still show only on damaged units.
- A construction bar is about 5 px, in the owner's seat colour, hanging under the site's rope. A builder beside or in front of the site pushes it below the builder's feet. Wall segments have no rope and keep the bar above.
- Siege rocks and bone skulls are 1.2x; a lobbed stone has a ground shadow; a siege shot raises a two-step dust ring where it lands (one still ring with reduced motion).
- Undead bone arrows are pale shards with a bright violet tail; the skull shots have violet tails too (they were green-cored).

### The ring: choice
The quieter first size (1.1 u wide) was tried and hidden behind the soldiers. It is now 1.36 x 0.92 u, about as wide as the selection ring, still under all units.

### Evidence
- Fixtures (`unity/Logs/ai444-fix5.log`): exit 0, marker with new keys `foe_collar=1 site_rope_bar=1 heavy_hits=1`. Pins: 790 lines, no difference from `.tmp/pins-current.txt`. Run before the last ring size/colour constant change.
- Cost, 50 v 50 in the editor (not a phone): 1.654 ms per frame with the ring off, 1.739 ms with 25 rings (+0.085 ms). Effects probe (40 v 40) 175 to 176 us per tick.
- Web build (`unity/Logs/ai444-web2.log`): `AI018_WEBGL_BUILD_SUCCEEDED bytes=22412905`.
- Pictures (not committed): `.tmp/ai-444-shots/` (`s-fight-412-col.png`, `s-fight-412-gray.png`, `s-fight-360-col.png`, `s-fight-360-gray.png`, `s-360-undead-dwarf.png`, `s-cons.png`, `s-volley.png`). Before pictures are the AI-145 second-look ones. Headless Chromium, software GL, touch, DPR 2, staged saves; no page errors.

### Changed existing fixtures
- `friend_foe_bars`: the old "painted bar 4 to 5 px" used 35.7 px per unit; now own 4.5 to 5.5 px and enemy 3 to 4 px at the real 29.5.
- `builder_visible`: construction bar thickness bound 8-12 to 10-14 DPR 2 px at the fixture's zoom.

### Weak
- In a dense pile the ring is mostly covered by the units in front; only some arcs show. Grayscale reading rests on the arc shape and the dark rim, and is modest at 360x640.
- On a worked site with a builder in front, the bar sits a little below the rope, not on it.
- The volley was captured at the opening size of the first build; the art is the same in the final build. The dust ring is small and brief and was not isolated in a still.
- `builder_visible` "a nearer building covers the worker" (elf) failed once at 0.66 and passed on the next run with the same code; it looks frame-time dependent.
- Four extra fixture runs (the construction bar against `builder_visible`) and one extra Web build (ring too hidden), over the budget.

### Not verified
- No phone, emulator or real GPU; no live online match (the ring and bars rely on team 0 being the local seat).
- `?art=classic` and reduced motion only through code and fixtures, not pictures.
- A hammering worker in front of a site in a real match (the capture scene has idle workers).
- The Dwarf siege cannon and Elf ballista keep their old shot size.

### Next action
game-art-director: recapture a human, undead and dwarf melee on a phone-sized screen from this branch and judge finding 1 and 5.
