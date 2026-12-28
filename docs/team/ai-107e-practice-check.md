# AI-107e · Practice match check (2026-12-27)

Build `.tmp/preview-4220` on http://127.0.0.1:4220/ (`Web.wasm.unityweb` SHA-256 `e7174c17…6dc22`; source SHA not stamped, checkout at `efadae69`). Unity Web, emulated mobile: headless Chromium on Windows 10, CDP touch, DPR 2, empty profiles. No physical phone, pinch, backgrounding or real Android Back. Pictures are in `.tmp/ai-107e-shots/`.

**Completed:** 360x640 yes (to PLAY EASY and into the Easy match). 320x568 large text yes (to MENU). 412x915 first steps only, as asked (up to placing the Barracks).
**Time:** in-game about 5.4 min at 360 and 5.9 min at 320, both with my reading pauses (about 2 min at 320 was one lone Footman, item 5), so not a clean test of "3-5 MIN". About 17 min spent on the check.
**Per step, seconds, 360 / 320:** mine 35 / 25; Barracks 75 / 60; five Footmen 85 / 70; War Cry 25 / 25; camp 105 / 195.

**Passed:** the offer is readable and SKIP survives reload. Restart resets bank and lesson. Leave returns to the lobby and the earlier save is unchanged (same 0:30 and time). Reload mid-practice returns to the lobby, offer gone, practice still under HOW TO PLAY. Escape closes the pause menu (on the bare field it shows nothing). The practice win gave 0/23 medals; no best time was seen.

## Problems, ranked (seen unless marked)

| # | Step, picture | Problem | Smallest fix |
| --- | --- | --- | --- |
| 1 | Barracks placing; `360-23-placed`, `320-23-markreject`, `412-08-mark` | The marked build spot is refused: "Explore that ground first." Every size. My next guesses got "Too close to another building" (1 to 2 more refusals). This is where a new player stops trusting the marks. | Move the mark to a spot the placement check accepts, and assert that in the fixture. |
| 2 | Steps 1, 4, 5; `360-12-tapmark`, `320-50-army` | The lesson line is replaced by "Peasant selected", "Footman selected", etc. for several seconds, and is absent under "Hold a number below to save this army". The first 360 run also showed a gestures hint for about 10 s before step 1. | In practice, keep the lesson line up (messages below it or not at all) and drop the group-save and gesture hints. |
| 3 | War Cry; `360-40-closed`, `360-41-heromark` | The hero mark sits below-centre on a Footman standing in front: tapping the mark selected the Footman. Fine at 320, where the hero stood alone. The worker mark is also off its sprite. | Centre the mark on the sprite and let a tap inside it pick the marked unit. |
| 4 | Camp; `320-50-army`, `320-51-wait` | The mark moves to the minimap: a gold outline on a gold frame, barely visible, and no words say to tap it. | A thicker or pulsing mark, and the line "Tap the small map". |
| 5 | Camp; `320-53`, `320-55-solo` | Tapping the ground mark again, after soldiers reached it, selected one Footman. The mark then pointed at the camp, not at Army, and one Footman took about 2 min. | Mark Army again whenever fewer than the whole army is selected. |
| 6 | Barracks placed; `360-28`, `320-26` | "Barracks x1 placed. Need 90 wood and 45 stone." reads as if the Barracks were not paid for. | In practice say "Barracks started." |
| 7 | Barracks info, 320 large; `320-21-info` | The "Build a Barracks." banner covers the first line of the building information (name and cost). | Hide the banner or move it above the info panel while the sheet is open. |
| 8 | Recruit and War Cry; `360-34-five`, `360-35-trained` | After the fifth order nothing says to wait or close; the list stays open. Later "Use your hero's War Cry." appears with the mark on Recruit, which means "close this". | Close the list once five are ordered. |

**Score: 6/10** for how well a new player learns. Both runs finish, and the Build, list, RECRUIT and War Cry marks lead well; the refused build mark, the vanishing line and the faint last step cost the rest. Not taught (design, not a fault): wood and stone gathering, which the first Easy match needs at once.

**Next action:** fix item 1, then rerun this check from the Barracks step at 320x568 and 360x640.

## Fixes (2026-12-28, branch c/ai-107e-practice)

All eight findings are fixed. Only the practice match changes; no rules, state hash or online code.

1. **Barracks mark.** The cause was the touch silhouette, which stands above the finger, while the mark was drawn on the building's cell. The mark is now where the finger presses, chosen each frame from the real placement rule (spot with the most room around the press). Words: "Press the mark, lift to build."
2. The lesson line stays; "selected" lines and the save-this-army hint are not shown; refusals are short toasts under the line.
3. A tap inside a unit mark picks that unit (hero behind a Footman); unit marks stand on the sprite.
4. The small-map mark is a thick, dark-edged, pulsing box on the target's spot, with "Tap the small map."
5. With less than the whole army selected ARMY is marked again, with "Select your army."
6. "Barracks started."
7. The line is left out only where it would cover the building information's words or BUILD (320x568 large text).
8. The recruit list closes after the fifth Footman, then "Wait for your Footmen."

Also: the words and mark now follow out-of-order play (abandoned or unfinished Barracks, another list open, gold used up, wood or room used up: MENU is marked for a restart), an idle worker is marked before the mining one, and the road mark never stands on a soldier.

Fixture: `PracticeMarksWorkAsShown` (runs the runtime's own touch path, including the Barracks press).
