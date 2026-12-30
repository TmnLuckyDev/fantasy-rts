# AI-507 A whole online match, judged from start to end (2026-12-29)

**Score: 6/10** for player against player. The path from room code to result works and both sides stayed in step. It loses points at the moments that matter between two friends: the rematch button, the guest's hero, and a hero that vanishes without a word.

**Build** `.tmp/cand-batch5b`, `Web.wasm.unityweb` SHA-256 `eab4f75f…4ac46` (source SHA not recorded with the build; report branch from `int/batch6` 6dffe286). Served on 127.0.0.1:4293. **Layer:** Unity Web, emulated mobile. Headless Chromium 159, Windows 10, DPR 2, touch events. Host A 360x640, guest B 412x915. One agent played both seats, so times are slow and say nothing about speed or balance.

**Checksums:** 6 matches, all common values equal, 0 mismatches, no checksum or page errors. Longest to tick 10800 (8:00).

## Time line (first match, then rematches)
| Step | A (host) saw | B (guest) saw |
|---|---|---|
| Menu | Picked Aldren, HERO SKILLS: own pick (Shoulder Charge) | Hero card "Pick for me" (for Human, B's own menu race) |
| Room | Code, COPY, "Human vs Orc", "Waiting for your opponent. Send them the code" | Keypad, "Room joined", "Your opponent joined. Tap READY" |
| Ready | "Your opponent joined..." | "Your opponent is ready. Tap READY to start." |
| Start (about 3 s) | "Aldren the Warden leads your army", then "Find and destroy the Great Hall" | "Vesha Emberbow leads your army" (never chosen or shown before) |
| Economy | Farm and Barracks built, AUTO on Footman kept training, builder stayed idle as decided | Barracks, +5 Grunt |
| Fight | "Units under attack!", edge arrow, LAST ATTACK, enemy Hall bar | HQ 74%, then 31% |
| Result 8:00 | VICTORY, "The Great Hall has fallen.", table, REMATCH | DEFEAT, "Your Great Hall has fallen." |
| Rematch | "Waiting for your opponent", CANCEL | "Your opponent wants a rematch" |
| Rematch 1 | Same race, other start corner, **own army now red** | Other corner, own army now blue |
| Surrender | "Surrender? You lose the match", then "You surrendered." | "Your opponent surrendered." |
| Mid-match leave (B's page closed) | "Opponent reconnecting (57 s)", VICTORY after 61 s, "Your opponent left" | (closed) |
| Host cancels in lobby | (back to Play online) | "The host left. Cancel and ask for a new code." |
| Guest cancels in lobby | Back to "Waiting for your opponent" | (back to Play online) |

**Hero skills online:** the guest's Standard kit was there (Fire Pot, Scavenger, Pace, locked "Lv2"). B learned Pace Breaker and cast it (`AI301I_LEARN` and `AI301I_CAST reason=ok`). A learned its own pick, Shoulder Charge, and cast War Cry. One Charge cast on the orc drawn over its Hall roof answered "No enemy there. Nothing was used." (1 try, cause not known).

## Faults
1. **High, 2/2 (host and guest): a double tap on REMATCH leaves the match.** Finish a match, tap REMATCH twice about 0.6 s apart. The first tap moves BACK TO MENU into REMATCH's place, the second presses it. The tapper is in the main menu, the friend reads "Your opponent left".
2. **Medium, source and pictures: the guest cannot choose a hero for the race it is given.** The room shows no hero, race ownership ("you are...") or picker; the race is only known after joining.
3. **Medium: the hero dies without a message.** Seen in 2 matches: hero and skill buttons just disappear; no hero-death text was found in the Runtime source. The recruit list then says "Needs Hall level 3", so in these matches the hero never came back.
4. **Low: rematch swaps colours without saying so.** The army that was blue is red, the enemy colour of the match before.
5. **Low, 1 case: a tap meant for a skill button that had just vanished (hero died) became a Move order** for another unit.
6. **Low: after "opponent left" the line under VICTORY is empty**; the reason stands only below BACK TO MENU.

## Three best improvements (one card each)
1. **Result buttons never move.** After REMATCH, the same place becomes a dead "Waiting for your opponent"; CANCEL and BACK TO MENU sit elsewhere. Check: two quick taps leave both players on the result.
2. **Your side in the room.** A line "You: Bloodfang Horde" and the hero card (with HERO SKILLS) for that race on the room page, locked by READY.
3. **"Vesha has fallen."** One message when your own hero dies, with how to get it back. It reports a loss and is not a warning before an attack.

## Not verified
Real phone (touch, frame rate, sound, lock screen); two separate networks; rejoin after reload or network cut (covered by AI-481, not repeated); a Scout unit (scouting was done with the army); switching AUTO off; Arrow Storm, Fire Pot and Scavenger in use; large text.

Pictures and console logs: `.tmp/ai-507-shots` (not in git); driver `drive.mjs` there.

**Next action:** coordinator opens a card for improvement 1.
