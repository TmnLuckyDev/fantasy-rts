# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-545**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 5 | 2 | 3 | 0 |
| Next | 18 | 9 | 9 | 0 |
| Later | 15 | 4 | 7 | 4 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 9 | 3 | 5 | 1 |
| **Total open** | **52** | 20 | 26 | 6 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

### AI-522 Mission data and evaluator (M)

- Player: Missions have goals, events and dialogue.
- Left: See ai-520b-campaign-system.md; offline engine only.
- Depends on: None

### AI-521 Map tool and the first campaign map (S)

- Player: Mission 1 has its own place.
- Left: Checksum, reachability and preview for hand-made maps; loading of c1- maps outside the skirmish list; the map of mission 1. Waits for the story (520a).
- Depends on: AI-520

### AI-520 Human campaign: story and mission system (M)

- Player: A story campaign with a hero: missions where buildings slowly open up.
- Left: The user asked for it on 2026-12-29: Humans first, unique maps and the existing ones, original story. 520a story and missions, 520b mission system; then the user sees the story in Danish and the build cards follow.
- Depends on: None

### AI-511 Every page checked as a real phone shows it (S)

- Player: Buttons and texts have the right size on your phone, not only in our pictures.
- Left: The medal button was half as wide on sharp screens, unseen because pictures were taken at sharpness 1. Go through every page at 2 and 3 and fix what differs. Starts when batch5 is built.
- Depends on: None

### AI-503 Soldiers have mild strengths against each other (M)

- Player: Choosing the right soldiers helps, but numbers and control still matter more.
- Left: The user approved the table on 2026-12-29 (Pikeman +5 %, Cleaver +15 %, Hammerguard +15 %, Thorn Guard +35 % against close troops, Undead none). Joined in `int/batch6` with room version b6-1; needs the full gate and a live online match.
- Depends on: AI-493

## Next

### AI-543 Map for campaign mission 6 (S)

- Player: A secret mine under the hill.
- Left: Codex queue.
- Depends on: AI-521

### AI-544 Map for campaign mission 7 (S)

- Player: A strait with islands, ships and a beacon.
- Left: Codex queue.
- Depends on: AI-521

### AI-542 Campaign mission 3: Smoke at Ashford (M)

- Player: Your first base in the campaign.
- Left: Claude agent running (c/ai-542-mission-three).
- Depends on: AI-527

### AI-541 Scenery for the campaign maps (M)

- Player: The village has a real bell tower, the raiders a camp with fire and tents.
- Left: Claude agent running (c/ai-541-campaign-props).
- Depends on: AI-521

### AI-532 Map for campaign mission 2 (S)

- Player: A marsh with reeds, causeways and three camps.
- Left: Codex queue.
- Depends on: AI-521

### AI-535 Rank 2 of the hero skills (M)

- Player: A hero can make a learned skill better.
- Left: Twelve numbers approved 2026-12-29. Claude agent running (c/ai-535-rank2).
- Depends on: AI-518

### AI-536 Faults from code review 30 (S)

- Player: A way out of the result page in low windows, invite links in an open page, quiet logs, unseen walls stay unseen.
- Left: Codex queue.
- Depends on: AI-517

### AI-537 Talk scenes, named people and finds (M)

- Player: Each mission opens and closes with people talking, with camera and portraits.
- Left: Claude agent running (c/ai-537-talk-scenes).
- Depends on: AI-525

### AI-526 Mission 1 playable from the menu (S)

- Player: The first mission from start to end.
- Left: Milestone 1.
- Depends on: AI-521, AI-523, AI-524, AI-525

### AI-525 Goals and dialogue in a mission (M)

- Player: You see your goal and what people say, also without a base.
- Left: Goal line, dialogue box, menu items, HUD without a headquarters (pictures of that first).
- Depends on: AI-522

### AI-524 Campaign page in the menu (M)

- Player: CAMPAIGN opens a page with the missions.
- Left: Button, 2x4 mission grid, briefing, start and end card, at 320 px too.
- Depends on: AI-522

### AI-523 Campaign save and progress (S)

- Player: A mission does not overwrite your match, and stars are kept.
- Left: Own save slot, mission state in the save, stars and hero experience.
- Depends on: AI-522

### AI-518 One hero at a time, also at sea (S)

- Player: Nobody gets two heroes by hiding one in a ship.
- Left: HasHero does not count a hero aboard a Transport (found by AI-514, not tried). Confirm in a test, then count it in both simulations.
- Depends on: None

### AI-517 Workers do not know about walls you have not seen (S)

- Player: Your workers' path no longer gives away an enemy wall in the dark.
- Left: Found by AI-510: a player's units route around enemy walls they have not seen (old pathing). Measure the cost first; the same rule in both simulations.
- Depends on: None

### AI-516 The next version checked where nobody has looked (S)

- Player: A learned hero skill is still there when you come back after a cut.
- Left: On the joined build after batch6: learn a skill online, reload, come back and cast it; a damaged Barracks with AUTO on at 320 px with large text; the four soldier strengths' text in RECRUIT; the invite link.
- Depends on: None

### AI-515 Choose your hero in the room (M)

- Player: The friend who joins sees which race and hero they get, and can choose.
- Left: The room page shows your own race, hero card and HERO SKILLS for that race, locked by READY (AI-507, improvement 2). Starts when AI-511 has let go of the online page.
- Depends on: AI-511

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

### AI-539 Keepsakes for the campaign hero (M)

- Player: What you find off the road gives your hero a lasting bonus.
- Left: Four permanent bonuses from the optional finds in missions 1, 2, 4 and 7 (AI-534, addition 4). Numbers shown to the user before they go live.
- Depends on: AI-526

### AI-540 Time of day on campaign maps (S)

- Player: Dawn, mist, night and evening set the mood of each mission.
- Left: Soft ground tint per mission, units and rings not tinted (AI-534, addition 5).
- Depends on: AI-526

### AI-530 Missions 2 to 8 (L)

- Player: The whole Human campaign.
- Left: One small card per mission when milestone 1 is played.
- Depends on: AI-527, AI-528, AI-529

### AI-529 The enemy inside a mission (S)

- Player: Enemies with a base and guards that hold their place.
- Left: Computer player in a mission, groups held back.
- Depends on: AI-526

### AI-528 The hero grows through the campaign (S)

- Player: Experience and skills carry over.
- Left: Hero experience between missions, skill slots by mission.
- Depends on: AI-526

### AI-527 Buildings open mission by mission (M)

- Player: New buildings come one after another.
- Left: Allowed build, train and research lists with a lock text.
- Depends on: AI-522

### AI-508 More skills to choose from (S)

- Player: Every hero has a real choice on the HERO SKILLS page.
- Left: Only eight skills have approved numbers for free choice, so seven of ten heroes have no choice and the Warden has one. The other skills are already played in the Standard kits. Needs the user's yes to offer them in own picks too.
- Depends on: AI-301g

### AI-504 Matches with a second half (M)

- Player: A match lasts long enough for bigger units and a comeback, without softer waves.
- Left: AI-493: against the computer a match has a median of 3.8 minutes and few reach 10. Proposals with measurements only; the user decides. Codex queue 2026-12-29.
- Depends on: AI-493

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

### AI-142 Edge scrolling on PC (S)

- Player: Move the camera by pushing the mouse to the edge.
- Left: Only this part is missing.
- Depends on: None

### AI-167e Find an opponent online (M)

- Player: Play a stranger without sharing a room code.
- Left: Unranked matchmaking on Quantum with cancel. Waits: the user chose friends with a room code only for the first version (D-256-01), so ask before starting.
- Depends on: AI-270, AI-293
