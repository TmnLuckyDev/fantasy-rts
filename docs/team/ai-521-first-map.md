# AI-521: campaign map tool and the first map (2026-12-29)

Branch `c/ai-521-first-map`, from `int/batch6`.

## What is there

- **Tool:** `unity/QuantumSim/Tools/CampaignMap`. One text drawing gives the game map file, the checks and a preview PNG, without Unity, in about 4 s after the first build. Guide: [its README](../../unity/QuantumSim/Tools/CampaignMap/README.md).
- **Map format:** four new optional lines (`place`, `area`, `block`, `prop`). `block` closes a grass cell that scenery stands on.
- **Loading:** ids starting `c1-` load by prefix. They are not known to the skirmish list, settings or rooms. Existing map files, checksums and Quantum tables are untouched.
- **Scenery:** drawn from existing art (painted art only). Abandoned houses are the Human Farm's damage pictures in weathered wood.
- **`c1-millbrook`:** 56x36. Start west, brook with a bridge, standing stone with fallen slabs (shrine), village with the bell tower between two belts of forest, pen to the north, camp on a rocky rise in the east with a trail out. A second bridge and side paths serve a player who wanders.

## For AI-522 and AI-526

`FirstMatchMaps.Get("c1-millbrook").Map` has `TryPlace` and `TryArea`.

- Places: `shrine_foes`, `village_foes`, `bell`, `villagers`, `camp_foes`, `exit`.
- Areas: `start`, `shrine`, `crossing`, `village`, `bell`, `pen`, `camp`, `trail`.
- Start cells: human 7,14; orc 49,21 (the camp).
- Walk at Footman pace: shrine group 9 s, village 14 s, camp 19 s, exit 21 s. The first fight is about 20 s in only with the opening lines and the first order counted.
- Villagers placed as the player's units from the start give sight around the pen. Place them when the player arrives.

## Looking at it

Development Web build only: `?c1map=c1-millbrook`, with `&at=x,y` and `&seen=all`. It stands some units at the places with the clock stopped. No mission runs.

Pictures (not in git): `.tmp/ai-521-shots` in the main checkout, 360x640 and 412x915 at scale 2. The plain `start-*` pictures are skewed: the preview makes the villagers yours from the start, their sight pulls the opening camera north-east, and the soldiers are cut at the left edge. `start-centred-*` puts the camera on the squad. That the villagers are the cause is read from the minimap, not proven by a rebuild.

## Missing props (stand-in in brackets)

A village bell tower with a cut rope (the drowned bell tower from Twinmere Basin, which keeps its ring of water at the foot). A pen fence with a gate and side sections (front and back fences, stone walls at the sides). A campfire and raiders' shelters (burnt farmhouse, rubble, stores, a dead tree). A cart, a well, and a second house shape (one farmhouse, mirrored once).

## Checks and limits

- Tool: `CAMPAIGN_MAP_OK`, no warnings.
- Fixture `VerifyCampaignMaps`, key `campaign_map=1`, registered after AI-514, run alone with `quick.sh`: `ONE_TEST_OK campaign_map=1` on the final map. Two development builds (`AI018_WEBGL_BUILD_SUCCEEDED`), the second after map fixes.
- Not run: the whole fixture suite, pins, world parity, a phone, a release build, and walking the map in a running match (the preview has the clock stopped).
- The tool's dead-end test finds one-way nooks and pockets with a mouth of one or two cells. A long, wide cul-de-sac would pass.
- A normal match start from the menu was not replayed; no skirmish rule or map file changed.
- The five skirmish maps were not exported with the tool and are not checked by it.

## Exact next action

AI-526: place mission 1 on these names and play it through, then judge walk times and group spots.
