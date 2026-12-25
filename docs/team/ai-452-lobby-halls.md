# AI-452 Painted main halls on the lobby race cards

2026-12-25, Game Coder. Branch `c/ai-452-lobby-halls` from `0725402f`. Code commit `4a341b14`. Not released, not pushed.

## What changed

- With the painted art (default) all five race cards show the match's main hall in the race's own colour: Human Cobalt, Orc Vermilion, Dwarf Marigold, Elf Teal, Undead Violet.
- `?art=classic` keeps the old icons. A hall that is not ready, or has no atlas, keeps the old icon, so no card is empty.
- No button moved or resized; same icon rectangle. No new art files. There is no random race card.
- The online screens (menu, join, room) and the result screen show no race icon, so nothing changed there.

## Loading and memory

- Before: the first menu read no atlases at all; they load at match start (`Preload`, the two races of the match).
- After: the first menu frame is unchanged (old icons). Then one hall at a time is read in the background from `Update`, drawn once into a 256x256 mipmapped picture, and its atlas is let go unless a match holds it.
- Kept: 5 pictures, about 1.7 MB of texture (computed, not measured). Peak extra: one hall's colour and mask, at most about 4.5 MB (computed). Loading all five sheets and keeping them would have been about 15-20 MB.
- Time (headless Chromium, localhost): page ready 1.3-2.8 s after, 1.7-2.8 s before (noise). All five halls were in about 0.7-1 s after the first hall at 1x and about 4 s at 3x, where the headless software renderer runs very slowly (two frames per hall).

## Files

`Runtime/FirstMatchAtlasArt.MenuHalls.cs` (new), `FirstMatchAtlasArt.cs` (`Force` clears the pictures), `FirstMatchFlow.cs` (card icon), `FirstMatchRuntime.cs` (pump), `Editor/FirstMatchFixtureVerifier.MenuHalls.cs` (new), one call in `FirstMatchFixtureVerifier.cs`.

## Evidence

- `unity/Logs/ai452-fix.log`: `AI004_OPENING_FIXTURES_SUCCEEDED` with `menu_halls=1`; 801 pins, no difference from `.tmp/pins-current.txt`. `uncalled.py` lists only `VerifyAi095UnknownKindFallback` (not from this card).
- `unity/Logs/ai452-web.log`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22494107`. `Web.wasm.unityweb` SHA-256 `157e57bff242a03cd6bf6e5eb2986428332346653dba86d41b06a21d70ca3687`, `Web.data.unityweb` `20413238492413f5f1a7b9ff8b03bab89745f06c6d4d5d8741a00e2f8f476905`.
- Port 4291. Pictures in `.tmp-lab/ai452/shots-before` and `shots-after` (412x915, 360x640, 360x640 at 3x, classic, online menu and room), `closeup.png` (before and after at 3x). No console errors.
- Classic pictures and online menu pictures are pixel-identical before and after; the room differs only in its random code.
- `412x915-match.png`: a match started after the menu draws its halls (the dropped sheets load again).

## Verdict from the pictures

Pass with weaknesses. The cards now show the same buildings and colours as the match.

- At 1x (36-40 px) the halls are small and flatter than the old bold icons; at 3x they read well.
- The Elf hall reads mostly as grey stone with a green crown and teal banners; it is recognisable by colour more than by shape. That is the match atlas itself.
- At 360x640 the selected-card check badge covers the lower right of the hall (it covered the old icon too, but the painted hall fills more of the square).

## Not verified

- A real phone, and memory or frame time measured on a device.
- WebGL context loss on the menu (the picture is asked for again if it is lost).
- The online room with a configured AppId: this worktree's build says online play is not configured. The room code path draws no race icon.
- The Android player.

## Next action

Look at `.tmp-lab/ai452/shots-after/360x640.png`; if the covered hall bothers, move the compact-card check badge to the card's lower right corner in `FirstMatchFlow.DrawSetup`.
