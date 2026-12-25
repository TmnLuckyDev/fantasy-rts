# Art style and looks, review of 2026-12-25

Build: http://127.0.0.1:4264/ (frozen copy, main 0725402f). Headless Chromium with software drawing, touch, 360x640 and 412x915 at device scale 2, desktop 1366x768 once. Scale: good commercial mobile strategy games. All picture paths are in `c:/projects/Ash and Iron/.tmp/review-1225/art/`. No page errors were logged in the runs where errors were read.

Seen: menu, settings, how to play; real matches from the menu (Human vs Orc on Ashford Classic, Normal and Easy, including building a Barracks and the result screen); all five races in staged bases; staged fights including two mirror fights; burning buildings and construction sites; match starts on Ashford, Pinewatch Vale, First Land, Ironbreak Pass; revealed views of Ironbreak Pass, Twinmere Basin and Pinewatch Vale (staged by marking the map as explored, so they show the darker "explored" look, not the lit one).

## Scores

| Area | Score | Reason | Picture |
|---|---|---|---|
| Overall art style and identity | 5 | A chunky painted-block look of its own, but the game you play is much flatter and duller than the menu promises it. | desk-menu.png, r01-start.png |
| Units | 5 | Crisp outlines and good single sprites, but small, static and hard to tell apart by role once grouped. | sheet-near.png, k-human-1.png |
| Buildings | 6 | The best art in the game (roofs, stonework, scaffolds, fire); flat colour slabs spoil three races. | x-burn-0.png |
| Terrain and maps | 3 | Blurry flat ground, rock ridges as a visible grid of one sprite, maps as mirrored round blobs. | v-iron-b.png, sheet-v2.png |
| Five races and team colours | 5 | Five clearly different colours, but Elf and Undead do not read as elves or undead, and your colour depends on race. | sheet-near.png, sheet-mir.png |
| Combat effects and animation | 4 | Arrows, damage numbers, hit sparks and fire exist; bodies barely act and overlap into one heap. | sheet-fight3.png |
| Readability at phone zoom | 5 | Calm scenes read at once; fights, map overlays and dim ground do not. | k-human-1.png, r28-site.png |
| HUD and menu graphics | 5 | Tidy, consistent and legible, but plain dark text boxes with few icons and several overlaps. | r23-workersel.png, desk-menu.png |
| Consistency between the parts | 4 | Block-voxel menu painting, smooth flat ground, outlined sprites, old tiny pixel icons and flat panels look like several games. | desk-menu.png, desk-game.png |

## Per area

### Overall art style: 5
- Works: blue-roofed stone buildings and outlined units give a warm, toy-like look that does not copy Warcraft III. The menu painting is very attractive.
- Costs most: the in-match world has little of that painting's depth (height, water, paths, light).
- One point up: bring the ground up to the level of the buildings.

### Units: 5
- Works: the dark outline lifts each unit off the ground; workers with a carried load, siege engines and large units (Knight, Ogre) are recognisable.
- Costs most: a Footman, Pikeman and Archer are roughly the same small block figure with a thin weapon; in a group the weapons cross and the roles disappear. Skeletons read as robed people (s-base-undead.png).
- One point up: bigger, role-specific shapes (shield mass, pole height, bow arc) and more space between sprites.

### Buildings: 6
- Works: Human and Orc bases are clear and charming; construction fences and fire with a health bar explain themselves (x-burn-0.png, sheet-x.png).
- Costs most: team colour is painted as flat, unshaded rectangles (banners and skirts), most visibly on Dwarf, Elf and Undead (s-near-dwarf.png, s-base-elf.png, s-base-undead.png). The Elf Elder Hall reads as a dark roof with a green lump.
- One point up: shade the team colour like the rest of the material and use less of it.

