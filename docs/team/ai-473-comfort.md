# AI-473 comfort: easier to read and play

Branch `c/ai-473-comfort`. Presentation only; no simulation change. All options are off by default and remembered on the device.

## Already there before this card
- Sound OFF / LOW / NORMAL existed, but only on the main menu's match settings; the match menu had ON / OFF.
- `FirstMatchCombatFx.ReducedMotion` existed but nothing set it (no switch, no system follow).
- No camera shake exists in the Unity game. No text size or side colour option existed.
- The disabled JOIN label was already fixed by AI-453.

## What the player gets
One page, COMFORT, opened from the match settings (main menu), the match MENU and the online menu. Solo stays paused; online keeps running.
- TEXT SIZE: NORMAL / LARGE (about 13.7 CSS px at 320x568, 15.4 at 360x640, 17.7 at 412x915; Normal at 360x640 is 12).
- SIDE COLOURS: NORMAL / CLEAR (own light blue, enemies dark orange, on units, rings, bars, minimap).
- EFFECTS: FULL / CALM (no hit flashes, sparks, lunge tint or pulsing).
- SOUND: OFF / LOW / NORMAL.

The one-tap SOUND button in the match MENU and in the match settings is now the COMFORT button (a sixth menu button did not fit 320x568).

## Contrast
Fixed in the normal look: greyed HALL CONFIRM / BUILD words 2.2:1 to 4.3:1, locked build tile cost 3.5:1 to 5.4:1.

## Checks
- `VerifyComfort` (`comfort=1`): saved and damaged settings, layouts at three sizes with Large, clear colours in normal, protan, deutan, tritan sight and grey.
- One full fixture run at 5a666bf6: exit 0, marker present, 1046 pins, 0 differences. After it, only drawing and colour values changed; `VerifyComfort` alone was run again and passed.

## Pictures (2026-12-27)
`.tmp/ai-473-shots/` (not committed). `*-off` / `*-on` are from the release build at 5a666bf6; `b2-*` are from the development build at 46485128 (`?base448`). `cvd-b2-off.png` and `cvd-b2-clear.png` show a fight in normal, protan, deutan, tritan sight and grey (Machado 2009).

## Follow-up (2026-12-27, commit 2946a983, third development build)
- CLEAR now draws enemy units and heroes darker and warmer as a whole (sprite colour .62/.50/.40), also on the death picture. Fading, flash and the behind-a-building shape keep working by construction; NORMAL is unchanged. `VerifyComfort` now also checks pale bone times the tint against your light blue.
- LARGE: the army count stands beside a full-size helmet; on a narrow screen the send button reads "Send" under a full-size icon; "Archery Range" is whole.
- `cvd-c-undead-*` and `cvd-c-orc-clear` (`?seat=human,...`): the sides separate in all five columns. The enemy in the earlier `cvd-b2-off` pictures was the Orc computer, not Undead as the first report said.

## Weak points
- Dark enemy units stand out less against forest and shadow than before.
- Only units and heroes are tinted; enemy buildings keep their colours with orange seat parts.

## Not verified
Calm in motion, the death picture and see-through cases with the tint on screen, Large on the result, hero and online screens, COMFORT in a real online match, CLEAR against Elf, Dwarf or Human on pictures, any real phone.

## Exact next action
Coordinator merges `c/ai-473-comfort`; then a playtester looks at CLEAR in a fight near forest on a phone.
