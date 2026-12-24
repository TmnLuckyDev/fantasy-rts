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

## Evidence (2026-12-24)

- Full `RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `recruit_sheet=1 unit_names=1 army_rally=1`, on the tree with AI-408 and AI-426 merged (a941220f). Pins: 732 lines, no difference from `.tmp/pins-current.txt`.
- After that run: AI-396 was merged (581573ae) and the button-height fix added (e8b12a6a). Both are in the Web build; `RunRecruit` passed again on e8b12a6a. The full fixture was not repeated.
- Web build of e8b12a6a's content: `AI018_WEBGL_BUILD_SUCCEEDED` bytes=19430578; SHA-256 Web.wasm.unityweb 3171004c03e4a0e645a5530e6e8958058fbf2ad544132310b0bc98ed4639a9c5, Web.data.unityweb 5b5655a3aa40476555195f528a8e6e90189822f6c587f2ef1a7dcd7e4795a145.
- Emulated touch, Chromium 412x915, Easy, Human (screenshots in `.tmp/ai-125-shots`, main checkout). The drive was on the build before the button fix:
  - 03: locked rows with "Needs Barracks" / "Needs Archery Range".
  - 04: one tap on +5 Peasant at population 9/10 queued 1, two-line message "1 of 5 Peasants queued" / "Population full".
  - 13: one tap on +5 Footman queued 5 (3 and 2 over two Barracks); 14: drag scrolls and buys nothing.
  - 16, 17: army rally armed and set; an Archery Range finished later got it (`AI420_RALLY new buildings=1`); its first Archer walked from (8,13) to the moved rally (3,10) (26, 28).
  - 36 to 39: the rally survived a page reload and Resume; CLEAR RALLY removed it.
- Unit names at 360 wide, on the rebuilt player: Dwarf Hall card, "Tunnel Pathfinder" on two lines with its price fully visible (34). Before the fix (33) the price was cut off.

## Not verified / weak

- No physical phone, no online match (orders use the existing online submit path; the army rally's online behaviour was not driven).
- Only the Human sheet and the Dwarf Hall card were looked at; the other races' names are covered by the measuring check only.
- The army rally is client state. Online it is saved and applied by the local client only.
- The local `ai-004-first-unity-match` moved on during the work (AI-414, AI-423, AI-424). A trial merge has one conflict, the `var autoKeys` line in `FirstMatchFixtureVerifier.cs`: take theirs and add `VerifyRecruit(autoKeys); VerifyArmyRally(autoKeys);` before the trailing comment (after it they are silently skipped).
