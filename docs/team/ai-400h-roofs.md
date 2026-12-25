# AI-400h Undead Crypt and Graveyard roofs, Elf portrait, cliffs (ai-367-art 6c, 6d)

Presentation check only. No art, code, rule, atlas or byte change.

## Checkpoint 2026-12-25 (Game Coder)

Status: nothing left to fix. All three parts were either done by later work or are not bad enough to change. Branch `c/ai-400h-roofs` from 0725402f (this report only).

## Verdict from the pictures (360x640, normal zoom, staged saves)

- **6c Crypt and Graveyard roofs: already done** (AI-399, 2e19fe44). The Crypt is a wide pale stone slab with a row of bone spikes and coffin lids; the Graveyard is a dead tree beside a grey-thatch lean-to. They are told apart at a glance from each other, and from the Necropolis (ribcage), Fleshworks (gallows arm), Arsenal, Sanctum and Spire. Violet banners carry the seat colour. No ziggurat shapes. `before/undead-base.png`, `sheet-undead-atlases.png`.
- **6d Elf card portrait: already done** (AI-374 leaf crown, AI-400b painted building portraits). The selected Elder Hall shows the painted hall with its leaf crown; the old tree picture is gone. `before/elf-hall-sel.png`, `sheet-hud-before.png` (last tile).
- **Cliffs: left alone.** On Ashford Classic and Ironbreak Pass, rock ground is covered with boulders on a grey base and reads clearly as blocked. It has no cliff height, and the boulders repeat in visible rows. `before/cliffs-*.png`.

## Observed, outside 6c and 6d (not changed)

- Elf unit portraits are the whole figure in a 40 px well (`sheet-hud-before.png`). Weapons and staffs tell the kinds apart, but nothing says "Elf" except the name and the seat colour: the painted models show no pointed ears at this size. Fixing it means new heads and a rebake of the Elf unit atlases, or a head-and-shoulders portrait for all races. That needs an art-direction decision.
- The lobby race cards still use the old code-drawn building icons (`before/menu.png`). The Elf icon is a blue tree and the Undead icon is three spired towers; neither matches the painted halls.

## Verification

- No tracked file under `unity/` or `art/` changed, so no `RunOpeningEconomy` run and no new Web build were made. There are no after pictures.
- Pictures were taken on the AI-400g Web build (21fe5d26, wasm SHA-256 1105193dcb995d388224ca9cdb9615a2695c890b59a65c4a6605d6aadc3589e0), served on port 4291. 0725402f differs from it in HUD code (AI-306), not in art.
- Headless Chromium, DPR 2. Pictures are untracked in `.tmp/ai-400f/.tmp-lab/ai400h/` (`stage.mjs`, `cliffs.mjs` make them).

## Not verified

Real phone; `?art=classic`; the Crypt's own selection portrait (the staged Crypt was damaged, so the card showed repair text); Twinmere, Pinewatch and Expanded map rock; the build-list icons.

## Next action

Coordinator marks ai-367-art 6c and 6d done in the AI-400 backlog card and asks the art director whether the lobby race icons should become the painted halls.
