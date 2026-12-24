# AI-145 art verdict (2026-12-24)

**Verdict: NOT YET.**

## Build and capture setup

- Build: `.tmp/gate-build` (main 0bb89a5e; wasm sha256 starts 90e608e44e262ec9), served on 127.0.0.1:4264. Server and browsers stopped afterwards.
- Chromium (software GL), touch, DPR 2, 412x915 and 360x640. No Unity run, no code or art change.
- Scenes for all five races were staged by writing a test save into the browser's own storage and pressing RESUME. Pairs: Human-Orc, Orc-Dwarf, Dwarf-Elf, Elf-Undead, Undead-Human. Unit placement and mixes are staged, not earned in play. Selection, orders, groups, build list, placement ghost, map and recruit panel used normal touch input. The match starts were not saved from a full played match.
- All paths below are in `.tmp/ai-145-shots/art/`. Positions are CSS px on the 412x915 view (PNG files are 2x, so double them). `s-*.png` are contact sheets.

## Findings, ranked by effect on the player

### 1. A fight does not tell friend from foe at a glance (M)
- Where: `human-412-fight-0.png` and `undead-412-fight-0.png`, x180-412 y250-520; grayscale check `s-gray.png`.
- Wrong: ownership is hue only. In grayscale the two armies are one pile. Health bars are the same green/yellow/red for both sides and only about 20x3 px. Damage numbers (up to 10 at once) are larger and brighter than the soldiers. Undead violet against Human blue is a weak pair.
- Target: a thin ground disc under every unit in a fight (own: smooth ring; enemy: notched diamond in warm red-orange with a dark rim), enemy bars in a different frame shape, bars about 4 px high. Show damage numbers only for the selected group's targets, or merge them per target, at most about 4 on screen.

