# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-438**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 0 | 0 | 0 | 0 |
| Next | 11 | 4 | 7 | 0 |
| Later | 11 | 3 | 4 | 4 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 9 | 3 | 5 | 1 |
| **Total open** | **36** | 12 | 18 | 6 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

## Next

### AI-437 Soldiers stop standing inside each other in a fight (M)

- Player: In a big fight every soldier has its own spot, so you can see how many there are.
- Left: Found in AI-425. In 192 scripted fights per version, 44 percent of standing attackers shared a cell with a friend before AI-425 and about 54 percent after; the drawing fans them out (AI-397), but 21 percent stay more than half covered in the Hall scene. Letting friends re-choose a cell was tried (9ffac837, ecbeb2a9): not less stacking, less fair between the seats. A path rule that avoids cells where a friend stands and fights is needed, in both simulations, with a stable snapshot of who stands. Lab program: .tmp/coordinator/lab.
- Depends on: AI-425

### AI-436 Damage stays on a building under construction (S)

- Player: Attacking a building while it is being built really hurts it, and can stop it.
- Left: Found while testing AI-425. BuildTick sets hp from the build progress every tick (FirstMatchSimulation.cs, and BuildRules.cs in Quantum), so all damage heals at once while a worker builds. Phaser only adds the health of the new step (src/server/match.ts:1329). Port that rule to both simulations; expects new pins, parity and goldens.
- Depends on: AI-425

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
- Left: User request 2026-12-24; the first part of AI-306. The logic is done by Codex (bd4152e7, type-checked only); the buttons are being built on c/ai-432-build-flow.
- Depends on: AI-432

### AI-435 Workers walk through your own buildings (M)

- Player: Workers never get trapped between buildings; soldiers still have to walk around.
- Left: User request 2026-12-24. Done by Codex (222b37f2, .NET fixture green); stacked with AI-270, AI-400f and AI-425 at 198fe38c, 38 of 38 parity scripts equal; goldens and the Unity fixture are running. Only workers, only their own side's buildings and foundations, never enemy ones; no standing still inside. Both simulations, parity and goldens.
- Depends on: AI-425

### AI-429 Full match information online (M)

- Player: Online you see hero XP and level, finished research, wall and tower upgrades and the match numbers on the result page.
- Left: Done by Codex (c749cee0); in one gate run with AI-425 and AI-435 at 6ca50b2f (.tmp/ai-270). AI-424 copies hero XP, research and wall and tower upgrades into the online view; check them in a two-client match. Still 0 online: trained, built, killed and lost on the result page, because Quantum keeps no statistics. Offline still draws arrows from shooters hidden in the fog.
- Depends on: AI-270, AI-424

### AI-427 Small screen and placement fixes (S)

- Player: The minimap is big enough to order on, texts are whole and new buildings are not lost behind tall ones.
- Left: Points 1 and 4 are live (449d30ec): the minimap widens while an order is armed, crowded units step aside. Points 2 and 3 (wall instruction cut off at 412x915, a building placed behind a taller one) go with AI-432 on c/ai-432-build-flow. The wider map covers land while an order is armed; ask the user after a playtest.
- Depends on: None

### AI-425 Neither seat strikes first (M)

- Player: Both players have the same chance in an even fight.
- Left: Code done by Codex on codex/ai-425-seat-order (178cee9a), measured in the dotnet oracle: 15 of 15 fights end and seat order no longer matters. Left for Claude after AI-270: Unity fixture, world parity, goldens and new pins. First Land still gives seat 0 one more Blade; keep it off the online map list or make it even.
- Depends on: AI-270

### AI-398 Computer attacks in waves, not singles (S)

- Player: Normal and Hard send real attacks instead of a unit every few seconds.
- Left: Raid reserves follow one by one, so the wave counter never grows (ai-390, FirstMatchComputer.cs raid code). Fixing it makes Normal harder, so retune with it.
- Depends on: AI-401 verdict preferred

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
- Left: Parts a to f are live (398d50d8): walls, settlements, ships, harbors, the last units, projectiles, effects, building fire and carried loads. Open: Undead Crypt and Graveyard roofs and the Elf portrait (ai-367-art 6c-6d), cliffs, First Land forest paint against concealment (ai-295 N-5), north-south walls that read as separate posts, and wall damage that is hard to see on a phone. The effects of Orc, Dwarf, Elf and Undead have not been looked at in screenshots.
- Depends on: AI-402

### AI-306 Army groups and troop shortcuts (L)

- Player: Pick all troops, one unit type or a saved group with one tap, and top a group back up.
- Left: No troop bar, groups or replenish. Group rally comes with it.
- Depends on: None
- Merges: AI-126, AI-139

### AI-272 Online rematch (S)

- Player: Play the same opponent again with sides swapped.
- Left: With Codex on codex/ai-272-rematch.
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
