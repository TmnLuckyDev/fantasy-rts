# Ash & Iron backlog

Current work only. Finished, obsolete and retired cards, the verdict for every card that was open on 2026-12-23 (AI-394) and all old card texts are in [the archive](backlog-archive.md). Resume state is in [checkpoints](checkpoint.md). Next free ID: **AI-422**.

## Summary (2026-12-23)

| Group | Cards | S | M | L |
| --- | --- | --- | --- | --- |
| Now | 0 | 0 | 0 | 0 |
| Next | 14 | 9 | 5 | 0 |
| Later | 14 | 7 | 3 | 4 |
| Waiting for the user | 5 | 2 | 2 | 1 |
| Parked | 10 | 3 | 6 | 1 |
| **Total open** | **43** | 21 | 16 | 6 |

Sizes: S is one short agent card, M one full card, L several cards. Cards are listed in priority order. Add a card here when it is found; move it to the archive with its evidence when it is done.

## Now

## Next

### AI-421 Gold worker keeps its painted look at the mine (S)

- Player: A worker leaving the gold mine no longer flickers to an old picture.
- Left: Running on c/ai-400d-import. Found in AI-415: WorkerMotion.Paint skips the atlas during the fade.
- Depends on: None

### AI-416 Walls build when you let go (S)

- Player: Drag a wall and lift the finger: it is built.
- Left: Running on c/ai-416-touch-orders. User decision 2026-12-23: no CONFIRM. A clear way to abandon a drag must remain, because a wrong drag costs stone.
- Depends on: None

### AI-417 Orders on the map (S)

- Player: Tap the map to send the army there.
- Left: Running on c/ai-416-touch-orders. User choice 2026-12-23 (AI-403 idea 1). While Move or Attack Move is armed, a tap on either minimap or the large map orders the selection there with a ping; unarmed taps still move the camera.
- Depends on: None

### AI-418 Hold and drag selects a box (S)

- Player: The help text says what your finger does, and hold-then-drag draws a selection box.
- Left: Running on c/ai-416-touch-orders. User choice 2026-12-23 (AI-403 idea 4). Correct the status line and HOW TO PLAY; plain drag still pans.
- Depends on: None

### AI-125 One production sheet (M)

- Player: Train and upgrade from anywhere without finding each building.
- Left: User choice 2026-12-23 (AI-403 idea 3): a RECRUIT button on the empty-selection card opens one half-height sheet with every trainable unit, +1/+5, cost, queue and why a unit is locked. Earlier text: x1/x5 and per-building queue exist; no cross-building sheet.
- Depends on: None

### AI-419 Goal and direction (S)

- Player: You always know what to destroy and where it is.
- Left: Done on c/ai-419-goal (fd733ff8), waits for merge. User choice 2026-12-23 (AI-403 idea 2). A goal line at match start that fades, a short arrow toward the enemy Hall, the same line in HOW TO PLAY, and the enemy Hall's HP while your units hit it. Also make the attack mark on the minimaps differ from the enemy Hall's red square (seen in AI-405).
- Depends on: None

### AI-420 One rally point for the army (S)

- Player: Every new soldier gathers where the army is, with one tap.
- Left: User choice 2026-12-23 (AI-403 idea 6). 'Rally here' on the army card sets the rally of every military building, present and future, with one flag. Workers are never affected.
- Depends on: AI-125

### AI-415 Units walk without popping (S)

- Player: Soldiers glide smoothly when they walk; none jumps ahead or back.
- Left: Running on c/ai-415-walk-pop. Found in AI-397: the drawn position moves up to 0.93 cell in one frame from the existing walk interpolation, with and without the fan-out.
- Depends on: None

### AI-270 Online match menu and identity (M)

- Player: Online you can surrender, never pause your opponent, see who you face and the match clock, and learn why the match ended.
- Left: Running on c/ai-270-online-menu. Also check the AI-251 fog with two real clients (scouting, hidden units, minimap). Opponent-left result exists. No surrender, pause is still passed to the session (Quantum.cs:76), no reconnect, AI-275 branch checkpoint f42b8198 unmerged. First Land starts 2 soldiers against 1 (ai-253a): do not offer it online or make it even.
- Depends on: AI-251 first (same files)
- Merges: AI-167c, AI-275

