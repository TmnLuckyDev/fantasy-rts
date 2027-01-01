# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-591**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 2 | 0 | 2 | 0 |
| Next | 14 | 9 | 5 | 0 |
| Later | 8 | 0 | 4 | 4 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 8 | 2 | 5 | 1 |
| **Total open** | **37** | 13 | 18 | 6 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

### AI-590 Campaign playtest: buttons, SELECT, messages, locked skills (M)

- Player: Every tap on the lower buttons counts; SELECT switches off after choosing; messages sit at the very top beside Menu; locked skills are grey with a padlock.
- Left: User playtest 1 January 2027. Codex does it in one round (codex/ai-590-campaign-playtest), the coordinator checks it and releases.
- Depends on: none

### AI-520 Human campaign: story and mission system (M)

- Player: A story campaign with a hero: missions where buildings slowly open up.
- Left: The user asked for it on 2026-12-29: Humans first, unique maps and the existing ones, original story. 520a story and missions, 520b mission system; then the user sees the story in Danish and the build cards follow.
- Depends on: None

## Next

### AI-589 Mission 6 asks for all villagers (S)

- Player: The mission is won only when the living villagers are out, as the goal says.
- Left: Under the Hill can be won with one villager at the exit while others wait at the rock face (found by AI-551 and AI-585). Count the living ones without making a stall possible.
- Depends on: none

### AI-569 Rooms stand up to broken input (M)

- Player: a friend with an old page or a bad link breaks nothing
- Left: Queued for Codex, lane B.
- Depends on: AI-553

### AI-571 Code nobody calls (S)

- Player: a smaller and simpler game
- Left: Queued for Codex, lane B.
- Depends on: AI-553

### AI-572 Race table after the new soldier strengths (M)

- Player: fairer races
- Left: Queued for Codex, lane A.
- Depends on: AI-553

### AI-574 A short guide for building missions (S)

- Player: more missions sooner
- Left: Queued for Codex, lane A.
- Depends on: AI-553

### AI-575 Independent review: online (S)

- Player: two players always see the same match
- Left: Queued for Codex, lane B.
- Depends on: AI-553

### AI-576 Independent review: what the player touches (S)

- Player: fewer annoyances
- Left: Queued for Codex, lane A.
- Depends on: AI-553

### AI-577 Repair what the two reviews found (S)

- Player: fewer annoyances
- Left: Queued for Codex, lane B.
- Depends on: AI-553

### AI-578 Outline for the next campaign: the Orcs (S)

- Player: a second campaign to look forward to
- Left: Queued for Codex, lane A.
- Depends on: AI-553

### AI-579 Saves stay small in long matches (S)

- Player: long matches keep saving
- Left: Queued for Codex, lane B.
- Depends on: AI-553

### AI-580 Everything together once more (M)

- Player: a version ready for testing
- Left: Queued for Codex, lane A.
- Depends on: AI-553

### AI-516 The next version checked where nobody has looked (S)

- Player: A learned hero skill is still there when you come back after a cut.
- Left: On the joined build after batch6: learn a skill online, reload, come back and cast it; a damaged Barracks with AUTO on at 320 px with large text; the four soldier strengths' text in RECRUIT; the invite link.
- Depends on: None

### AI-449 The computer withstands an early rush (M)

- Player: On Normal and Hard a fast attack with many soldiers no longer wins every time
- Left: Found in AI-445: the Good bot attacks at about tick 3000 and wins 5 of 5. Elf beginners on Normal last 1.5 times as long as before. Wait for the user's playtest of the new computer
- Depends on: User playtest

### AI-437 Soldiers stop standing inside each other in a fight (M)

- Player: In a big fight every soldier has its own spot, so you can see how many there are.
- Left: Found in AI-425. In 192 scripted fights per version, 44 percent of standing attackers shared a cell with a friend before AI-425 and about 54 percent after; the drawing fans them out (AI-397), but 21 percent stay more than half covered in the Hall scene. Letting friends re-choose a cell was tried (9ffac837, ecbeb2a9): not less stacking, less fair between the seats. A path rule that avoids cells where a friend stands and fights is needed, in both simulations, with a stable snapshot of who stands. Lab program: .tmp/coordinator/lab. 2026-12-24: a side-step rule brought sharing from 54 to 21 percent, but the drawn fight twitched, fairness at 10 vs 10 got less even and only 0 to 3 percent more soldiers were visible; reverted, see ai-437-stacking.md. Only worth taking up again together with the drawing.
- Depends on: AI-425

