# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-436**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 0 | 0 | 0 | 0 |
| Next | 15 | 6 | 9 | 0 |
| Later | 11 | 3 | 4 | 4 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 9 | 3 | 5 | 1 |
| **Total open** | **40** | 14 | 20 | 6 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

## Next

### AI-431 Hidden enemy base and a map in colour (M)

- Player: The enemy base is not on the map before you have scouted it, and the maps show explored land in colour.
- Left: User request 2026-12-24. Red square, goal arrow and enemy Hall HP bar must not reveal the base first. On c/ai-427-small-screens together with the bigger minimap.
- Depends on: None

### AI-432 See the building before it stands (M)

- Player: Tap a building to read about it, press BUILD, and see a transparent silhouette under your finger; it is placed when you lift, with no second tap. STOP BUILDING is higher up and easy to see.
- Left: User request 2026-12-24; replaces the rule that one tap in the list picks. On c/ai-432-build-flow.
- Depends on: None

### AI-433 Deselect button, fewer buttons on screen (S)

- Player: One clear button drops the selection; FOLLOW and CENTRE are gone.
- Left: User request 2026-12-24. On c/ai-432-build-flow.
- Depends on: None

### AI-434 Army groups 1 to 4 (M)

- Player: Mark troops, make them group 1, 2, 3 or 4, and get them back with one tap.
- Left: User request 2026-12-24; the first part of AI-306. Codex does the group logic and fixture on codex/ai-434-groups, Claude the buttons in the row where FOLLOW and CENTRE were.
- Depends on: AI-432

### AI-435 Workers walk through your own buildings (M)

- Player: Workers never get trapped between buildings; soldiers still have to walk around.
- Left: User request 2026-12-24. With Codex on codex/ai-435-workers-pass, on top of AI-425. Only workers, only their own side's buildings and foundations, never enemy ones; no standing still inside. Both simulations, parity and goldens.
- Depends on: AI-425

### AI-429 Full match information online (M)

- Player: Online you see hero XP and level, finished research, wall and tower upgrades and the match numbers on the result page.
- Left: AI-424 copies hero XP, research and wall and tower upgrades into the online view; check them in a two-client match. Still 0 online: trained, built, killed and lost on the result page, because Quantum keeps no statistics. Offline still draws arrows from shooters hidden in the fog.
- Depends on: AI-270, AI-424

### AI-428 Match settings work on every map (S)

- Player: Your own starting resources and population limit are used on the map you play.
- Left: Done on codex/ai-428-match-settings (778daa1b), in the release test. Found in AI-168 and confirmed: FirstMatchFlow.StartSettings takes only the Hall tiers from the edited settings unless the map is First Land, so on Ashford the bank and cap are saved but ignored.
- Depends on: None

### AI-427 Small screen and placement fixes (S)

- Player: The minimap is big enough to order on, texts are whole and new buildings are not lost behind tall ones.
- Left: Running on c/ai-427-small-screens. From AI-422: the floating minimap is very small to order on at 360x640; the wall instruction is cut off at 412x915 while LAST ATTACK shows; a building placed just behind a taller one is nearly invisible; crowded units of one kind still merge into a blob.
- Depends on: None

### AI-425 Neither seat strikes first (M)

- Player: Both players have the same chance in an even fight.
- Left: Code done by Codex on codex/ai-425-seat-order (178cee9a), measured in the dotnet oracle: 15 of 15 fights end and seat order no longer matters. Left for Claude after AI-270: Unity fixture, world parity, goldens and new pins. First Land still gives seat 0 one more Blade; keep it off the online map list or make it even.
- Depends on: AI-270

### AI-125 One production sheet (M)

- Player: Train and upgrade from anywhere without finding each building.
- Left: Done on c/ai-125-recruit-sheet (eb864358), in the release test. User choice 2026-12-23 (AI-403 idea 3): a RECRUIT button on the empty-selection card opens one half-height sheet with every trainable unit, +1/+5, cost, queue and why a unit is locked. Earlier text: x1/x5 and per-building queue exist; no cross-building sheet.
- Depends on: None

### AI-420 One rally point for the army (S)

- Player: Every new soldier gathers where the army is, with one tap.
- Left: Done with AI-125, in the release test. User choice 2026-12-23 (AI-403 idea 6). 'Rally here' on the army card sets the rally of every military building, present and future, with one flag. Workers are never affected.
- Depends on: AI-125

### AI-270 Online match menu and identity (M)