### AI-396 Calm ground and soft fog edge (M)

- Player: Units stand out from the ground and the fog fades softly instead of in square steps.
- Left: ai-367 item 10 (art response 10a-c): fog blur, ground values, opening view.
- Depends on: AI-402 (same art path)
- Merges: AI-041, AI-265

### AI-398 Computer attacks in waves, not singles (S)

- Player: Normal and Hard send real attacks instead of a unit every few seconds.
- Left: Raid reserves follow one by one, so the wave counter never grows (ai-390, FirstMatchComputer.cs raid code). Fixing it makes Normal harder, so retune with it.
- Depends on: AI-401 verdict preferred

### AI-054 Sound and options (M)

- Player: You hear orders, finished troops and attacks on your base, and can turn sound off.
- Left: Running on c/ai-054-sound. There is no audio at all. Add original sounds and a small options panel (sound, camera) with match statistics.
- Depends on: None
- Merges: AI-108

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

### AI-414 Retire the old slice parity check (S)

- Player: None directly: a clean setup of a new worktree no longer reports a false parity failure.
- Left: bootstrap.ps1 runs parity.ps1, which compares the AI-224 prototype (SliceSim) with today's rules. It fails from tick 20 because new units now walk to the default rally (likely AI-378; not bisected). The live online simulation is WorldSim, checked by world-parity.ps1 (34 scripts, green in AI-393). Remove the check from the bootstrap, or freeze it with its own rules, and see what still uses SliceSim.
- Depends on: None

### AI-413 Ground taps beside a crowd (S)

- Player: A move order next to your own soldiers is a move order, not a new selection.
- Left: In a dense group 1321 of 3048 bare-ground taps select a soldier through the 1.6-cell foot radius (AI-411, measured in the editor, not new). Now that every drawn pixel is tappable the radius may shrink. Try it on a real phone before and after.
- Depends on: A phone test

### AI-412 Palette textures for the painted art (M)

- Player: The game needs even less memory on old phones.
- Left: All 97 colour atlases have at most 48 visible colours, so an R8 index plus a palette is lossless and saves about 36 MiB for Human against Orc (AI-407, calculated). Needs shader, importer, tap test, portrait and placement ghost work. Do it only if a phone test shows memory trouble.
- Depends on: A phone test

### AI-408 Same first gold for both seats (S)

- Player: Both players get their first group gold at the same time in PvP.
- Left: Running on c/ai-408-mirror-gather. On Pinewatch, Ironbreak and Twinmere a group gold order pays the first load at tick 124 for seat 0 and 108 for seat 1 (before AI-393 it was 108 and 125, so the other seat had the lead). Cause: the stand-cell tie-break in group gather is not mirrored. Mirror it offline and in WorldSim; parity and goldens move. See ai-393-start-layout.md.
- Depends on: None

### AI-406 Recover from a lost WebGL context (S)

- Player: If the phone drops the graphics, you get a reload message and your match back instead of a blank screen.
- Left: Running on c/ai-406-webgl-recovery. Seen once in AI-395 after about 170 two-finger drags with little free memory. Listen for webglcontextlost in the Web template, save, and show a reload prompt.
- Depends on: None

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

### AI-104 Back closes the map view (S)

- Player: Back on the phone closes the open map instead of doing something behind it.
- Left: Running on c/ai-406-webgl-recovery. Add the MAP overview to EscapeKey.
- Depends on: None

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

### AI-168 Full parity review (M)

- Player: Nothing you liked in the original game is missing.
- Left: One review of content, rules and orders against the live reference game.
- Depends on: AI-145
- Merges: AI-165

### AI-167e Find an opponent online (M)

- Player: Play a stranger without sharing a room code.
- Left: Unranked matchmaking on Quantum with cancel.
- Depends on: AI-270, AI-293
