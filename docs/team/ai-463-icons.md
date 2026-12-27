# AI-463: icons for resources and commands

2026-12-27, Game Coder. Branch `c/ai-463-icons`, worktree `.tmp/ai-400d`. Code `23745584` (with `ai-004-first-unity-match` at `963fff20` merged in). Not pushed, not released.

## What changed

- Gold, wood, stone and population wear small painted icons in the resource bar instead of plain squares (population in the seat colour).
- Command buttons have an icon with their word: above it, or at its left on a low button. Where neither fits, the button is drawn as before. The army shortcut of AI-306 has the helmet too.
- One way of writing on the match HUD: Title Case (Menu, Base, Map, Deselect, Select, Send Idle, Idle, Gold ...). The main menu and dialogs keep capitals.
- Race cards in the main menu show a soldier of the race as the match draws it (Footman, Grunt, Hammerguard, the Elf and Undead basic soldier). They showed the halls of AI-452 before; the brief asks for unit art. One line in `FirstMatchFlow.DrawSetup` (`MenuHall(race)`) brings the halls back.
- Icons are painted by code (`Runtime/FirstMatchHudIcons.cs`), no art files. `?art=classic` draws none of this.
- No rules, saves, simulation, button actions, button sizes or positions changed. No new icon on training buttons, abilities (War Cry), the placing STOP BUILDING button (it shows the building), the MENU sheet, or the build and recruit tiles.

## Sizes

- Web build 19,100,853 bytes, all files. Before (build of `bfbc3256` in `.tmp/ai-270`): 19,092,353. +8.5 KB.
- `Web.wasm.unityweb` SHA-256 `f9eec90d107fdea6d9f4fa7bdf3b416d02a43d97524cb5ccb8272c20c8c08915`, `Web.data.unityweb` `4ce20990d16a345f8aa5c952e87cc0a26a435da48ad9052446998599951a419f`.

## Evidence

- `unity/Logs/ai463-fix.log` (code `23745584`): `AI004_OPENING_FIXTURES_SUCCEEDED` with `hud_icons=1`, `menu_halls=1`, `calm_hud=1`, `army_select=1`, exit 0. Pins 1034 of 1034, no difference from `.tmp/pins-current.txt`.
- `unity/Logs/ai463-web3.log`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=19100853` (third and last Web build).
- Pictures in `.tmp-lab/ai463` (not in git), device scale 2, headless Chromium: `sheet-{360,412}-{menu-start,workers-army,recruit-build}.png`, before left of after. "Before" is the `bfbc3256` build, so the army shortcut appears only in "after".
- `?art=classic`: the menu is pixel-identical before and after at both sizes; the match pictures differ only in moving things (checked by eye at 412).

## Not verified

- A real phone, mouse and keyboard play, 320 px wide, device scale 1 and 3 in a browser (device scale 1 at 360 wide is covered by the fixture only).
- In pictures: the Orc, Dwarf, Elf and Undead match HUD, building cards (repair, upgrade, research, rally, cancel, demolish), ships, the placing and paused states, pressed and armed states. Their icons are painted and distinct by fixture, not looked at.
- Online match and rematch. Frame time (icons are painted once each, on first use; the time was not measured). Per-frame allocations were not measured; the new drawing code allocates only for a label it has not seen.
- Android build.

## Weak points

- The army shortcut and, at 412, "Workers (4)" in the bare row stand on two lines, so their icon is very small.
- At 36-46 units the race soldiers are small figures; the Elf and Undead ones are thin. The halls filled the square better; the soldiers tell the races apart better.
- War Cry and the other ability buttons have words only, next to buttons with icons.

## Next action

The coordinator merges `c/ai-463-icons`. Then, if the small icons bother: join `"ARMY\n(n)"` to one line in `FirstMatchRuntime.PlaceFinger.cs DrawDeselect` when it fits.

## Follow-up, 2026-12-27 (ability icons, Army count, long names)

This section replaces the two weak points above about ability buttons without icons and the tiny army shortcut icon.

- Ability buttons carry an icon with their word: War Cry and Siege Command (war horn); Arrow Storm (falling arrows); Shield Wall and Stoneheart Aura (shield); Mend (plus); Raise the Fallen (skull); Grave Chill (frost star; it is area damage); Windstride (chevrons); Steady Aim, Moonshot and Grave Might (target).
- Army and Workers buttons keep a full icon with the number beside it, the word below.
- A two-word ability name too wide for a clear margin (8 units a side) goes on two lines at today's size.
- Code commit `f2809fb3`. Full fixture: `AI004_OPENING_FIXTURES_SUCCEEDED`, `hud_icons=1`, all 1034 pin lines equal. Web: `AI018_WEBGL_BUILD_SUCCEEDED bytes=19112370`, `Web.wasm.unityweb` SHA-256 `024dbc5da4db7c63cc6a21cce45a1fabb929e0bd52c3de4052749f55086d807b`.
- Pictures in `.tmp-lab/ai463`: `sheet-360-heroes-{vanguard,pathfinder}.png` (Orc, Dwarf, Elf, Undead), `sheet-360-{workers-army,menu-start,recruit-build}.png`.
- Not seen in pictures: Shield Wall, Mend, Raise the Fallen, Steady Aim (fixture measures them), the "Workers (4)" button, `?art=classic` on this build. STONEHEART AURA at device scale 1 is 94 of 95 units and is drawn without its icon there.
