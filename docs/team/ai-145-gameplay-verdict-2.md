# AI-145 second gameplay verdict (2026-12-24)

**Verdict: PASS** for an offline skirmish on Ashford Classic, Normal. All four earlier findings are closed and no problem below stops a match. This is an emulated-browser verdict, not a phone verdict.

## Build and method

- Build: `.tmp/ai-270/unity/Builds/Web` (main 835e8e0d, stated equal to the live site), copied to `.tmp/ai-145-play2/web`, served on 127.0.0.1:4284 (stopped). `Web.wasm.unityweb` SHA-256 `2dedac16...bf39`, `Web.data.unityweb` `f5b57861...3308`.
- One headless Chromium with GPU (60 fps), emulated touch, DPR 2, 360x640 and 412x915. Game actions were touch events only; state was read from the saved snapshot. No page errors.
- **Scripted, with pauses:** the game clock was frozen between my commands (my own wrapper on `requestAnimationFrame` and `performance.now`, game files unchanged). I had unlimited thinking time, so pressure and pacing are not judged.
- Reference: Phaser source (`src/server/match.ts`) and project decisions. The live reference game was not played.
- Pictures: `.tmp/ai-145-play2/`.

## Matches (all Human against Orc, Normal)

| Match | What | Result |
|---|---|---|
| 1, 360x640 | Opening, farm, barracks, group 1, first wave | Defeat 2:09. My script pressed STOP on the army |
| 2, 360x640 then 412x915 | PLAY AGAIN, gather, 4 farms, tower, wall, 2 barracks, range, groups 1 and 2, save, browser closed, RESUME at 3:11, attack | **Victory about 7:35**, 76 kills, 54 losses |
| 3, 412x915 | PLAY AGAIN, blocked ground, build list left open | Defeat 2:10 (army stopped on purpose) |

The viewport was changed to 412x915 after the resume in match 2. Groups 3 and 4 were not used.

## Earlier findings

| # | Finding | Status | Evidence |
|---|---|---|---|
| 1 | Result buttons dead with a sheet open | **Closed** | 360 Recruit open at Defeat, PLAY AGAIN works (`360-27-over`, `360-28-again`). 412 build list open, BACK TO MENU works (`412-87-over`, `412-88-menu`). PLAY AGAIN after Victory works (`412-82-again`) |
| 2 | SEND IDLE leaves no gold income | **Closed** | First press puts one of three workers on gold (`360-03-workers`); later "2 workers: 2 gold" (`360-21`) |
| 3 | No attack words under a sheet | **Closed** for Recruit | "Base under attack!" over the sheet (`360-26-recruit-under2`). An older notice held the line for a few seconds first (`360-25`). Large MAP case not tested |
| 4 | "Farm x0 placed." | **Closed** | "Nothing was built." (`360-12-stopped-empty`) |

## The new HUD in use

- **Group hint:** it shows once per install (not again in matches 2 and 3), but a tap on it orders the army (problem 1).
- **Army portraits:** they help. Counts such as 25 + 5 show losses at a glance. At 360 wide the kinds are small and look alike (opinion).
- **Minimap:** easy. A tap moves the camera (`412-83-minimap-tap`); arming Attack Move widens it, and one tap sent 30 units across the map (`412-76-ordered`). It fills in as the army scouts and the enemy stays hidden until then. Dragging the small map was not tested.
- The blocked-ground cross (`412-84-blocked`), the off-screen alert arrow, the Great Hall bar and the enemy ring in melee were clear.

## Remaining problems, most important first

1. **A tap on the group hint sends the army away. Proven fault. Size S.**
   Repeat: new install, 360x640, tap Army, then tap the amber "Hold a number below..." box. The message is "Group move accepted (6 units)" and all six walk into the west forest (`360-14-army-hint`, `360-15-hinttap`).
   Expected: the tap closes the hint and gives no order.
2. **The base gets hard to read once it fills up. Proven picture, severity is my opinion. Size M.**
   Repeat: build barracks and farms close to the Town Hall and keep soldiers there, or let a wave in. Several buildings turn see-through at once with outlines on top of each other; hall, barracks and soldiers are hard to tell apart (`412-72`, `412-63-group2`). Soldiers at the south forest edge are covered by the painted trees (`360-19-closed`).
   Expected: the Town Hall stays solid enough to read, and own units behind trees keep a clear outline.
3. **A stopped army dies without fighting, and the words do not say so. Behaviour is proven and matches Phaser `halt`; calling it a problem is my opinion. Size S.**
   Repeat: Army, STOP, wait for the wave. Six lost, zero kills (matches 1 and 3). With a selection, STOP also sits where Recruit is otherwise, which is how I hit it in match 1.
   Expected: the notice says "Stopped. Will not fight back until a new order." (a rule change is not proposed).
4. **The top line keeps old notices. Proven fault, minor. Size S.**
   Repeat: queue until the population is full, then lose some army. "Population full" still shows at POP 27/50 (`412-79`).
   Expected: a refusal notice clears after a few seconds.

## Matter of taste, not counted

- Gold piled to about 3,000 near the end with two Barracks and one Range.
- "Tap a building to read about it." still appears twice on the build list.

## Not verified

- A real phone: finger cover, thumb reach, accidental taps, text size in the hand, safe areas, heat, frame rate, sound, haptics.
- iOS Safari, DPR 3, Android, backgrounding the app.
- Play under real time pressure (the clock was frozen while I decided).
- Pinch zoom, two-finger pan, box select, wall drag, minimap drag, large MAP view, groups 3 and 4, online play.
- A scripted hidden-target rejection test.

## Handoff

- Game coder: problems 1 and 4 (one small card). Game art director: problem 2.
- **Exact next action:** make a tap on the group hint close it without an order, then repeat the two-tap retest of problem 1 on the new build.
