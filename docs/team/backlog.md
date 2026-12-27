# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-482**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 0 | 0 | 0 | 0 |
| Next | 12 | 2 | 9 | 1 |
| Later | 8 | 0 | 4 | 4 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 9 | 3 | 5 | 1 |
| **Total open** | **34** | 7 | 20 | 7 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

## Next

### AI-481 Come back into an online match (L)

- Player: A reload or a locked phone no longer costs the match.
- Left: Codex designs it and builds the parts that need no network (codex/ai-481-rejoin).
- Depends on: AI-470

### AI-480 A main building that can hold out (M)

- Player: Your base gives light fire at attackers and stands longer, and Orc Ogres hit two enemies at once.
- Left: Approved by the user 2026-12-27: hall shot 7 damage within 3 cells once a second, hall 1500 to 2000 hit points for all races (the user asked for more; 2250 was measured and left quick attacks 2 of 40 wins against 8 today, 2000 leaves 6), Ogre cleave 20 percent. Codex builds it after AI-301d2 (.tmp/codex-ai-425, codex/ai-480-hall-ogre). Then gate-full, new room version ai480-1.
- Depends on: None

### AI-479 Pick map and opponent from a list (S)

- Player: You see all maps and opponents at once instead of tapping through them.
- Left: Step 8 of review-20261227-overall.md (menus 6). After AI-472 and AI-473, which change the same menu.
- Depends on: None

### AI-478 Less black at the start (S)

- Player: The match opens on a view full of land, and the fog looks painted instead of dead black.
- Left: Step 7 of review-20261227-overall.md (terrain 4). After AI-468, which works in the same files. Hidden mines and forest must stay hidden. Together with the findings of codex-review-20261227d.md (rock still readable, classic art gives away mines, a room whose host has left). Agent running (.tmp/ai-424, c/ai-478-fog).
- Depends on: None

### AI-477 Know your troops by their shape (M)

- Player: You see at a glance who is swordsman, pikeman and archer, also from behind.
- Left: Step 5 of review-20261227-overall.md (units 5). Needs new bakes with the art pipeline in .tmp/ai-424/art.
- Depends on: None

### AI-476 Hits you can feel (M)

- Player: Soldiers clearly strike, are hit and fall, and the hero's skill looks powerful.
- Left: Step 6 of review-20261227-overall.md (combat effects 4). Lunge, flash and fall exist since AI-455 but reviewers do not notice them; painted units have no lunge. After AI-469, drawing only. Agent running (.tmp/ai-400f, c/ai-476-hits).
- Depends on: None

### AI-475 A big map you can use and calm messages (M)

- Player: The big map shows your explored land large, never leaves you in the dark, and messages no longer pile up.
- Left: Steps 1 to 3 of review-20261227-overall.md (camera and minimap 4, crowding 5), a tap on a recruit row trains one, and one resume button in the menu. Agent running (.tmp/ai-410, c/ai-475-map-messages).
- Depends on: None

### AI-473 Easier to read and play for everyone (M)

- Player: Larger text, colours that a colour-blind player can tell apart, calmer effects and a volume you can set, also in a match.
- Left: Accessibility scored 3 in the review of 2026-12-25. Everything is optional and off by default. Agent running (.tmp/ai-419, c/ai-473-comfort).
- Depends on: None

### AI-472 A reason to play again (M)

- Player: After a match you see what you achieved and what to try next, and the menu remembers it.
- Left: Reward scored 3 and play again 4 in the review of 2026-12-25; since then only match time and personal best were added. Medals and a next goal, kept on the device, no money and no ads. Agent running (.tmp/ai-400d, c/ai-472-rewards).
- Depends on: None

### AI-470 Online matches that survive trouble (M)

- Player: When the network drops or the other player leaves, you see what happened and are never stuck.
- Left: On main since 2026-12-27 (gate m470b green, room version ai470-1; ai-470-connection.md): room errors, a banner when the connection stalls, leaving a dead match, no result on a mismatch, a limit when the other player leaves during the start. Tried with two browsers. Left: coming back into a match after a reload or a locked phone (L). A room whose host has left is fixed in AI-478.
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
- Left: Data, validation and profile store are merged (98d52ea); Twelve of twenty Human and Orc skills have rules in both simulations (live f9a027c3, off without a loadout; ai-301d-skills.md). Eight wait for numbers: cast ranges for 27, 28, 29, 35, 38, 39, the slow of 22, and what disengages means for 37. Codex proposes a value for each, a Standard kit and rank 2 in ai-301-numbers-proposal.md. The user approved the eight numbers on 2026-12-27; Codex builds the rules (301d2). The Standard kit and rank 2 are not yet shown to the user. Then picker (301g), learn and cast buttons (301i) and room handshake (301e). User decisions later: what the Standard kit contains, and rank 2 numbers.
- Depends on: AI-270

### AI-107 Practice lessons (L)

- Player: New players can learn gather, build, attack and heroes without losing a match.
- Left: AI-107a (map and scenario) is on main. AI-107b (guidance) and AI-107c (completion and exit) are built and read on codex/ai-107b-goals, not merged. Then AI-107d the menu offer, after AI-472, AI-473 and AI-475, and AI-107e the check on a small screen. Design: ai-107-practice-design.md.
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
