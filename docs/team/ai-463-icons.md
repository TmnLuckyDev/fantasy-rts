# AI-463: icons for resources and commands

2026-12-27, Game Coder. Branch `c/ai-463-icons` from main `3b6a8e86`, worktree `.tmp/ai-400d`. Not pushed, not released.

## What changed

- Gold, wood, stone and population wear small painted icons in the resource bar instead of plain squares (population in the seat colour).
- Command buttons have an icon with their word: above it, or at its left on a low button. Where neither fits, the button is drawn as before.
- One way of writing on the match HUD: Title Case (Menu, Base, Map, Deselect, Select, Send Idle, Idle, Gold ...). Menu screens and dialogs keep capitals.
- Race cards in the main menu show the race's basic soldier as the match draws it. The halls of AI-452 were on the cards before; the brief asks for unit art. One line in `FirstMatchFlow.DrawSetup` brings the halls back.
- Icons are painted by code (`FirstMatchHudIcons.cs`); no art files. `?art=classic` draws none of this.
- No rules, saves, simulation, button actions, button sizes or positions changed. Training buttons, abilities, the placing STOP BUILDING button (it has the building picture), the menu sheet and the build and recruit tiles have no new icon.

## Checkpoint

- Code `49a77989`; `VerifyHudIcons` alone: `ONE_TEST_OK hud_icons=1`.
- Next: Web build, pictures (`.tmp-lab/ai463`), one full fixture run.
