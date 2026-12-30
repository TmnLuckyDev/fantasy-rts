# AI-515: your race and hero in the online room (2026-12-29)

Branch `c/ai-515-room-hero` from `int/batch6` dcf5f3e3.

## What the player gets
- The room page has YOUR RACE and HERO & SKILLS buttons, for host and guest. Race opens a five-race sheet; hero opens the usual hero page
  (Pick for me, two heroes, HERO SKILLS). READY locks both (LOCKED, dimmed); NOT READY opens them again.
- A guest now starts with the race of their own main menu and can change it. Before, the host's OPPONENT choice decided it.
  The host's map and settings are still the host's. Mirror matches are possible (the second seat gets its own colour).
- The line under the code shows both races ("your friend" while nobody has joined). The other player's hero and skills are not shown.
- The choice is the menu's own stored choice, so it is still there after a reload and in the next room. A rematch keeps race, hero and kit.

## Data change: room version `b6-1` to `b6-2`
Old and new builds refuse each other's rooms. Each player has a `race` property; the ready offer is `hero:kit@race` (`RoomKitStart.cs`), so the
host's acknowledgement covers race, hero and kit together. The agreed races are written into the room setup on both sides, also when a player
rejoins a running match. `RuntimeConfig` has no new field; a missing kit still travels as an empty list.

A fault this would have opened: if the host took READY back after the guest had acknowledged, and changed hero, the guest left with "The hero kit
agreement changed". The guest now drops the old acknowledgement.

## Shared files touched (small)
- `FirstMatchFlow.cs`: two lines. Back and drawing give the hero page priority over the room page.
- `FirstMatchSetupScreen.cs`, hero kit rules (`RoomHeroKits`, `FirstMatchFlow.Kit.cs`, `FirstMatchFlow.Hero.cs`): not touched.
- `FirstMatchFixtureVerifier.cs`: one `Timed(VerifyRoomHero, autoKeys)` line. `scripts/menu-geometry.mjs`: the two new buttons.

## Evidence
- Fixtures: `ONE_TEST_OK room_hero=1 hero_pick=1 hero_room=1 room_kits=1 online_lobby=1 online_menu=1 invite_link=1 small_screens=1 pages_fit=1 lists=1 real_sharpness=26`, exit 0 (before the room code fix below; no full run, no pins).
- Development Web build of 22965497: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=70778804`; `Web.wasm` SHA-256 `929c19c14018dbf0f00be6738b956f8b409f9e3762bf01da032c12a7b120e0ac`.
- Two local browsers (headless Chromium, touch, sharpness 2), served on 127.0.0.1:4297. No page errors.
- Run 1, build 1e4bd643, host 360x640, guest 320x568: host Elf with Aelindra, guest Orc with Vesha and own skills (Raider's Mark, Hamstring Dart).
  Both saw their own hero and buttons; host READY locked, NOT READY opened; surrender and rematch kept race, hero and skills. 24 checksums, all equal.
- Run 2, build 22965497, host 412x915, guest 360x640: guest reload in the room kept Dwarf and Bromm; READY, NOT READY, changed to Durgan;
  host chose Nera; both started with them. Guest reload in the match and REJOIN MATCH: back as Dwarf against Human. 13 common checksums, all equal.
  Fresh 320x568 room: the code is inside its frame (it stuck out before, also without this card).
- Pictures (not in git): `.tmp/ai-515-shots` (`03`, `05`, `10`, `11`, `33`, `38`, `43` show the room page and pickers).

## Not verified
Real phone and two separate networks; an invite link (the join was by code; both lead to the same room page); large text in the browser (the
fixture covers its layout); a wide screen in the browser (fixture only: two columns); rejoin after a rematch; the host taking READY back while the
guest is already agreeing (too short a moment to hit by hand, not in a fixture either); an old build meeting a new one (fixture only).

## Weak
- HERO SKILLS is one step further in: the button is HERO & SKILLS, then the hero page.
- A guest whose main menu race differs from the old OPPONENT habit now keeps their own race; the host no longer decides it. Mirror matches are now
  possible online; only the colours tell the armies apart.
- The new fixture reaches into the private room fields of `FirstMatchFlow`, and the driver's agreement itself is covered only by the browser runs.

## Next action
Coordinator: join `c/ai-515-room-hero` into the batch (two shared lines in `FirstMatchFlow.cs`) and run the full fixture there.
