# AI-301i: the hero's three kit skills, learned and cast from buttons

2026-12-28, branch `c/ai-301i-hero-buttons`. Status: done, ready for the coordinator's full run and merge.

## Done

- The approved Standard kit is named in the hero table (all four pass budget 3, no prerequisites). Every normal match carries it for both sides, in both simulations. Practice keeps the signature only. Room version `ai301i-1`.
- With the hero selected: the signature plus three skill buttons; a gold plus marks an unspent point; one tap learns; ground and enemy skills are aimed with range ring and footprint (the finger may rest while aiming); a miss or cancel costs nothing.
- The computer's hero has the kit but never learns or casts.

## Checks

- `VerifyAi301iHeroButtons` OK: `kit_standard=1 kit_buttons=1 kit_aim=1 kit_save=1 kit_layout=1`; earlier hero, HUD icon and DESELECT fixtures OK. The whole fixture and the skirmish goldens were not run.
- World parity `WORLD_PARITY_OK scripts=78` (4 new `p1-kit-standard-*`).
- Changed pin: `AI301_HERO_TABLE` values 657 to 669, sha `6fcdf3ae4e19fa5d`, draft_hash `372284365`: the table now names the kit. The loadout fixture's auto-kit expectation now reads the named kit. No balance number changed.
- Played by touch (headless Chromium, Easy): Warden (Horn, Banner learned and cast; 412x915), Warchief (Hide learned; Axe and Rush cast; 360x640), Marksman-Captain (Flare, Caltrops, Quickdraw cast; 320x568, large text seen). The second build shows the corner level tags and the held-finger footprint at 320x568.

## Strength (scripted bot, 5 offsets x both Human heroes, kit used only in fights; without then with)

- Wins: Normal/Average 0 to 1 of 10; every other cell unchanged.
- Hero level at 5/10/15 minutes: unchanged within 0.1. The script aims crudely; a good player will gain more.

## Weak points and not verified

- The kit belongs to the starting hero; a replacement of the other kind has its signature only. Buttons show only while the hero is selected. One tap learns, with no undo.
- Not seen on screen: Tusk Raider (Fire Pot, Scavenger, Pace Breaker), Brace, the axe in flight (0.25 s).
- After the last build, aim dots were clipped above the button row: compiled, not seen.
- Not run: two-client online match, real phone, sound by ear.

## Next

Coordinator: run the whole fixture and the goldens, then merge. A later card lets the computer use its kit.
