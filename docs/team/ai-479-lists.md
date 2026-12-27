# AI-479 Pick the map and the opponent from a list

Branch `c/ai-479-lists`. Menu only: no rules, state hash or network protocol change.

## What the player gets
- MAP opens "Choose a map": every map with name, size in words and numbers, one line on how it plays and a small land picture. The current map is ticked. One tap picks and closes. BACK, Escape, Android Back and a tap outside close with no change.
- OPPONENT opens "Choose opponent": all five races with their soldier picture, race and faction name and one line. The player's own race is greyed and cannot be picked (mirrors are still off). On First Land a note says the computer sends only basic soldiers.
- PLAY ONLINE has a MAP button beside BACK; its list leaves First Land out.
- Defaults, PLAY NOW and the lobby layout are unchanged.

## How
- `FirstMatchPick.cs` (words, land picture, layout) and `FirstMatchFlow.Pick.cs` (state, drawing). `CycleOpponent`, `ToggleMap` and `NextOpponent` are removed.
- `HudLayout.PxPerCss` is new so the sheet's BACK is 48 CSS px where `ControlH` is capped lower.
- The picture has land, water, rock and forest only. Roads, mines and quarries take the colour around them; starts are not drawn. Water and rock are drawn one cell wider so rivers show.
- `scripts/menu-geometry.mjs` mirrors the new online BACK row.

## Checks
- New `VerifyLists` (`lists=1`), registered in the main list.
- Updated because the cycling calls are gone: the AI-208 opponent check and the AI-144 map check.
- Single methods only (`VerifyLists`, `VerifyLobbyLayout`, the AI-208 and AI-144 checks, `VerifyOnlineLobby`, `VerifyOnlineMenu`, `VerifyComfort`): green. The full fixture run is still to be done.
- Two Web builds (19270670 bytes), looked at with touch at 320x568, 360x640, 412x915 and as a 1280x720 desktop window; Large at 360x640. Pictures in `.tmp/ai-479-shots/` (not committed).
- After the last build one change: the size line's box is taller, so the tail of a "y" is not cut. Compiled, not seen in a build.

## Weak points
- Not from this card: the lobby itself does not fit a short landscape window (915x412: rows below EASY are off screen, so MAP and OPPONENT cannot be reached). Phones show "Rotate your phone" instead. The new sheets do fit there by their layout check.
- The race cards' blurbs (Phaser text, e.g. Orc "Fast attacks") differ from the list's lines, which were written from the Unity rosters.
- The land picture shows terrain that is dark in a match until explored (the card asked for this).
- The map and race lines are fixed text: change them with the maps or rosters.
- Race lines describe the whole roster; on Easy or in a short match the late units may never appear.
- The online host still picks the guest's race through the lobby's OPPONENT list; the online menu has no race button (unchanged).

## Not verified
Full fixture and pins, a real phone, Android Back on a device, a live online room.

## Exact next action
Coordinator runs `RunOpeningEconomy` on this branch and compares pins, then merges.
