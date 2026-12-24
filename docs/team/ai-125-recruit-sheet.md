# AI-125 and AI-420: one production sheet, one army rally

Branch `c/ai-125-recruit-sheet`, worktree `.tmp/ai-125`. Sources: AI-403 ideas 3 and 6.

## AI-125 RECRUIT sheet

- RECRUIT is the third button on the empty-selection card. The sheet is docked on the command bar, at most half the screen high, and lists every unit the race can train (heroes included). Open rows come first, locked rows below, as in the Phaser Production panel. Drag to scroll (mouse wheel on desktop).
- A row has the portrait, the name, the cost (red when the bank is short), how many are queued, and +1 and +5 (48 dp). A hero has +1 only.
- A locked row says why: "Needs Archery Range", "Finish the Archery Range", "Needs Hall level 3", "One hero at a time".
- +1 and +5 give ordinary Train orders through the same submit path as the training card (so online uses the online order path), each to the finished producer with the shortest queue. When only some are accepted, the AI-405 two-line message appears above the sheet.
- One tap is enough, also for a +5 at 300 g or more (user decision, 2026-12-24). A hero keeps the second-tap confirm, and the training card on a building is unchanged.
- Closes on: a tap outside, RECRUIT again, Back / Escape, selecting a unit, pause and match end.
- Unit names on training buttons are the full kind names (heroes by first name). A wide name takes two lines at the 14 px policy size; a single word that is still too wide is hyphenated. No unit was renamed.
- Upgrades and research are not in the sheet: they would need a second section in a list that already scrolls. They stay on the Hall and Blacksmith cards.

## AI-420 army rally

- RALLY HERE on the army card (first free upper slot), then a tap on the ground: every finished Barracks, Range and Elite building gets the ordinary `RallySet` order, and a building finished later gets it when it becomes ready. One flag is drawn whatever is selected.
- A rally set on one building afterwards wins for that building. Clearing that building's rally gives it the army rally back.
- Clearing: tap RALLY HERE, then the same button (now CLEAR RALLY) or the flag.
- No rule changed. `MatchState.armyRally` (cell, buildings served, buildings with their own rally) is saved with the match; `Step` and `MatchHash` never read it, so no parity or golden change. Old saves load with it off.
- Not covered: the Hall (workers' rally, so heroes and scouts trained there do not follow), Ports (a water rally), and the Undead Dark Sanctum (the rules allow no rally on a Smithy building).

## Evidence

### Checkpoint 2026-12-24 02:17 (computer shutting down)

Status: In Progress. Both cards are implemented and compile; `ai-004-first-unity-match` (up to 67dbfd6b) is merged.

Full fixture runs since the merge each stopped at the next stale or new check, all fixed and committed: the empty-card slot pin, the army-card label width, the "never writes queued" scan (field renamed to `waiting`), and the army-card slot pins. No full run has reached `AI004_OPENING_FIXTURES_SUCCEEDED` yet, so pins are not compared.

Failing check: `recruit_sheet` in the new fixture. Five Footmen cost 300 g, so +5 asks for a second tap (the training card's rule). The fixture was updated to tap twice and to expect the pending key `Footman x5`; that last edit has not been run. `unit_names` and `army_rally` have never run.

Not done: green full run, pin diff, Web build, emulated-touch drive (script ready in `.tmp/ai-125-shots/srv.mjs`; it must tap +5 twice), screenshot review.

Exact next action: `bash .tmp/unity-run.sh <ai-125>/unity Logs/recruit.log -executeMethod FirstMatchFixtureVerifier.RunRecruit` (runs only the AI-125 and AI-420 checks), fix what it reports, then one `RunOpeningEconomy`.
