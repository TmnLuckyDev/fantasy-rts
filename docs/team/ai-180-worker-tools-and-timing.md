# AI-180 · Worker tools and harvest timing

Base: `57ac252`. Owner: Game Coder.

- Peasant and Peon body sprites on Unity are exported without their baked tools. The presentation draws the same pick in the hand when quarrying and on the back when chopping. The hand holds the axe at a tree. Cargo is its own silhouette.
- At 20 simulation ticks per second, wood now takes 32 work ticks per load (1.6 s, previously 1.2 s). Stone takes 40 (2.0 s, previously 1.6 s). The animation reaches three axe impacts and four pick impacts before a full load.
- Gold still takes 28 work ticks (1.4 s). Load sizes and walking speeds stay the same. Both seats use the new wood and stone timings. See D-180-01 in the deviation register.

Verification: the Editor asserts the stowed pick is visible for wood, absent for stone, and that both hands use the intended sprite. The timing check reads Phaser's work duration and applies the explicit AI-180 adjustment. Record all changed economy markers and replay the three normal browser Gather orders.

The four bodies were regenerated with `node unity/scripts/export-reference-art.mjs --workers`. `npm run check` passed. A comparison of 20 default Phaser worker renders matched the previous revision byte for byte.

The strict Unity 6000.6.5f1 batch at `242485a` passed all 420 keys and the worker animation marker. Logs: `.tmp/ai177-preview-20261212/unity/Logs/ai180-fixtures.log`. Reference assertions were updated for the deliberate economy changes: First Land first deliveries for wood/stone are now ticks 56/80, and the scripted Barracks finishes at 252 (was 260). First Land first raid remains 1601 and passive defeat 3742. Classic Normal wave ticks remain 1501/2061/2621 and passive defeat 2743, with lower computer wood and stone reserves. Save replay equality remains checked.

WebGL from `242485a` passed a First Land replay in Chromium at 412×839 with emulated touch. All three Gather taps reached harvest, cargo and delivery. Captures are under `unity/Logs/ai180/`. Preview: `http://127.0.0.1:4224/`. Restart with `node .tmp/ai180-serve/scripts/serve-web.mjs 4224`. Compressed WASM SHA-256 `6A25FE463C7149AA90E3A59FC3475D65D5D944DDD123F357F45FCFDB122CF373`.

Exact next action: review the same tool transition with Orc Peons at phone zoom in a loaded skirmish.
