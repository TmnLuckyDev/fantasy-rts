# AI-532 · Eyes in the Reeds

**Map and CLI checks complete.** Coder · AI-521 tool and map loader · AI-520a mission design. Branch `codex/ai-532-reedmarsh`.

**Layout.** The 64 × 48 map starts at the southwest landing. Bent banks lead to a northwest hunting stop, a burnt hut in the middle and a fenced storage yard in the east. Bare-earth causeways mark the main route. The grassy south bank bends around the guard positions, with pools and shore stones as local cues. The watch stone is the reason to cross the island’s only bridge. Both versions passed CampaignMap with zero warnings. V2 keeps the back path grassy and separates its eastern return from the main causeway with a longer water inlet. Both drawings and preview PNGs are in `.tmp/ai-532-preview` outside Git.

| Route | Footman seconds per leg |
| --- | --- |
| Landing → west causeway → northwest bank → northwest camp → fork | 3.6 / 5.0 / 4.0 / 6.3 |
| Fork → middle causeway → middle camp → east causeway → east bank → east camp | 4.5 / 3.1 / 4.5 / 3.1 / 2.7 |
| Fork → back entry → back pool → back bend → back exit → rear lookout → east camp | 2.3 / 5.4 / 7.7 / 4.5 / 2.3 / 3.6 |
| Middle camp → stone bridge → watch stone | 3.6 / 2.7 |

The back route is **57 steps / 25.7 s** at Footman pace versus **40 / 18.0 s** direct between fork and east camp. The first 49 back-route steps reach the lookout outside guard sight, about **12.3 s** at Scout pace. The three-camp direct route takes about **37 s** of uninterrupted walking. Scouting, fights and searches account for the rest of the 5–7 minute target, which needs a mission playthrough.

**Sight.** At Scout radius 9, the northwest bank sees the northwest camp, the middle causeway sees the middle camp and the bridge and east causeway look back into it. East bank and rear lookout see the east camp. The stone is visible from its bridge. No camp is visible from the opening formation, fork or back-path markers before the lookout. The bypass check uses up to 6 cells of sight from every walkable guard position in the camp and middle/east causeway trigger areas. Forest marks reed beds and blocks movement. The current offline fog uses distance alone and the map tool provides forest tiles and ordinary shore reeds, so tall reed art and true occlusion remain open.

**Evidence.** Unchanged CampaignMap `--check` → `CAMPAIGN_MAP_OK`, checksum `e2cd7c51`. Node `unity/QuantumSim/Tools/CampaignMap/check-reedmarsh.mjs` → `REEDMARSH_OK`: 17 places and 15 areas reachable, one bridge and space for 12 at the start and each camp (41/45/44/41 connected cells). Windows, .NET SDK 5.0.401, Node 24.18.1. The tool preview overlaps some labels. Unity import, 360 × 640 readability, live formations and duration are unverified.

**Exact next action.** Coordinator opens `?c1map=c1-reedmarsh&at=16,22` in the development WebGL build at 360 × 640 and checks that the bare causeway and grassy bypass read as separate routes.
