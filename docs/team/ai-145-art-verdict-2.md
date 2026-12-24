# AI-145 art verdict, second look (2026-12-24)

**Verdict: PASS** for a skirmish a player can read on a phone. It is a pass in an emulated browser only; no real phone was used. The items below are polish, not blockers.

## Build and capture setup

- Build: `.tmp/ai-270/unity/Builds/Web` (main 4280727f; wasm sha256 starts 9b8ccef1f2a49513), served unchanged on 127.0.0.1:4281. Server stopped (PID 20900). Live Render site not compared.
- Headless Chromium (software GL), touch, DPR 2, 412x915 and 360x640. No Unity run, no game file changed.
- Same method as the first look: staged test saves, RESUME, normal touch input. Unit placement and mixes are staged.
- Pictures are in `.tmp/ai-145-look2/`. `s-*.png` are comparison or contact sheets; BEFORE means the first look.

## Findings 1-8

| # | Finding | Status | Picture | Note |
|---|---|---|---|---|
| 1 | Friend and foe in a fight | **Partly** | `s-fight-human.png`, `s-gray.png`, `s-360-actual-size.png` | Enemy bars are now red with diamond ends and there are far fewer numbers. Readable in colour. In a dense pile the bodies still merge in grayscale, and the diamonds are tiny. There are no ground marks. |
| 2 | Move order gives no answer | **Closed** | `s-order-a.png`, `human-360-order.png` | A ring with three arrowheads sits centred on the tapped spot at both sizes. |
| 3 | Damaged halls lose identity | **Closed** | `s-halls.png`, `s-burn-full.png` | Elf tree and teal, Undead arch and violet, and the Orc standard are back. |
| 4 | Construction sites read as rubble | **Partly** | `s-cons.png`, `s-cons-races.png` | Team pennant rope and a faint final shape show whose and what, for all five races. The progress bar is unchanged: thin, tan and detached. |
| 5 | Dwarf soldiers and workers by role | **Closed** | `s-dwarf-army.png`, `s-dwarf-workers.png`, `s-undead-workers.png` | Iron-grey soldiers separate from each other and the ground. Workers carry small tools. |
| 6 | Projectiles too small | **Partly** | `s-volley.png` (first look: `../ai-145-shots/art/s-volley.png`) | Arrows, axes, slugs and leaf arrows are easy to follow, with trails. Siege stones and impacts are still weak, and Undead shots are the faintest. |
| 7 | Minimap deposits louder than armies | **Partly** | `map-412.png`, `s-minimap.png` | Markers are fixed (dim diamonds, squares, dots). The unreadable second minimap in the bottom bar is still there. |
| 8 | HUD: group slots, top crowding, cut text | **Open** | `human-412-fight-0.png`, `s-360-base.png` | Empty slots and cut text are unchanged. Correction to the first look: the goal banner does fade after a few seconds, and it did in that build too. |

## Remaining problems, most important first

1. **Ownership inside a melee (M).** Target: while fighting, each enemy stands on a broken "iron collar" ring (four notched segments, ember red, dark rim); own units keep a clean bar, about 5 px high. Check the crowded frame in grayscale.
2. **The minimap covers the fight (S).** The panel is about 87x87 px at 360 and 99x99 px at 412, more than half of it empty bands. In the staged fights it hides soldiers. Target: crop the frame to the map's own shape (about 2.3:1) with a thin gold rim, and remove the bottom-bar copy.
3. **A mixed army is cut off at 360x640 (S).** `s-360-base.png`: 8 Dwarf units show as four names, overflowing the box, with "8 selected" and the hint gone. Target: a row of small framed portraits with counts, the total beside it, and a "+N" tile for the rest.
4. **Empty group slots do not look like buttons (S).** Target: dark riveted tiles with a thin bronze frame, the number large and a small "+" below it; a short "hold to save" the first time an army is selected.
5. **Heavy hits land without weight (M).** Target: siege stone about 14 px with a ground shadow and a two-frame dust ring; Undead shots as pale bone shards with a brighter violet tail; the construction progress bar can ride along as a small extra (5 px, team colour, dark frame, fixed to the pennant rope).

A tap on blocked ground is answered only by the top text line, with no mark on the field (`s-order-blocked.png`). A short ember cross at the finger would be a small add-on to item 1 or 4.

## Not verified

- A real phone: sunlight, finger over the marker, safe areas, frame rate, memory.
- Order response time. The marker appeared about 0.5 to 1.3 s after the touch in screencast frames under software GL; this may be capture lag. Check it on a phone.
- Tower shots (none could be picked out in the sampled area), cannon impacts in real time, attack and attack-move markers.
- Animation quality, audio, hero abilities, ships and water, walls north-south, settlements completed, victory and defeat screens, online seat colours.
- Colour-blind vision beyond the grayscale check.
- The full AI-145 journey run and the gameplay-expert verdict.

## Exact next action

Card items 2, 3 and 4 as one small HUD card, then recapture `human-360-fight` and `dwarf-360-army` on that build.
