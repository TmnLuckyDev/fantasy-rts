# AI-525: goals and dialogue in a mission, and the match screen without a headquarters

Status 2026-12-29: built and fixture green. Three fixes made after the last pictures are compiled but **not seen in a build**. Merged with AI-523 (6e5ef964).

## What the code assumed (before pictures, `before-*`)

Without a hall the screen showed a grey BASE, a 0/0/0 resource bar, "1 Idle", SEND IDLE, RECRUIT, RETREAT, RALLY HERE, GOLD/WOOD/STONE/BUILD, the map's start mine and quarry on the minimap, and no goal or dialogue. Read from code: the lesson script threw on a mission on the practice map; the enemy headquarters mark was guessed from the map start; the fallen-hero line named a Town Hall. The result page still says "Your Town Hall has fallen" (AI-524's end page).

## Now (`FirstMatchRuntime.Campaign.cs`)

- No base: the camera starts at the hero; BASE, resources, idle buttons, RECRUIT, RALLY HERE, RETREAT and gather/build/MORE are gone. A base that appears brings them back; the resource bar then stays. Button places do not move.
- Goal: one line, in the top bar beside MENU while there is no economy, else under it. Clock only for a goal with `clock`. Tap opens the list. New, done and failed goals show for 3.5 s. The mission data has no counters, so none is shown.
- Dialogue: speaker, portrait, two rows, long lines in pages, queued, tap to go on, goes on by itself after 4 s + 0.07 s per letter, never pauses. A loaded match shows its last line again.
- MENU: RESTART MISSION (second tap confirms) and LEAVE TO CAMPAIGN (match kept).
- Developer test missions: `?mission525=1` (no base) and `=2` (base after 8 s, clock), development builds only.

## For AI-524

- `campaignPage` (private `Action` on the runtime): set it so LEAVE TO CAMPAIGN opens the campaign page; without it the main menu opens.
- `StartMission(id)` (heroes from the record, clears the slot) and `ShowMission(state)` are public. RESTART uses `StartMission`; change it there if missions start another way.
- The autosave must use `CampaignSave.PathFor(SavePath)`. Without it a mission shows "Save failed". Not written here; a local stand-in was used for the second build and reverted.
- My only edit in `FirstMatchRuntime.cs`: `MenuItems()` and `MenuLabel()`, one short condition each.

## Verification

- `quick.sh ai-424 VerifyMissionHud`: `ONE_TEST_OK mission_hud=1`. No full fixture run or pin comparison. Runtime compiles with Unity's own compiler.
- Two development Web builds, pictures at deviceScaleFactor 2 (320x568, 360x640, 412x915), touch in headless Chromium: start, goal flash and list, dialogue pages, hero and villager cards, base appearing, menu, restart, leave, a skirmish (looks as before).
- **Not seen in a build:** the goal line on one row (it wrapped because of a measuring bug), the dialogue box moved from above the buttons (where it covered the army) to under the small map, the half-second dead place after the last line, MORE hidden.

## Weak, not tried

- On 320 px the box still takes about 65 px of land.
- No real phone, large text or wide window. Corven's portrait is a Knight, Oda's and Tam's a Peasant: no portraits exist.
- Closing lines said with the win are covered by the result page at once (AI-524).
- Two-row cards without RETREAT and RALLY HERE leave STOP alone in the upper row.

## Next action

One development build with AI-524's save routing, then look at `?mission525=1` at 320x568: goal line, dialogue box with an army selected.
