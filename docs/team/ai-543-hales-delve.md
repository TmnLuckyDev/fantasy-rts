# AI-543 · Hale's Delve

**Status** Map complete and ready for the coordinator's Unity gate. Owner Codex. Branch `codex/ai-543-hales-delve`, map commit `e5deaee9`. Uses the AI-521 map tool and the approved AI-520a campaign story from `c/ai-534-campaign-style`.

**Layout** The northeast road crosses the guarded shed yard and spoil. The haulage hall has a strongroom spur and leads west to two cells, then south to the rock face. The lower fork splits east to the orc cages and southwest to daylight through the drain. Existing slabs, chains, fences and stores distinguish the chambers.

**Versions** Both 56×48 drafts passed CampaignMap. V1 let the party bypass the lower fork and see strongroom stores early. V2 deepened both spurs, closed the shortcut and split the prison cells with rock. At roughly 12 cells across, the schematic crops show the fork, haulage spur and cell mouths. Ignored previews are in `.tmp/ai-543/` (`v1.png`, `v2.png` and six 360×640 crops).

| Route at Footman pace | Walking seconds per leg |
| --- | --- |
| Start → road guards → entrance → haul guards → prison guards | 5.0 / 4.5 / 4.5 / 5.9 |
| Prison guards → Aldren → Hob | 2.3 / 4.5 |
| Haul guards → strongroom turn → strongroom guards → strongroom | 3.1 / 5.0 / 2.3 |
| Prison guards → face guards → Tam → villagers → lower fork | 7.2 / 2.3 / 1.8 / 5.0 |
| Lower fork → captain → cage guards → cages → Gorak | 3.6 / 2.3 / 0.9 / 0.5 |
| Cages → lower fork → drain chase → back tunnel → exit | 6.3 / 6.8 / 4.5 / 3.6 |
| Prison guards → cell chase → haulage chase | 0.9 / 3.1 |

**Evidence** CampaignMap `--check` → `CAMPAIGN_MAP_OK`, checksum `497600c8`, 24 places, 20 areas, zero warnings. On Windows with .NET 5 and Node 24, `node unity/QuantumSim/Tools/CampaignMap/maps/c1-delve.check.mjs` → `DELVE_MAP_CHECK_OK`. Every place and area is reachable. Both starts and all fight, pursuit and exit points fit a clear 12-cell formation. Removing each required approach cuts its downstream routes, each door cuts only its own cell, and either optional spur can be skipped. CampaignMap checks formation space at starts and warns about straight forest edges. The card check covers fight space, route order and fog.

**Sight** Nine-cell Scout sight passes through rock. From every reachable cell before each approach, the nearest prison, strongroom, rock-face, cage and back-tunnel markers or checked scenery are 9.9, 9.2, 11.0, 9.9 and 11.2 cells away, respectively. The guard road and entrance reveal locally. The prison gallery sees both prisoners, the face sees Tam and villagers, the fork hides the cages until the captain's bend, and the back tunnel sees daylight. The check prints sight by viewpoint.

**Pending** Unity `6000.6.5f1` import, portrait rendering, live escort movement and mission triggers. The mission needs to gate the escort on Aldren's rescue and spawn the captain on the cage choice. **Next action** The coordinator opens the Unity development WebGL preview at 360×640 with `?c1map=c1-delve&at=50,42` and checks the surface-to-mine transition by moving the camera to `29,39`.
