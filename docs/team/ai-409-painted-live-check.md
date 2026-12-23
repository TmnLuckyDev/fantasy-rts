# AI-409 Live check of the painted default

Status: In progress (checkpoint).

## Build and environment

- Live build https://ash-and-iron-unity.onrender.com/ (release of main 72bc89ba, web-build 8476c3af).
- Layer: Unity Web emulated mobile. Windows 10.0.19045, Playwright Chromium, 412x915, DPR 2, hasTouch, emulated touch. Gameplay runs on Intel UHD 630 (ANGLE D3D11); timing runs on SwiftShader.

## Results so far

### 1. Five races from the menu, plain link

- Human, Orc, Dwarf, Elf, Undead started through card tap and PLAY NOW (opponent Orc for Human, Human for the others).
- Hall, 3 workers and 6 soldiers painted, seat colour right (blue, red, yellow, teal, purple), none hidden behind the Hall.
- No classic art in any captured frame after PLAY. The world is black for a short time (HUD only), then appears already painted.

Next action: finish timing (3), build (2), memory (4), classic ranking (5).

## Checkpoint 2 (15:30)

- Timing medians, PLAY tap to first frame with the world (SwiftShader, 3 runs each): Human painted 2149 ms, classic 1855 ms; Undead painted 2163 ms, classic 1774 ms.
- Build: all five barracks-type buildings place, progress and finish; the builder is hidden behind the painted site.
- Memory: GL texture 111, 176, 237, 284 MiB after races 2, 3, 4, 5, then flat; wasm heap 96.7 MiB throughout.

Next action: classic-art leftovers ranking (5), then final report text.