- Player: Online you can surrender, never pause your opponent, see who you face and the match clock, and learn why the match ended.
- Left: Running on c/ai-270-online-menu. Also check the AI-251 fog with two real clients (scouting, hidden units, minimap). Opponent-left result exists. No surrender, pause is still passed to the session (Quantum.cs:76), no reconnect, AI-275 branch checkpoint f42b8198 unmerged. First Land starts 2 soldiers against 1 (ai-253a): do not offer it online or make it even.
- Depends on: AI-251 first (same files)
- Merges: AI-167c, AI-275

### AI-398 Computer attacks in waves, not singles (S)

- Player: Normal and Hard send real attacks instead of a unit every few seconds.
- Left: Raid reserves follow one by one, so the wave counter never grows (ai-390, FirstMatchComputer.cs raid code). Fixing it makes Normal harder, so retune with it.
- Depends on: AI-401 verdict preferred

### AI-045 Visible hero and caster abilities (S)

- Player: You see when War Cry, Arrow Storm, Mend and the other abilities fire and who they hit.
- Left: Running on c/ai-400f-effects-import. No ability effects in FirstMatchCombatFx.cs. Selection, order and hit effects are done.
- Depends on: None
- Merges: AI-057, AI-058

### AI-145 Quality gate on one frozen build (M)

- Player: A match that both looks and feels right, confirmed before new content is added.
- Left: Gameplay-expert and art-director verdicts on the same build, plus one full journey run (menu, save, reopen, resume, victory, play again).
- Depends on: AI-393, AI-402, AI-397
- Merges: AI-020, AI-021, AI-046, AI-103

## Later

### AI-430 One order across water (M)

- Player: Send troops over water with one order; the game picks a ship, loads, sails and unloads, and mixed groups of ships and soldiers can move together.
- Left: Found in AI-168: Board and Unload are separate orders and a mixed move is refused. Useful only with island maps (AI-163).
- Depends on: AI-163

### AI-413 Ground taps beside a crowd (S)

- Player: A move order next to your own soldiers is a move order, not a new selection.
- Left: In a dense group 1321 of 3048 bare-ground taps select a soldier through the 1.6-cell foot radius (AI-411, measured in the editor, not new). Now that every drawn pixel is tappable the radius may shrink. Try it on a real phone before and after.
- Depends on: A phone test

### AI-412 Palette textures for the painted art (M)

- Player: The game needs even less memory on old phones.
- Left: All 97 colour atlases have at most 48 visible colours, so an R8 index plus a palette is lossless and saves about 36 MiB for Human against Orc (AI-407, calculated). Needs shader, importer, tap test, portrait and placement ghost work. Do it only if a phone test shows memory trouble.
- Depends on: A phone test

### AI-400 Missing art (L)

- Player: Walls, ships and the last Dwarf units look as good as the rest.
- Left: No atlas for walls, ports and ships, Dwarf Siege Cannon and Tunnel Pathfinder (FirstMatchAtlasArt.cs:22,342-346). Also ai-367-art 6c-6d (Undead Crypt/Graveyard roofs, Elf portrait), cliffs, and ai-295 N-5 (First Land forest paint vs concealment). Full classic-art list from AI-402: walls and settlements for all races, harbors, all ships, Human Stables, Orc Scout, Dwarf Tunnel Pathfinder and Siege Cannon, HUD building icons, projectiles, effects and carried tools; the Orc Siege Engine uses Human art. Parts a and b are merged (a647c9b1): painted settlements and walls for all races and Human Stables, chosen by the owner's race. Weak: north-south walls read as separate posts, wall damage is hard to see on a phone. Part c art is finished on c/ai-400c-ships-units (Orc Scout, Orc Siege Engine, two Dwarf units, harbors, ships). Part d, the import and the building icons, is running on c/ai-400d-import. Part e, the painted projectiles and effects, is finished on c/ai-400e-effects; part f, their import together with AI-045, is running on c/ai-400f-effects-import.
- Depends on: AI-402

### AI-306 Army groups and troop shortcuts (L)

- Player: Pick all troops, one unit type or a saved group with one tap, and top a group back up.
- Left: No troop bar, groups or replenish. Group rally comes with it.
- Depends on: None
- Merges: AI-126, AI-139

### AI-272 Online rematch (S)

- Player: Play the same opponent again with sides swapped.
- Left: No online rematch.
- Depends on: AI-270
- Merges: AI-167d

