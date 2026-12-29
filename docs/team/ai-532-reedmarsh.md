# AI-532 · Eyes in the Reeds

**In progress · Map selected.** Owner: Coder. Base: AI-521 on `c/ai-521-first-map`. Story: AI-520a, mission 2.

`c1-reedmarsh` is 64 × 48. Both candidates passed CampaignMap with zero warnings. V2 keeps the southern back path grassy and pulls its eastern return away from the direct causeway, so the two approaches have different shapes and surfaces. Preview PNGs and both drawings are in the worktree’s ignored `.tmp/ai-532-preview`.

The offline fog code uses radius alone. Forest blocks movement, and tall reed occlusion and art need runtime support. The map uses separated shorelines to conceal the camps under current sight rules.

**Exact next action.** Add and run the map-only check for formation room, reachable trigger places, the one bridge, travel times, and guard sight along both routes.
