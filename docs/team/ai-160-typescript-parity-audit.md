# AI-160–AI-168 · TypeScript parity expansion

This wave closes the deliberate gap between the Unity rewrite and the playable TypeScript game. The source of truth is the implementation and tests under `src/` and `tests/`, not a visual imitation. These cards are additive; existing AI-114–AI-124 placeholders should be folded into the cards below when their scopes overlap.

## AI-160 · parity register

Inventory every player-facing TypeScript feature from `src/shared/protocol.ts`, `race-rules.ts`, `map.ts`, `units.ts`, `heroes.ts`, `economy.ts`, `src/client/main.ts`, `game-guide.ts`, `match-settings.ts`, `src/server/rooms.ts`, `formations.ts`, `coast.ts` and the matching tests. For every row record Unity entry point, status, evidence and an owning AI card. Acceptance: no duplicate ID, no unowned missing feature, and every deliberate deferment has a written reason.

## AI-161 · faction identity

Port and expose the exact race names and identities: Valorian Crown (Human), Bloodfang Horde (Orc), Ironbound Clans (Dwarf), Sylvan Covenant (Elf) and Hollow Legion (Undead). Add portrait, short playstyle, colour, seat-independent race selection and meaningful rules: Dwarf armour/Fortress Engineering, Elf concealment/reveal, and Undead corpses/raising with reserved population and expiration. Acceptance: all five cards render at mobile width, mirror matches validate, and a fixture pins each race's 23 entity labels, roster and production overrides.

## AI-162 · land maps

Port the remaining TypeScript maps and their authored data: Ashford Crossing Expanded (176×80), Pinewatch Vale (112×64), Ironbreak Pass (144×72) and Twinmere Basin (160×88). Preserve dimensions, bases, deposits, bridges, passages, fog bounds and map names. Acceptance: map selector, save/resume and minimap use the selected map; 20 cross-map routes and malformed/unknown-map rejection pass; First Land remains byte-identical.

## AI-163 · naval and islands

Implement Shattered Isles (192×112) and the TypeScript naval loop: coast-only Harbor, 30-population transport cargo, warship, coast traversal, auto-pickup, interrupted pickup, own-passenger-only unload/Transfer and coastal attack rules. Acceptance: a practice naval lesson and a skirmish fixture load, transport/unload works on both seats, blocked landings recover after save/load, illegal land/water orders reject with a visible reason, and the land-only maps remain unchanged.

## AI-164 · complete roster and heroes

Expose each race-specific unit/building name and role from `protocol.ts`, `units.ts`, `economy.ts` and `heroes.ts`, including heavy, siege, support, scout, tower, wall, Blacksmith, Stables, Harbor and the two named heroes per race. Acceptance: production sheet, troop bar, guide and selection panel agree on names/costs/requirements; each non-placeholder kind has original Runtime art or an explicit art-gate entry.

## AI-165 · cross-system parity milestone

This is an integration gate, not a replacement for the existing AI-124 formations or AI-139 Army Groups cards. On a landed candidate, run representative matches that combine race identity, map loading, production, formations, save/resume and presentation. Acceptance: no cross-system mismatch in names, ownership, map dimensions, orders or save data; the first-land pinned lane remains unchanged.

## AI-166 · practice and guide

Port Army Groups and the three formation choices (Line, Compact, Spread), including exclusive membership, wanted-versus-actual replenishment, formation preview, melee-front/ranged-back ordering, passage traversal and persistence. Acceptance: create/edit/replenish/remove a group, save and restore it, and run all three formations through a chokepoint without stacking or losing ownership.

## AI-166 · practice and guide

Port the seven TypeScript practice lessons (intro, build, attack, group, replenish, hero, naval) and the game wiki/how-to-play text. Keep practice isolated from the solo save and make every lesson usable with touch at 412×915. Reuse AI-115/AI-116 as the named parity references rather than creating duplicate cards. Acceptance: each lesson reaches its completion state, explains the next action, and exposes the same unit/building/hero numbers as the production sheet.

## AI-167 · multiplayer parity umbrella

Preserve the TypeScript lobby contract for a later online phase through AI-167a–d: private create/join codes, seats, race/opponent choice, Ready/Cancel Ready, host rule changes, guest read-only state, public queue/cancel, ownership/target/state validation, reconnect/restart recovery, rematch, map proposal and side swap. Keep Node authority and purchases outside competitive power. Acceptance is owned by AI-167d: protocol fixtures reject spoofed ownership and stale state, and two clients can start, finish, reconnect, propose a map and rematch.

## AI-168 · parity gate

Reviewer and Playtester run a fresh candidate against the TypeScript reference. Cover all five races, all six maps, naval, formations, practice, save/resume, setup/result/rematch and the multiplayer protocol smoke. Acceptance: every parity row is Verified or has a named deviation; no P0 row remains Mangler; evidence records build SHA, editor version, viewport and exact test command. This gate must not silently promote emulated phone evidence to physical-device evidence.

The second review adds [match rules, economy and orders](typescript-parity-followup.md) to the AI-168 gate.

### Source anchors

- Names, rosters and groups: `src/shared/protocol.ts`, `race-rules.ts`, `units.ts`, `heroes.ts`.
- Maps and coasts: `src/shared/map.ts`, `src/server/coast.ts`, `src/server/navigation.ts`, `tests/naval-islands.test.ts`.
- Practice and guide: `src/client/main.ts`, `src/client/game-guide.ts`, `tests/control-match.test.ts`.
- Formations and multiplayer: `src/server/formations.ts`, `src/server/rooms.ts`, `src/server/validate.ts`, `tests/formations.test.ts`, `tests/socket.test.ts`.