### Terrain and maps: 3
- Works: fog edge, forest clumps and the river with a ford are understandable.
- Costs most: lit ground is soft, low-detail green and brown that looks upscaled next to the sharp sprites. The Ironbreak ridge is the same boulders in rows (v-iron-b.png). The overviews are flat circles of forest or water, mirrored (sheet-v.png, sheet-v2.png). Explored ground is so dark that the landscape nearly vanishes. The four match starts look alike (sheet-mapsplay.png).
- One point up: ground variation and crisp edges, plus one landmark per map.

### Races and team colours: 5
- Works: blue, red, orange, teal and purple are unmistakable in calm scenes and on the minimap. Enemies also get a dashed orange ring, a cue that survives grayscale (gray.png). Mirror matches recolour the enemy (sheet-mir.png).
- Costs most: colour follows race, not side. You are blue as Human and orange as Dwarf; the enemy Human in a mirror is red. In a mixed fight you must remember who is who. Elf (teal/white) and Undead (purple/white) buildings lack distinct silhouettes; blue and teal are fairly close. In grayscale only the rings separate the sides.
- One point up: distinct Elf and Undead shapes (living wood; bone and ruin).

### Combat effects and animation: 4
- Works: visible arrows and bolts, red damage numbers, small hit stars, burning buildings, selection rings, a move marker.
- Costs most: in consecutive frames fighters hardly change pose, hits have little impact and many units stand on top of each other (sheet-fight3.png, sheet-w412f.png). Walking shows some pose change (sheet-walk.png). Smoothness was not judged.
- One point up: a clear attack lunge, a hit flash and a visible death.

### Readability at phone zoom: 5
- Works: resources, hall health bar, selection panel, build list with pictures and prices are clear.
- Costs most: the minimap lies on the map and hid a newly placed Barracks and its placement ghost (r27-ghost.png, r28-site.png). The "Units under attack!" warning is drawn under the objective banner and cut off (k-human-1.png). At 360x640 the unobstructed map is only about y 84 to 440 of 640, minus minimap and banner.
- One point up: move or shrink the banner and minimap and fix the warning stacking.

### HUD and menu graphics: 5
- Works: one dark blue-green and bronze theme, large buttons, race cards with their own tint, a clean result screen.
- Costs most: command buttons (Attack, Move, Stop, Gold, Wood, Stone, Army) are words only, mixed CAPS and Title Case; resource icons are plain squares; lobby race icons are tiny pixel art in another style. At 412x915 the game title is gone entirely, covered by the lobby (w412-menu.png). Desktop is the phone HUD stretched wide (desk-game.png).
- One point up: real icons for resources and commands.

### Consistency: 4
- Works: buildings, units and trees share the outline style and sit together reasonably.
- Costs most: five visual languages (voxel painting, smooth ground, outlined sprites, pixel icons, flat panels).
- One point up: derive lobby icons from the in-game sprites and give the ground the block character of the menu painting.

## Five most valuable improvements (in order)

1. **Clear the map of overlaps** (S). Warning no longer hidden under the banner, minimap smaller or moved so it cannot hide buildings or ghosts, banner fades. Direct gain in play.
2. **Readable fights** (M). Spread units visually, ground team markers for both sides, attack lunge, hit flash, death animation. Coordinate the performance check with the playtester.
3. **Terrain pass** (L). Sharper and varied ground, shaped forest and water edges, a ridge that is not a sprite grid, lighter explored fog, a landmark per map.
4. **Team colour and race identity** (M). Shaded trim instead of flat slabs; new silhouettes for Elf and Undead buildings and skeletal Undead units. A fixed "own side" cue regardless of race.
5. **Icons and one look for HUD and menu** (M). Resource and command icons, lobby icons from current sprites, title visible at 412x915.

## Not judged

Frame rate and smoothness on a phone, sound and music, feel of touch, real-device brightness and colour in daylight, online screens and online play, heroes' abilities, ships, harbours and water combat, research and hall tiers, the victory screen, walls in a long line, lit (in-sight) terrain far from the start base, the farthest and nearest zoom as separate levels, colour-blind simulation beyond grayscale. Staged scenes place units closer together than normal play may.
