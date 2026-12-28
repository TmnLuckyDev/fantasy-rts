# AI-301i: the hero's three kit skills, learned and cast from buttons

2026-12-28, branch `c/ai-301i-hero-buttons`. Status: In Progress (code and rule checks done, browser play pending).

## Done

- The approved Standard kit is named in the hero table (all four pass budget 3, no prerequisites). Every normal match carries it for both sides, in both simulations. Practice keeps the signature only. Room version `ai301i-1`.
- A player with the hero selected gets the signature plus up to three skill buttons; a gold plus marks an unspent point; one tap learns; ground and enemy skills are aimed with ring and footprint; a miss or cancel costs nothing.
- The computer's hero has the kit but never learns or casts.

## Checks

- `VerifyAi301iHeroButtons` OK: `kit_standard=1 kit_buttons=1 kit_aim=1 kit_save=1 kit_layout=1`; the earlier hero, HUD icon and DESELECT fixtures OK in the same run.
- World parity: `WORLD_PARITY_OK scripts=78` (4 new `p1-kit-standard-*`).
- Changed pin: `AI301_HERO_TABLE` values 657 to 669, sha `6fcdf3ae4e19fa5d`, draft_hash `372284365`: the table now names the kit. The loadout fixture's auto-kit expectation now reads the named kit. No balance number changed.

## Strength (scripted bot, 5 offsets x both Human heroes, kit used in fights only, without then with)

- Wins: Normal/Average 0 to 1 of 10; every other cell unchanged (Easy 10/10 Average and Good; Normal and Hard Good 10/10; New unchanged).
- Hero level at 5/10/15 minutes: unchanged within 0.1. The script is crude; a player who aims well will gain more.

## Next

Web build, touch match for one Human and one Orc hero.