### 2. A move order gives almost no answer (S)
- Where: `order-tap-300-430-07.png` (finger at 300,430; the only visible mark is a 9x9 px sliver at 248-256, 423-431, at the Hall's edge); `ui-human-412-cast07.png` (finger at 231,325; sliver at 161-168, 314-322).
- Wrong: one arm of a small yellow chevron shows, 50-65 px left of the finger, apparently the rest is under a building (the marker is drawn behind sprites). No ripple ring was visible in any frame for 1.2 s. In PvP the player cannot confirm where the army was sent; only the top text line does.
- Target: a marker centred on the tapped spot and drawn above buildings and units: three forged-iron arrowheads closing inward over a 36 px ground ring, about 0.8 s, parchment-gold for move and ember-red for attack.
- Check first whether the offset is a placement bug.

### 3. Damaged halls lose their team colour and race signature (M)
- Where: `s-halls.png` (top: healthy, bottom: under 20 percent; crop of `<race>-412-burn.png` x120-265 y330-480).
- Wrong: the damaged Elf hall loses its tree and all teal; the damaged Undead hall loses the bone arch and all violet. The two then look like the same grey house. Orc loses its standard. Under attack is exactly when "whose is this" matters.
- Target: each damage stage keeps one broken but readable signature and at least one torn team cloth: a snapped, scorched tree stump with teal ribbons; half a bone arch with a ragged violet hanging; a leaning Orc standard.

### 4. Construction sites read as rubble or furniture (M)
- Where: `ui-human-412-cons.png` at (90,295), (290,295), (65,100), (265,120); the other foundations in the same frame.
- Wrong: low grey frames with no team colour, smaller than the finished building, with a dark 25x3 px progress line floating apart. A player cannot tell what is being built, whose it is, or how far along it is. Only Human was looked at.
- Target: the full footprint pegged out with team-coloured rope and corner flags, timber scaffold that reaches about half then full height of the final silhouette, and a 5 px progress bar in team colour with a dark frame attached to the site.

### 5. Dwarf soldiers and some workers do not read by role (M)
- Where: `dwarf-412-base.png` x60-412 y300-540 and `dwarf-412-base-far.png` x20-400 y480-620; workers: `<race>-412-base.png` x35-165 y330-460.
- Wrong: Dwarf infantry are round orange-yellow lumps; faces, shields and weapons merge into one tone, on tan dirt as well. The Dwarf worker carries a war hammer larger than its body and reads as a soldier; the Undead worker's long curved pole reads as a bow.
- Target: keep team colour to about a third of the sprite (tabard, shield face) with iron-grey armour and a light beard for contrast; give every worker a short tool, no tall weapon, and a plain apron or pack. Carried loads are readable but could be about 1.5 times larger.

### 6. Projectiles and impacts are too small to follow, and much the same for every race (M)
- Where: `s-volley.png` (six moments per race), `orc-412-fight-3.png`, `elf-412-fight-3.png`, `dwarf-412-fight-0.png`.
- Wrong: arrows and bolts are slivers a few px long; in the sampled frames no cannonball, catapult stone or tower shot could be picked out. Hit sparks are tiny next to the damage numbers. Undead shots were hardly visible at all.
- Target: shots 12-18 px with a short trail and a dark rim, race shaped (Human fletched arrow, Orc tumbling axe, Dwarf hot iron slug with smoke puff, Elf pale leaf-arrow with green streak, Undead bone shard with cold violet wisp); siege shots with a ground shadow and a dust ring on impact.

### 7. Minimap: resource squares are louder than armies (S)
- Where: `ui-human-412-map.png` (large map), `human-412-base.png` x305-405 y120-220 (small map), `dwarf-412-base.png` same place.
- Wrong: yellow and white deposit squares with black borders are bigger and brighter than the 2-3 px unit dots. Dwarf orange is close to gold yellow. The same small map is also shown a second time in the bottom bar (x362-405, y785-830), where it is unreadable.
- Target: deposits as small dim diamonds, buildings as squares and units as dots at least 4 px; remove the bottom-bar duplicate or give its space to the selection panel.

### 8. HUD: group slots disappear and the field is crowded at the top (S)
- Where: `human-412-base.png` x210-412 y715-765 (groups 1-4), x25-285 y118-148 (goal banner), x305-405 y120-220 (minimap); `s360-base` / `s360-army.png`.
- Wrong: empty group slots are faint digits with no frame over trees, so they do not look like buttons; nothing says hold to save. The goal banner and minimap stay over the battlefield. At 360x640 the selection text for a mixed army wraps and is cut to four unit types.
- Target: empty slots as dark framed tiles with a "+" under the number; goal banner fades after about 8 s and returns from MENU; selection panel shows portraits with counts instead of a sentence.

## What is good

- Painted buildings and units have one consistent outline and light; each race has a clear colour and the healthy halls are distinct from far zoom.
- Selection rings are bright and clear. DESELECT, the saved group tile (`ui-human-412-group1.png`), the build list with BUILD (`ui-human-412-buildinfo.png`), the green and red placement silhouettes with their text (`ui-human-412-ghost-green.png`, `ui-human-412-ghost-red.png`), the map and the recruit panel read well. Lobby and command buttons are large and legible at both sizes.
- Hall roof fades while units fight behind it. Burning buildings are obvious.

## Smaller or already known (not ranked)

- North-south walls still read as a stack of separate posts (AI-400 open item): `s-walls.png`.
- Ground is soft and low in detail next to the crisp sprites; contrast is good for Human, Orc, Elf and Undead, weaker for Dwarf on dirt.
- The green ghost has a solid bright half-disc under it that hides the ground it should mark.
- The status line at the top is the smallest text on screen (about 13-14 px by eye, not measured).

## Not seen or not judged

- A real phone: sunlight, finger occlusion, safe areas, frame rate, memory. Software GL only.
- Motion quality: walk, attack anticipation, death and building collapse animations were judged from stills and short bursts, not real-time footage.
- Audio, hero abilities and spell effects (only what idle units triggered), tower shots, ships and water, harbors, settlements at completion, cliffs, First Land, victory and defeat screens, online mirror match seat colours, attack-move and attack-order markers, the order ripple in real time.
- Construction stages and damaged walls for races other than as listed; rubble.
- Colour-blind simulation beyond the grayscale check.
- The full journey run of AI-145 (menu, save, reopen, resume, victory, play again) and the gameplay-expert verdict are not part of this report.

## Next action

Card findings 1, 2 and 3 first (they decide whether a PvP fight can be read and commanded), then retake `human-412-fight`, `undead-412-fight`, the order tap and `s-halls` on the new build.
