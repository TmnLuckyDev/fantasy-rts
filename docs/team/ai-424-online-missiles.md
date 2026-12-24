# AI-424 Shots are visible online (and AI-423 the attacked building stays visible)

Branch `c/ai-424-online-missiles` from `ai-004-first-unity-match` (24e7b57b). Presentation and view layer only: no simulation rule, no network format, no save format change.

## AI-424: what was wrong

A session match keeps a shadow `MatchState` that `FirstMatchRuntime.FillShadow` refills from the view each tick. The view carried units, buildings, bank, population, outcome and fog, so everything the presentation reads from other blocks of the state was empty online.

Three further faults would still have hidden or doubled shots after copying the missiles:

- `ViewBuilding` had no cooldown, and the combat effects detect a tower's shot by its cooldown reset.
- The effects treated any tick step other than +1 as a new match and cleared every effect. A session can show two or three ticks in one frame.
- A shot was detected only when the cooldown read exactly full, which a skipped tick misses.

## Copied now

| Data | Seen as |
| --- | --- |
| Arrows, stones, bolts in flight (kind, team, shooter, target, arrival tick) | shots and hit flashes |
| Building cooldown | tower shots; training progress of a producer |
| Unit target cell (all kinds, not only Elves) | a builder faces its site |
| Corpses | Undead corpses on the ground |
| Stock taken per deposit | remaining stock text, depleted mines and trees |
| Delivered loads (worked out from the view, the rules do not store it) | gold sound, "gathered" rows on the result screen |
| Hit points 0 on a building that disappears (not a foundation) | collapse sound |
| Queue length of the local producers | "Queue n" and CANCEL (n) on the command card |
| Rally cell of the local producers | rally flag |
| Research levels, research jobs, Fortress Engineering | DMG/ARM numbers, research sheet, maximum HP |
| Hero XP | hero level on the card |
| Wall and tower levels and upgrade jobs | upgrade button and HP |

Fog: every enemy unit is in every client's frame, so in a session an arrow is drawn only when both the shooter and the target are visible. The hit on your own unit still shows.

Rollback and skipped ticks: up to 10 ticks forward is one step; a redone older tick is ignored; a shooter's second shot or hit within 8 ticks of its last is dropped. None of this changes the offline path.

## Still missing online

- A worker striking back has no swing: the frame stores no target for it (the offline state has a transient field).
- The result screen's trained, built, killed and lost rows stay 0: the rules in Quantum keep no statistics.
- Units have no `walking` flag online. They glide, and the walk clip is chosen from the movement.
- Floating damage numbers come from view events, which are derived only between consecutive ticks: a skipped tick shows no number.
- A shot that is launched and lands entirely between two shown ticks (needs a gap of at least its flight) has no arrow.

## AI-423

`FirstMatchRoofFade`: an enemy building that lost hit points in the last 3 s, or that one of your units is ordered to attack, fades only to `AttackedAlpha` instead of 0.4. The see-through material stays on, and it is never drawn over a pixel a painted unit drew, so fighters behind it stay whole. Own buildings keep 0.4. Classic art units do not mark their pixels, so behind a classic-art attacked building they are seen only faintly.

Strength chosen on screenshots of the same scene at 40 (the old value), 65, 85 and 100 (`unity/Logs/shots/compare.png`, not committed): at 40 the Hall is hard to make out, from 65 it reads, at 85 the banners and walls are clear and the fighters stay whole; 100 looks almost the same as 85. Chosen: **0.85**. A development build accepts `?roofhit=40..100`.

## Checkpoint 2026-12-24

**Status:** both cards done on branch `c/ai-424-online-missiles`, not pushed, not playtested by a person.

**Commits:** `f04aadf4` (AI-424), `ab3a2bff` (AI-423), `2a992235` (merge of `ai-004-first-unity-match` with AI-408, AI-396, AI-426; one conflict in the fixture list), `9d560cbf` (fixture meta).

**Fixture** (`RunOpeningEconomy` on the merged tree): `AI004_OPENING_FIXTURES_SUCCEEDED` with `online_shots=1`, `attacked_building=1`, `melee_pileup=1`; 732 pins, 0 differences from `.tmp/pins-current.txt`.
`ART424 archers arrow_ticks=28 offline=6/14 view=6/14 skipping=6/14 redone=6/14` and `tower arrow_ticks=15 offline=2/5 ...` (arrows/hit flashes).

**Web build** (development, `ASH_DEV_BUILD=1`): `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=65207190`. `Web.wasm` SHA-256 `81626e121d716b34df213e9dff098d8ef64c02855e0e526df90a39d8114c89fe`, `Web.data` `d62a9f77a86c0e90495118e22c1abe45cfcd2bf556f5ecd7c9cede71307e2766`.

**Browser** (headless Chromium, 412x915, touch): local Quantum session (`?backend=quantum`, log `AI250B_SESSION_STARTED backend=quantum map=ashford-original`). Army attack-moved to the enemy base; a burst shows the archer's arrows in flight and the impact flash on the enemy Hall (`unity/Logs/shots/q-sheet.png`). The AI-423 shots are an offline scene made from a saved state.

**Not verified:**

- Two real clients in a room: the swapped-seat view (checked only in the fixture), a real rollback or late command, and skipped ticks on a slow phone.
- Tower shots in the browser (the fixture covers them), the gold sound in a session (the delivery count is checked from a made-up pair of states), and the research, hero, wall, rally and corpse blocks (copied, no own assertion).

**Weak:**

- "Gathered" online is worked out from the view; a delivery whose cargo change is skipped together with a spend that lowers the bank is not counted.
- The fog check for shots asserts no arrow and some hit flashes, not an exact flash count.
- Offline is unchanged and still draws an arrow that comes out of the fog from a hidden shooter. Online does not.

**Next:** one two-client room match where both players watch a tower and archers shoot, then the playtester judges the 0.85 Hall on a phone.