### AI-078 Economy and resource info (S)

- Player: See where your workers are, your income, repair cost and what is left in a deposit.
- Left: Breakdown and repair estimate missing; tapping a deposit without a worker shows nothing.
- Depends on: None
- Merges: AI-113

### AI-052 Openings and mixed armies worth choosing (M)

- Player: Scouting and army mix change what you should do.
- Left: Prove two openings and one counter choice in played matches; adjust balance.
- Depends on: AI-145
- Merges: AI-061

### AI-301 Choose your hero loadout (L)

- Player: Set your hero's skills before a match, also online.
- Left: Data, validation and profile store are merged (98d52ea); picker (301g), skill interpreter, Quantum port and room handshake (301c-e) are not.
- Depends on: AI-270

### AI-107 Practice lessons (L)

- Player: New players can learn gather, build, attack and heroes without losing a match.
- Left: No lessons; only the how-to sheet. No farm hints or banners (user rule).
- Depends on: AI-050
- Merges: AI-166

### AI-136 Computer personalities (offline and campaign) (M)

- Player: Offline opponents play visibly different styles you can pick.
- Left: Only the hero kind differs today; do the AI-297 ruling (explicit strategy setting), then rush, defensive, counter and expansion behaviour.
- Depends on: None
- Merges: AI-297

## Waiting for the user

### AI-011 Real-phone acceptance (M)

- Player: The game is proven to run, read and respond well on a real phone.
- Left: Touch, readability, save, lifecycle, frame time and memory on a Pixel 3 (Android 12); includes jump-camera smoothness, 60 Hz and telemetry capture.
- Depends on: Phone from the user
- Merges: AI-030, AI-100a

### AI-401 Normal difficulty verdict (S)

- Player: Normal feels winnable but not easy.
- Left: You play Normal and say how it went. Proposal kept unapplied in ai-390-easy.md.
- Depends on: User play

### AI-050 First match with new players (M)

- Player: People who never saw the game can play it without help.
- Left: Watch at least three new players, then fix the biggest shared problem (no farm hints, no raid banner).
- Depends on: Three testers from the user
- Merges: AI-051, AI-055

### AI-131 Town Hall tiers offline (S)

- Player: Offline matches have the same upgrade path as online: heroes and big units come later.
- Left: Online uses tiers (pvp1v1); the offline default has them off.
- Depends on: User decision

### AI-293 Store release (L)

- Player: Install Ash & Iron from Google Play, later the App Store.
- Left: Plan and privacy policy exist (ai-293 reports); accounts, bundle id, signing, AAB pipeline, store art and closed test are open.
- Depends on: User decisions, ai-293 section 8

## Parked

### AI-157 Large-battle prototype to 1000 units (L)

- Player: Very large battles that stay smooth on a phone.
- Left: ScaleLab v1 only: models, phone ladder, battalion touch control, heroes, phone gate, then URP and skirmish move.
- Depends on: User phone session and go for URP
- Merges: AI-152, AI-153, AI-155, AI-156, AI-158, AI-159

### AI-063 100 against 100 in the real game (M)

- Player: Large fights in the normal game run well after long play.
- Left: 32/64/100 load ladder and Pixel 3 stress run.
- Depends on: AI-011, AI-157
- Merges: AI-031

### AI-163 Island maps and naval opponent (M)

- Player: Fight over water on Shattered Isles.
- Left: Map missing; computer ignores ports. Ships and transports work.
- Depends on: AI-400 for ship art

### AI-121 Time limit and Control Points (M)

- Player: A second way to win and matches with a fixed length.
- Left: Not implemented.
- Depends on: None

### AI-173 Choose resource site counts (S)

- Player: Set how many gold, wood and stone sites a map has.
- Left: Setting not supported.
- Depends on: None

### AI-124 Formations (M)

- Player: Line, compact and spread your army.
- Left: Not implemented.
- Depends on: AI-397

### AI-140 Finer unit speeds (S)

- Player: Archers a bit slower than Footmen, as in the reference.
- Left: Both take 9 ticks per cell today; needs sub-cell movement.
- Depends on: None

### AI-142 Edge scrolling on PC (S)

- Player: Move the camera by pushing the mouse to the edge.
- Left: Only this part is missing.
- Depends on: None

### AI-167e Find an opponent online (M)

- Player: Play a stranger without sharing a room code.
- Left: Unranked matchmaking on Quantum with cancel.
- Depends on: AI-270, AI-293
