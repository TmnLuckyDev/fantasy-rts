# AI-136: computer play styles

## What the player gets

On the opponent sheet (main menu, OPPONENT) a row of styles under the races, with one line about the marked one. The choice is remembered
and saved with the match. No new button on the main page, no warning banner, nothing on the online menu or in the practice match.

| Style | Line on the sheet | What it does |
| --- | --- | --- |
| Balanced (default) | The usual opponent: steady, growing waves. | Exactly the computer as before |
| Rush | Early, frequent raids after your workers. | First wave at 30 s (Hard 25 s), small waves, fewer workers, no towers, raiders walk to your gold and take workers |
| Defensive | Towers and walls, then late, large attacks. | Two more towers and walls, built from 30 s; first wave 90 s later, waves 3 larger |
| Counter | Waits, answers your army, then hits back. | Pathfinder hero (Human, Orc), more shooters (a second shooting building), first wave 45 s later; 10 s after an attack on its base it sends a wave |
| Expansion | Many workers first, then very large waves. | 6 more workers, extra production earlier, first wave 45 s later, much larger waves |

Offered: Normal and Hard have all five, for all five computer races. Easy has Balanced and Defensive. First Land has no row (it runs the old
fixed script).

- No Rush on Easy: the scripted new player survived and lost no Hall health, but in 2 of 3 matches its bank at 5 minutes fell from about 2400
  gold to about 800 and its army at 8 minutes from 11-16 to 4-6.
- No Counter or Expansion on Easy: Easy's standing army is capped at 10, so the player would hardly notice them.

## Against the AI-297 ruling

- The style is a saved field (`MatchSeats.computerStyle`, "" = Balanced). The checksum parse is gone.
- The default keeps the number older builds saved on the computer's Hall as an explicit per-map list (only Ironbreak Pass = Pathfinder does
  anything), so state hashes are unchanged. An old save, whatever that number is, loads as Balanced.
- No `Auto` choice and no map table of styles: every map's default is today's behaviour, as the card requires.
- The ruling kept Dwarf, Elf and Undead on Balanced. Styles now apply to them too.
- The Phaser numbers were only a starting point; the values above were tuned in the lab.

## Default unchanged

Lab (dotnet, Simulation sources), 90 matches (6 maps x 3 difficulties x 5 computer races, 9000 ticks, `MatchHash` every 500 ticks): identical
to the run made before the change. `MatchHash` adds the style only when it is not Balanced.

## Measurements

Passive player (only mines, Hall kept whole, raiders removed at home), Ashford Classic, starting heroes, one match per cell. First wave in
seconds, army and workers at 5 and 10 minutes, towers at 10 minutes. Computer race Human; the other races are listed below.

| Difficulty, style | First wave | Army 5 / 10 min | Workers | Towers |
| --- | --- | --- | --- | --- |
| Easy Balanced | 106 s | 11 / 10 | 4 | 0 |
| Easy Defensive | 196 s | 10 / 15 | 4 | 2 |
| Normal Balanced | 75 s | 25 / 46 | 10 | 2 |
| Normal Rush | 30 s | 18 / 12 | 7 | 0 |
| Normal Defensive | 165 s | 17 / 31 | 10 | 4 |
| Normal Counter | 120 s | 12 / 38 | 10 | 2 |
| Normal Expansion | 120 s | 32 / 35 | 16 | 2 |
| Hard Balanced | 58 s | 19 / 28 | 14 | 4 |
| Hard Rush | 25 s | 15 / 26 | 10 | 0 |
| Hard Defensive | 148 s | 23 / 33 | 14 | 6 |
| Hard Counter | 103 s | 21 / 28 | 14 | 4 |
| Hard Expansion | 103 s | 48 / 43 | 20 | 4 |

First wave by computer race, Normal (Balanced / Rush / Defensive / Counter / Expansion): Human 75/30/165/120/120, Orc 75/30/165/120/120,
Dwarf 75/30/165/120/120, Elf 89/30/234/240/224, Undead 75/30/165/120/120.

Scripted Human players against an Orc computer with starting heroes, Ashford Classic, 3 start offsets each, 10 minute limit (W/L, rest
undecided; loss times in seconds).

| Difficulty, style | New | Average | Good |
| --- | --- | --- | --- |
| Normal Balanced | 0/3 at 259-262 | 0/3 at 342-499 | 3/0 |
| Normal Rush | 0/3 at 204-219 | 1/2 at 220-326 | 3/0 |
| Normal Defensive | 0/3 at 292-313 | 0/3 at 422-587 | 3/0 |
| Normal Counter | 0/3 at 194-315 | 0/2 at 508-577 | 3/0 |
| Normal Expansion | 0/3 at 236-237 | 0/3 at 252-301 | 2/1 |
| Hard Balanced | 0/3 at 118-121 | 0/3 at 195-253 | 3/0 |
| Hard Rush | 0/3 at 151-240 | 1/2 at 243-340 | 2/1 |
| Hard Defensive | 0/3 at 206-342 | 0/3 at 434-525 | 3/0 |
| Hard Counter | 0/3 at 159-445 | 0/3 at 255-357 | 3/0 |
| Hard Expansion | 0/3 at 166-192 | 0/3 at 233-251 | 3/0 |
| Easy Balanced | survives 3/3 | 3/0 | 3/0 |
| Easy Defensive | survives 3/3 | 3/0 | 3/0 |

## Fixtures

`FirstMatchFixtureVerifier.ComputerStyles.cs`: `computer_styles=1` (default, save and load, old save, what is offered, behaviour for Orc and
Undead, Rush's target, Counter's hero and strike back) and `style_picker=1` (rows, remembered choice, 320x568, 360x640, 412x915 and
landscape).

Two whole-fixture runs stopped early: on the default-JSON identity check (the new empty field, now left out of those comparisons in
`FirstMatchFixtureVerifier.cs` and `.Commands.cs`) and on `style_picker` (the fixture opened on First Land; the style line was too narrow in
landscape). Up to that point `computer_styles` passed and the only pin difference against `.tmp/pins-current.txt` was the new
`AI136_STYLES` line. The fixtures after `style_picker` ran alone through `quick.sh` and are green
(`ONE_TEST_OK style_picker=1 unit_lines=1 support_march=1 fog_leak=1 map_messages=1`, the race card, site dressing and melee read keys,
`lists`).

## Joining

Joins the joined version a6c2ee93 (int/batch3, with AI-486, the walls and small screens cards) without conflicts (`git merge-tree`). The
merged Simulation sources compile with dotnet and the behaviour part of `computer_styles` gives the same numbers on them. Runtime and Editor
of the merged tree were not compiled. One whole-fixture run on the joined version is the next step.

## Weak and not verified

- Not seen on a screen: no build, no browser or phone check of the sheet.
- Balance is from scripts, not people. Expansion is clearly the hardest style on Normal; Rush on Normal hits a weak player about 45 s sooner.
- Counter's reaction to your army is small against a player who never attacks; its visible marks there are the hero, the later first wave and
  the shooters.
- Elf first waves come much later for Defensive, Counter and Expansion (224-240 s).
- Rush loses strength after about 5 minutes (army 11-26 at 10 minutes).
- `MatchReplay` text does not carry the style, so a replay of a styled computer match would play Balanced.
- The Quantum world has no computer (AI-247); a port must carry the style.
- AI-488 (small screens) was not seen together with the style row on a screen.
- No whole-fixture run has completed on this branch; the coordinator runs it on the joined version.
