# AI-251: fog of war in online matches

## Checkpoint 2026-12-23

- **Status:** code done on `c/ai-251-online-fog` (not pushed, not merged). Editor-verified only.
- **Player sees now (Quantum: local session and online room, both seats):** unexplored land is black and explored land dimmed, on the map, minimap and MAP overview. Enemy units, Halls and buildings are drawn, on the minimap, tappable and numbered only in sight, as offline (offline does not remember enemy buildings). Concealed Elves stay hidden. A match starts unexplored apart from the own base's sight.
- **How:** `QuantumMatchView.Visibility` returns the local seat's grid from the predicted frame (`WorldFog.CopyTo`, one reused array). The Runtime's view-fed state copies it and uses the offline rules (`TeamSees`, cell fog == 2); the `session != null` show-everything branches are gone. `ViewUnit` carries the four fields the concealment rule reads. In a session, unseen enemy buildings no longer move decor out of their footprint.
- **Orders:** unchanged. The world already rejects an attack on an unseen or concealed target (`hidden`) and a placement on unexplored ground (`unexplored`), like the offline rules.
- **A cheating client can still learn everything.** Quantum is deterministic: each client holds the full frame (enemy positions, HP, orders and targets, bank, population, queues, research, both fog grids, concealed Elves). The fog is presentation only; a modified client can draw it all. Only a server-side simulation that withholds state would change that.
- **Same as offline, so still shown:** an arrow or tower shot from an unseen shooter at a visible target is drawn from the shooter's position; the minimap marks mines, quarries and the enemy start.
- **Verification:** `online_fog=1` (684 tick/seat checks on `p1-fog-scouting` and `p1-fog-elf-ambush`, a real Runtime adopting a stub room). Committed `RunOpeningEconomy` exit 0, 684 pins, 0 differences from `.tmp/pins-current.txt`. `WORLD_PARITY_OK scripts=34`.
- **Not verified:** two-client online match (needs the AppId), Web or device build, rendered look, physical touch, frame cost (one copy of width x height cells per tick, not measured). The match has no sounds and no reconnect, so neither was checked.
- **Exact next action:** merge `c/ai-251-online-fog` into `ai-004-first-unity-match`, then a two-client scouting play-check on a Web build.
