# AI-038 War Cry text fix

## Checkpoint 2026-12-04 / Game Coder
- Status: Done (text only, no rule change).
- Verified in code: War Cry sets `abilityActiveUntil` on the casting Vanguard only (`src/server/match.ts:401`); +8 damage applies to its own hits for 120 ticks (6 s) (`match.ts:1967`, `src/shared/heroes.ts`). Hero cost is 460 gold + 80 wood, 480 ticks (24 s), 1 population (`src/shared/economy.ts:97-98`). Per level +26 max HP and +4 damage (`heroes.ts:6-7`).
- Files: `src/client/main.ts` (practice hint), `src/client/game-guide.ts` (War Cry effect now derived from `heroAbilities`), `README.md` (Heroes section: 460 gold + 80 wood, 24 s, War Cry, +26 HP, +4 damage; was 225 gold, +14 HP, +2 damage).
- Note: `match.ts:1220` keeps a legacy `{ gold: 225 }` fallback for queue entries without `heroCost`; left untouched (rule code, covered by AI-035 DV-3 / AI-039).
- Checks: `npm run check` exit 0; `npm test` 159 pass, 0 fail; `npm run build` exit 0.
- Next action: coordinator marks AI-038 Done in backlog.md.
