# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-516**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 15 | 7 | 8 | 0 |
| Next | 6 | 1 | 5 | 0 |
| Later | 12 | 4 | 5 | 3 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 9 | 3 | 5 | 1 |
| **Total open** | **47** | 17 | 25 | 5 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

### AI-514 Result buttons that stay put, and a word when your hero falls (S)

- Player: A double tap on REMATCH no longer throws you out, and you are told when your hero dies and how to get it back.
- Left: The three-match report AI-507: result buttons never move after REMATCH; the reason shows under VICTORY also when the opponent left; one message when your own hero falls; a tap where a skill button has just gone gives no order; a rematch says when your colour has changed.
- Depends on: None

### AI-511 Every page checked as a real phone shows it (S)

- Player: Buttons and texts have the right size on your phone, not only in our pictures.
- Left: The medal button was half as wide on sharp screens, unseen because pictures were taken at sharpness 1. Go through every page at 2 and 3 and fix what differs. Starts when batch5 is built.
- Depends on: None

### AI-510 Six faults from the review (S)

- Player: New soldiers never give away an enemy you cannot see, and five smaller faults are gone.
- Left: docs/team/codex-review-20261229b.md: muster and unseen enemies, launch logging, full muster area, Counter timer, AUTO over the repair text, small map shrinking. Agent running (.tmp/ai-410, c/ai-510-review-fixes).
- Depends on: AI-497

### AI-509 Invite a friend with a link (S)

- Player: Tap SHARE, your friend taps the link and stands in your room. No code to type.
- Left: Friends only, as decided (D-256-01). The code still works. Agent running (.tmp/ai-400d, c/ai-509-invite-link).
- Depends on: AI-490

### AI-507 A whole online match judged from start to end (M)

- Player: Playing a friend feels as good as playing the computer.
- Left: Player against player scored 4 because only the lobby was seen. After batch5 is built: two browsers play one match on a local server, from room code to rematch; score, pictures and the three best fixes.
- Depends on: None

### AI-506 Human, Dwarf and Undead buildings told apart (M)

- Player: You know a Human or Dwarf building by its shape too.
- Left: After AI-500: Human hall, barracks and stables differ mostly by size; Dwarf range, smithy and barracks are the same block. Agent running (.tmp/ai-424, c/ai-506-outlines-2).
- Depends on: AI-500

### AI-501 Easy waits longer before your hall (S)

- Player: A new player has more time before the computer goes for the hall.
- Left: User yes 2026-12-29. Easy only; Normal and Hard unchanged. Codex queue.
- Depends on: None

### AI-502 Keep training (M)

- Player: A switch makes a building go on training the same soldier until you turn it off.
- Left: User yes 2026-12-29. Both simulations, save, online. Agent running (.tmp/ai-400d, c/ai-502-keep-training).
- Depends on: None

### AI-503 Soldiers have mild strengths against each other (M)

- Player: Choosing the right soldiers helps, but numbers and control still matter more.
- Left: The user approved the table on 2026-12-29 (Pikeman +5 %, Cleaver +15 %, Hammerguard +15 %, Thorn Guard +35 % against close troops, Undead none). Joined in `int/batch6` with room version b6-1; needs the full gate and a live online match.
- Depends on: AI-493

### AI-496 The small map always shows where you are (S)

- Player: At the enemy's base the small map shows that land and your view frame.
- Left: F1 of the review, seen in 4 pictures (84 to 87). Agent running (.tmp/ai-416, c/ai-496-small-map).
- Depends on: None

### AI-497 New soldiers find their own place (M)

- Player: Trained soldiers stand free of buildings and of each other, so you can see and pick them.
- Left: Step 3 of the review. Rules in both simulations if needed. Agent running (.tmp/ai-410, c/ai-497-spawn-place).
- Depends on: None

### AI-498 A better first look (S)

