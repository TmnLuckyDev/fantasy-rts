# AI-544 · Gull Narrows

**Status** Map complete. Owner Codex. Map commit `717676a7` on `codex/ai-544-gull-narrows`. Dependencies are the AI-521 tool and approved AI-520a story on `c/ai-534-campaign-style`.

**Layout** The 72×48 strait has a west-shore camp with gold, wood and stone. The inlet road leads to the ferry. A wooded branch leads to Oll. Beacon Island sits north of the crossing between two skerries. The eastern moorings have a short guarded beach and a longer open southern approach to the garrison and three sheds. The drawing also names the captives and ending positions.

**Versions** Both passed CampaignMap. V1 exposed the beacon on a shortest crossing and allowed 69 unload bypass cells. V2 moved the beacon north, adding a ten-step sight detour, and reshaped the cliffs to remove all bypasses. Ignored previews are in `.tmp/ai-544/v1/` and `.tmp/ai-544/v2/`, including six 360×640 route crops.

| Route | Seconds per leg |
| --- | --- |
| Aldren → harbor → fisher landing | 5.8 / 0.9 |
| Aldren → fisher hut → Oll → Oll's landing | 5.8 / 0.9 / 1.4 |
| Beacon landing → beacon | 1.8 |
| Short landing → moorings → dock guards → garrison | 0.9 / 2.3 / 3.1 |
| Outer landing → garrison | 5.0 |
| Garrison → shed 1 → shed 2 → shed 3 → Tam → captives → Corven | 1.8 / 2.7 / 5.8 / 0.5 / 0.5 / 0.9 |
| Ferry → short beach / outer beach / beacon berth | 7.7 / 8.4 / 4.2 sailing |
| Beacon berth → short beach | 6.7 sailing |

Times are terrain estimates at Footman or Transport pace, before orders, boarding and combat.

**Evidence** On Windows with .NET 5 and Node 24, CampaignMap passed with zero warnings. The card check confirmed a connected 4×4 water lane, 12-cell formations at both starts and every fight, 22/17/28 targeted unload cells at the short beach, outer beach and island, and reachability for every marker. Both beaches independently reach the garrison. The sheds require a crossing and landing and sit beyond ship range. The C# parser read `a9cbe069` with 41 places and 15 areas.

**Sight** At nine cells the camp cannot see Oll, the beacon, towers, sheds or captives. The harbour reveals the ferry, the hut reveals Oll, and the island landing leads to the beacon. At six cells the short approach shows the moorings before the towers. The outer approach shows neither. Two sheds appear from the garrison.

**Tool limit and next action** CampaignMap requires land markers to be walkable from home. The unchanged tool validates terrain and sea routes with a temporary home-side orc marker. The card check exports and validates the detached markers and real orc start. Unity 6000.6.5f1 import, portrait readability, live boarding/unloading and mission timing are pending. The coordinator opens `?c1map=c1-narrows&at=23,22` in the 360×640 development WebGL preview and checks the ferry approach.
