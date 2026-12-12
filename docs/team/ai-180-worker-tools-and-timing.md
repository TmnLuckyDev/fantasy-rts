# AI-180 · Worker tools and harvest timing

Base: `57ac252`. Owner: Game Coder.

- Peasant and Peon body sprites on Unity are exported without their baked tools. The presentation draws the same pick in the hand when quarrying and on the back when chopping. The hand holds the axe at a tree. Cargo is its own silhouette.
- At 20 simulation ticks per second, wood now takes 32 work ticks per load (1.6 s, previously 1.2 s). Stone takes 40 (2.0 s, previously 1.6 s). The animation reaches three axe impacts and four pick impacts before a full load.
- Gold still takes 28 work ticks (1.4 s). Load sizes and walking speeds stay the same. Both seats use the new wood and stone timings. See D-180-01 in the deviation register.

Verification: the Editor asserts the stowed pick is visible for wood, absent for stone, and that both hands use the intended sprite. The timing check reads Phaser's work duration and applies the explicit AI-180 adjustment. Record all changed economy markers and replay the three normal browser Gather orders.
