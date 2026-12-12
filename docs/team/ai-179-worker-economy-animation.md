# AI-179 · Worker gathering and cargo animation

Owner: Game Coder. Base: `cecd533` on `ai-004-first-unity-match`.

- Wood and stone use different grip-pivot sprites. The worker winds up and swings an axe or pick while the simulation advances the harvest. Workers waiting for a turn keep their idle pose.
- Gold workers walk toward the mine opening and fade as they enter. They reappear with a tied sack and join their existing return route. Logs and stones are distinct loads. The load stays attached while walking and vanishes on delivery.
- The simulation exposes the active harvest cell for one tick through a nonserialized field. `AshAndIronPresentation.cs` renders the animation from that cell, work progress, match time and cargo. Existing worker orders, collection times, population, visibility, combat, and save data retain their rules.
- Art source is `FirstMatchWorkerArt.cs`. All five sprites are cached and shared between both factions.

Verification: Unity 6000.6.5f1 on Windows passes the 420 existing fixture keys and emits `AI179_WORKER_ECONOMY_ART_SUCCEEDED wood=1 stone=1 gold=1 delivery=1`. The new fixture checks tools, intermediate movement, mine concealment, resource-specific cargo and delivery using normal gather orders. Opening and skirmish markers match the AI-177 baseline. Logs are under `.tmp/ai177-preview-20261212/unity/Logs/ai179-*.log`.

WebGL from `8cdd0a8` was played in Chromium with emulated touch at 412×839. Taps on the three visible deposits produced normal Gather orders. UI-driven snapshots observed harvesting, cargo and delivery for all three resources. The Editor fixture confirmed the sprite and pose at each stage. Browser frames are under `unity/Logs/ai179/`.

Preview: `http://127.0.0.1:4223/`. Restart with `node .tmp/ai179-serve/scripts/serve-web.mjs 4223`. Compressed WASM SHA-256 `9965764EA23F22C8B0164ED2030C94371135ACA8697A641A7C377AF660F0F35B`.

Exact next action: review the same gathering cycle in an Orc match on a loaded map, including a save and reload mid-return.