## Later

### AI-538 Portraits for the people of the campaign (M)

- Player: Oda, Tam, Corven, Gorak and the soldiers have faces.
- Left: Original art after the brief in ai-520a-human-campaign.md; until then unit pictures stand in.
- Depends on: AI-537

### AI-530 Missions 2 to 8 (L)

- Player: The whole Human campaign.
- Left: One small card per mission when milestone 1 is played.
- Depends on: AI-527, AI-528, AI-529

### AI-430 One order across water (M)

- Player: Send troops over water with one order; the game picks a ship, loads, sails and unloads, and mixed groups of ships and soldiers can move together.
- Left: Found in AI-168: Board and Unload are separate orders and a mixed move is refused. Useful only with island maps (AI-163).
- Depends on: AI-163

### AI-412 Palette textures for the painted art (M)

- Player: The game needs even less memory on old phones.
- Left: All 97 colour atlases have at most 48 visible colours, so an R8 index plus a palette is lossless and saves about 36 MiB for Human against Orc (AI-407, calculated). Needs shader, importer, tap test, portrait and placement ghost work. Do it only if a phone test shows memory trouble.
- Depends on: A phone test

### AI-400 Missing art (L)

- Player: Walls, ships and the last Dwarf units look as good as the rest.
- Left: All parts are live or on main; the last two (walls under construction, First Land forest) came with AI-487. Close after the user has seen them.
- Depends on: AI-402

### AI-306 Army groups and troop shortcuts (L)

- Player: Pick all troops, one unit type or a saved group with one tap, and top a group back up.
- Left: Saved groups are live (AI-434). A tap on a troop portrait picks that kind (live 0725402f). The target preview on press is on main (2026-12-27, ai-306-target-preview.md). The whole army in one tap and swipe up to add troops to a group are on main (2026-12-27, ai-306-army-select.md). Left, only if the user wants it: automatic replenishing and a group rally point.
- Depends on: None
- Merges: AI-126, AI-139

### AI-052 Openings and mixed armies worth choosing (M)

- Player: Scouting and army mix change what you should do.
- Left: Measured 2026-12-27 with starting heroes (ai-052-race-table.md): bots win 81 to 100 percent with Elf, 8 to 38 percent with Undead, and early attacks won 6 of 320. Undead workers carry 25 since AI-464. Measured again after that (ai-052-after-undead.md): Undead is about even with Human and Orc, still weak against Dwarf and Elf; Elf wins 83 to 96 percent and the chase limit did not change that. Even the largest Elf reduction tried leaves it at 75 to 83 percent, so much of the lead probably comes from the bots. Asked the user: try Elf melee 8 to 9 ticks per step, or play first. Counters measured 2026-12-27 (ai-052-counters-proposal.md): a bonus triangle of 25 to 60 percent does not give every race a real choice and makes some races weaker, so the rules stay. Three smaller ideas measured (ai-052-three-ideas.md): yes recommended for a weak hall shot (7 damage, 3 cells, once a second) and a 20 percent Ogre cleave, no for spears against swords. The user said yes to the first two on 2026-12-27 (AI-480).
- Depends on: AI-145
- Merges: AI-061

### AI-301 Choose your hero loadout (L)

- Player: Set your hero's skills before a match, also online.
- Left: Learn and cast buttons with the approved Standard kit are on main (7d931b59), offline and online, and the computer uses its kit on Normal and Hard. Next: both players' kits in the online room (301e, Codex queue), then a picker (301g), rank 2 numbers shown to the user first (AI-301r2, Codex queue).
- Depends on: AI-270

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

### AI-167e Find an opponent online (M)

- Player: Play a stranger without sharing a room code.
- Left: Unranked matchmaking on Quantum with cancel. Waits: the user chose friends with a room code only for the first version (D-256-01), so ask before starting.
- Depends on: AI-270, AI-293