- Player: The first view shows your town and army, the title is always there, and workers behind a building show as a clear mark.
- Left: Steps 4, 5 and 6 of the review (F2, F3, F6, F7). Agent running (.tmp/ai-404, c/ai-498-first-look).
- Depends on: None

### AI-499 Weapons swing and soldiers fall (M)

- Player: In a fight you see blows land and who dies.
- Left: Step 2 of the review: combat effects and clarity in fights score 4. Starts after AI-494, same files.
- Depends on: AI-494

### AI-500 Farm, barracks and hall have their own outlines (M)

- Player: You know a building by its shape at a glance, for every race.
- Left: Step 10 of review-20261229-overall.md, starting with Orc. Bake first, import later. Agent running (.tmp/ai-424, c/ai-500-outlines).
- Depends on: None

### AI-489 A match starts faster (M)

- Player: Less waiting from PLAY NOW to the first order.
- Left: The sharper ground of AI-456 made match start longer. Measure first, then remove the largest cost without changing the picture. No art on demand. Agent running (.tmp/ai-415, c/ai-489-match-start).
- Depends on: None

## Next

### AI-515 Choose your hero in the room (M)

- Player: The friend who joins sees which race and hero they get, and can choose.
- Left: The room page shows your own race, hero card and HERO SKILLS for that race, locked by READY (AI-507, improvement 2). Starts when AI-511 has let go of the online page.
- Depends on: AI-511

### AI-513 Big fights and corners read clearly (S)

- Player: You see who strikes in a crowd of 40, and no dark strip under a town in a corner.
- Left: The swing trail is pale in 20 against 20 heaps, and a dark strip shows under towns in a map corner (both noted in the AI-498 and AI-499 reports).
- Depends on: None

### AI-512 The last block-shaped buildings get their own outline (M)

- Player: You know every building at a glance, also the halls.
- Left: Human hall and smithy, Dwarf foundry, Undead Fleshworks and the Elf hall are still blocks with a roof; the Dwarf barracks and Deep Mine icons look alike, and so do Human barracks and Wall. Same method as AI-500 and AI-506.
- Depends on: AI-506

### AI-494 Follow the middle of a big fight (M)

- Player: In a packed fight you can tell your soldiers from the enemy's and see who is winning.
- Left: The centre of a staged 20 against 20 is still a heap (AI-477). Drawing only. Agent running (.tmp/ai-400f, c/ai-494-fight-centre).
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

### AI-508 More skills to choose from (S)

- Player: Every hero has a real choice on the HERO SKILLS page.
- Left: Only eight skills have approved numbers for free choice, so seven of ten heroes have no choice and the Warden has one. The other skills are already played in the Standard kits. Needs the user's yes to offer them in own picks too.
- Depends on: AI-301g

### AI-504 Matches with a second half (M)

- Player: A match lasts long enough for bigger units and a comeback, without softer waves.
- Left: AI-493: against the computer a match has a median of 3.8 minutes and few reach 10. Proposals with measurements only; the user decides. Codex queue 2026-12-29.
- Depends on: AI-493

### AI-505 Tests that finish sooner (S)

- Player: New versions reach you faster.
- Left: The whole fixture and its queue are the slowest step. Find the slow methods and speed them up without testing less. Codex queue 2026-12-29.
- Depends on: None

### AI-492 Big fights cost less on a phone (M)

- Player: Large fights late in a match stay smooth and use less battery.
- Left: Measure what the rules cost per tick in late matches, remove the largest costs, identical results. Codex queue 2026-12-29.
- Depends on: None

### AI-491 Old saved matches keep working (S)

- Player: A match saved before an update can be continued after it.
- Left: Saves from the live version and from every rules step since must load and play on in the newest version. Codex queue 2026-12-29.
- Depends on: None

### AI-490 Rooms are private from the first one (S)

- Player: A room you make with a code never shows up for strangers, also the first one.
- Left: Seen in AI-482: the first room of a session is still listed as visible. Codex queue 2026-12-29; the coordinator tests it live.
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
