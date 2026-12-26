# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-461**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 0 | 0 | 0 | 0 |
| Next | 7 | 0 | 6 | 1 |
| Later | 10 | 1 | 4 | 5 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 9 | 3 | 5 | 1 |
| **Total open** | **31** | 6 | 17 | 8 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

## Next

### AI-460 A calmer screen with larger buttons (M)

- Player: One message line, slimmer panels, buttons of 48 px
- Left: Proposal 6 of score-improvement-plan.md. After AI-458, same files
- Depends on: AI-458

### AI-459 A hero from the start, chosen in the main menu (L)

- Player: You pick a hero with your race and start every match with it
- Left: User decision 2026-12-26: all matches, full price to replace a dead hero. Proposals 16 and 7 (room in the starting population). In progress on c/ai-459-start-hero
- Depends on: None

### AI-458 Quick wins from the review (M)

- Player: Soldiers first in RECRUIT, a useful in-match menu that pauses solo, a new player starts on Easy
- Left: Proposals 1, 2 and 3 of score-improvement-plan.md; done together with AI-457. In progress on c/ai-458-quick-wins
- Depends on: None

### AI-455 A fight you can follow (M)

- Player: You see who fights whom, who is hit and who dies
- Left: Named by three of four reviewers. Drawing first: lunge, hit flash, death, spacing, less enemy tint; builds on AI-397 and AI-437. Longer fights are a rules choice for the user
- Depends on: None

### AI-454 Soldiers return to their order after a short chase (M)

- Player: An army on attack-move does not follow raiders back across the map
- Left: Seen once in the new player review (68-after.png): 35 tiles back without an order. Reproduce, then a leash in both simulations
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

### AI-457 A result worth playing for (S)

- Player: The end screen shows match time and personal best
- Left: New player review: reward 3
- Depends on: None

### AI-456 Terrain pass (L)

- Player: Sharper varied ground, ridges that are not a grid of one rock, a landmark per map
- Left: Lowest art score (3). See review-20261225-art.md
- Depends on: None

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
- Left: Parts a to f are live (398d50d8): walls, settlements, ships, harbors, the last units, projectiles, effects, building fire and carried loads. North-south walls and wall damage are live (0725402f). The Undead roofs, the Elf hall portrait and cliffs were checked and need nothing (ai-400h-roofs.md). Open: First Land forest paint against concealment (ai-295 N-5), and north-south walls under construction still look like posts.
- Depends on: AI-402

### AI-306 Army groups and troop shortcuts (L)

- Player: Pick all troops, one unit type or a saved group with one tap, and top a group back up.
- Left: Saved groups are live (AI-434). A tap on a troop portrait picks that kind (live 0725402f). Left: the whole army back in one tap (now DESELECT, then Army), a target preview on press, replenish and group rally. Unbuilt Codex draft of the preview in .tmp/codex-ai-306-unity (uncommitted; keep until used).
- Depends on: None
- Merges: AI-126, AI-139

### AI-052 Openings and mixed armies worth choosing (M)

- Player: Scouting and army mix change what you should do.
- Left: Measured 2026-12-25 (ai-052-openings.md, lab on c/ai-052-openings): basic melee is never beaten at equal cost and early attacks won 4 of 320. Partial numbers found for Human, Orc and Dwarf; none yet for Elf and Undead; the race against race table is not run. The user decides before any rule number changes.
- Depends on: AI-145
- Merges: AI-061

### AI-301 Choose your hero loadout (L)

- Player: Set your hero's skills before a match, also online.
- Left: Data, validation and profile store are merged (98d52ea); Twelve of twenty Human and Orc skills have rules in both simulations (live f9a027c3, off without a loadout; ai-301d-skills.md). Eight wait for numbers: cast ranges for 27, 28, 29, 35, 38, 39, the slow of 22, and what disengages means for 37. Then picker (301g), learn and cast buttons (301i) and room handshake (301e). User decisions later: what the Standard kit contains, and rank 2 numbers.
- Depends on: AI-270

### AI-107 Practice lessons (L)

- Player: New players can learn gather, build, attack and heroes without losing a match.
- Left: No lessons; only the how-to sheet. No farm hints or banners (user rule).
- Depends on: AI-050
- Merges: AI-166

### AI-136 Computer personalities (offline and campaign) (M)

- Player: Offline opponents play visibly different styles you can pick.
- Left: Only the hero kind differs today; do the AI-297 ruling (explicit strategy setting), then rush, defensive, counter and expansion behaviour. Unbuilt, untested Codex draft in .tmp/codex-ai-297-unity (uncommitted, no longer applies cleanly; keep until used).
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
