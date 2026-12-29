# AI-301g HERO SKILLS page

**Status** Implemented on `c/ai-301g-kit-picker` (base `int/batch5`), code commits `453a6c80`, `d7c281da`. 2026-12-29.

## What the player gets
- The hero page has a HERO SKILLS button beside the Warden, the Marksman-Captain and the Tusk Raider ("(yours)" when a pick is saved). The Warchief row lists its Standard kit; Dwarf, Elf and Undead are unchanged.
- The page: Standard kit (preselected, one tap back), the signature, the approved rank-1 skills with icon, one line and cost, points left, "No points left" on a greyed skill. BACK and Escape close it. Saved per hero; a stale or damaged save reads as Standard.
- Offline matches now start with the saved pick (they did not before). No pick leaves the start and the save byte for byte as before; the computer keeps its kit; a saved match keeps its kit. Online already read the same store.
- Skill buttons: Shoulder Charge, Marked Quarry, Raider's Mark and Hamstring Dart got their own icon, line and short name. Fixed: Raider's Mark and Shoulder Charge could not be aimed at a building, and the Mark could snap to a soldier the rules refuse.

## Checks
- `quick.sh` (12 methods) passed on `d7c281da`: `hero_kit_picker=1`, `hero_pick=1`, `hero_start=1`, `room_kits=1`, the hero skill and kit keys, `small_screens=1`, `hud_icons=1`.
- OracleRunner builds with 0 warnings; `ai-221` and `ai-222` replays equal their expected files. No rule file changed.
- Web build `AI018_WEBGL_BUILD_SUCCEEDED bytes=19392094`; `Web.wasm.unityweb` SHA-256 `52448f9c8b606d689ef68cfbc0195830b00795e3ceec0691034018b53e0fbe7c`. Headless Chromium on port 4291, no page errors.
- Pictures (not in git): `.tmp/ai-415/unity/Logs/ai301g-shots/`.

## Not run
Full `RunOpeningEconomy`, pins, world parity, online rooms, `?backend=quantum` with a pick, a real phone. In the browser no skill was learned or cast (the fixture does that for all eight).

## Weak
- The Warden has one approved choice, so his custom kit is War Cry and Shoulder Charge only, two skills short of Standard. Quickdraw and Scavenger are in Standard kits but unapproved, so a custom pick cannot keep them.
- The page does not change the chosen hero: with "Pick for me" a saved pick counts only when that hero is rolled.
- Landscape on a touch phone shows the existing "rotate to portrait" screen; the landscape layout was checked with a desktop context.

**Exact next action** Coordinator runs `RunOpeningEconomy` on this branch and checks for `hero_kit_picker=1` with unchanged pins.
