# AI-370 HUD flow: core slots, placement, double-tap, menu close

Branch `c/ai-370-hud-flow` (merged with main b6e16962, AI-371 included).

## Checkpoint 2026-12-22 (Game Coder)
- Status: done. `RunOpeningEconomy` green on run 4 of 4 (`hud_flow=1`, `base_alert=1` in the marker). Pins: simulation pins unchanged; see `ai-370-pins-new.txt`.
- Core slots: ATTACK 4, MOVE 6, STOP 7 on workers, army, mixed (both tabs); scout has MOVE 6, STOP 7. Slot 3 is MORE (always, with "MORE •" when a contextual action applies) or the mixed tab.
  - One or more workers: GOLD, WOOD, STONE, MORE, ATTACK, BUILD, MOVE, STOP.
  - Army: RETREAT, ability, ability, -, ATTACK, ATTACK MOVE, MOVE, STOP.
  - Scout: -, -, -, MORE, -, EXPLORE, MOVE, STOP.
  - Mixed workers tab: GOLD, WOOD, STONE, ARMY>, ATTACK, BUILD, MOVE, STOP. Mixed army tab: RETREAT, ability, ability, WORKERS>, ATTACK, ATTACK MOVE, MOVE, STOP.
  - MORE page (workers): BUILD QUEUE, REPAIR, SPLIT in its first slots, then DISMISS and BACK. SPLIT is not available in a mixed group.
- Repair from the map: an unarmed tap on a damaged own building (HQ included) with workers selected issues Repair (existing smart-tap; AI-371's footprint snap feeds it).
- 300 g confirm: `FirstMatchCommandCard.BuyTap`; first tap "Tap again to buy <name> (460g)", expires after 2 s.
- Placement: pick in the build sheet (info tap, then pick), sheet stays; first tap outside closes it; every map tap places one building (one sim Build/QueueBuild command), ends on a missing resource with the AI-369 hint; STOP BUILDING (teal, building icon, full width) or the same tile again stops. Status line "Placing Farm · N placed · tap map to place" is in the card, toasts are not drawn over the ghost while placing. Walls keep CONFIRM.
- Double-tap selects same-kind on-screen units; the second tap of a double-tap never reaches TouchWork (no Gather/Repair/Return order).
- Unit tap closes any open sheet, MORE page, queue page or build sub-card and selects the unit (a sheet-started placement ends).
- Not captured: the 300 g confirm screenshot (hero buttons need Hall level 3); covered by the fixture and `AI370_BUY_CONFIRM` log.
- Web: `unity/Builds/Web` built from the branch (bytes 18661159), served on 4268, `check-web --mobile` PASS. Captures in `unity/Logs/ai370-shots/` (not committed).
