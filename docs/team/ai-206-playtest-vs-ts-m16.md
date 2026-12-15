# AI-206 Playtest: Unity milestone 16 vs the TypeScript reference

Date 2026-12-15. Tester: Game Playtester. Not committed (the coordinator commits). Screenshots: `c:\projects\Ash and Iron\.tmp\ai206\` (untracked, 74 JPEGs). Drivers: `.tmp/ai206/*.mjs` and `.tmp/ai206/cmd/` (throwaway).

## Builds and environment

| Item | Unity milestone 16 | TypeScript reference |
|---|---|---|
| Source | `63249f4`, staging `.tmp/playtest16-20261215`, served at http://localhost:4220/ (not restarted) | live deploy https://ash-and-iron.onrender.com, bundle `assets/index-DGrkooG2.js` (same bundle as AI-128) |
| Artifact hash | `Build/Web.wasm.gz` SHA-256 `5554f4b4c5686729db31b3d5d830493f50c728e6358f0de42713cfe7843cdf8d` | n/a (live site; cold start about 30 s: "SERVICE WAKING UP") |
| Layer | Unity Web, **emulated mobile** (Pixel 7 descriptor, `hasTouch`, `isMobile`) | Phaser reference, **emulated mobile**, live |
| Viewport | 412x915 (match play); 360x640 (lobby only) | 412x915 |
| Input | emulated touch (taps, CDP two-finger pan) | emulated touch (taps) |
| OS and browser | Windows 10.0.19045, Playwright Chromium 159.0.8154.6 headless, software GL | same |
| Matchup | Valorian vs default computer (Bloodfang), Normal, **First Land** (default) | Valorian vs default computer (Bloodfang), Normal, **Ashford Crossing Expanded 176x80** (default) |

Rules kept: no login, no online play, solo vs computer only, one browser session at a time (the TS session was closed before the last Unity session). Gameplay code untouched. Maps differ because each build's default map was used; pace numbers are therefore indicative, not like-for-like.

**Timing caveat.** In this headless Chromium the Unity simulation advanced about 11.5 to 11.9 ticks per wall second (nominal 20), a stable ratio of about 0.58 across several runs (tick 480 at 42 s, tick 2780 at 233 s). So in Unity I quote game time (tick / 20) and mark wall time as such. This is an emulation-host signal, not a device result. Frame times were not measured (Unverified).

## 1. Economy pace

| Measure | TS (live, mobile emulation) | Unity m16 | Verdict |
|---|---|---|---|
| Start | 300 gold, 180 wood, 120 stone; Hall, 3 peasants, 3 footmen, 1 pikeman, 2 archers; pop 9/10 | 45 gold, 55 wood, 20 stone; Hall, 3 peasants, 2 footmen; pop 5/10 | Different by design; Unity starts far leaner |
| Gold per worker | **10.5/s** (Options: 2 gold workers = "+1260/min") | **about 6.0/s** (stats: 1100 gold in 3700 ticks with one gold worker) | Unity about 0.57x (n=1 run, one worker) |
| Wood and stone per worker | TS not re-measured live; AI-128 reports about 7/s and 5/s | about 6.2/s wood, 4.5/s stone (stats, one worker each) | Unity about 0.9x of the AI-128 figures (cross-run, Unverified) |
| First Barracks placed (affordable at t=0) | Affordable immediately (90w/45s). Placed at +111 s wall only because of my tapping (blocked-terrain retries); foundation visible, complete within about 70 s | Affordable only after about 25 s of gathering; placed 35 s wall (about 20 s game) in the clean run, 41 s in an earlier run | Not comparable (different start); Unity opening needs a stone gate |
| Barracks complete | bar visible at +17 s, 550/550 HP seen by +79 s | Ready seen by 153 s wall; exact time Unverified | Unverified |
| Footman | 75g, 95 ticks (about 5 to 6 s) | 75g, 95 ticks (code: `FirstMatchSimulation` comment "Footman and Grunt 95") | Equal |
| First 5 trained soldiers | Pop cap blocks it: 9/10 at start, only 1 footman fits until a Farm (70w/20s) is built; I did not complete a Farm (two tap attempts failed) | Pop 5/10 leaves room for 5; gold-limited (375g at about 6/s per worker) | Not timed cleanly: Unverified. Unity needs about 63 worker-seconds of gold |
| Hall level 2 | Upgrade sheet: 240g/150w/70s, 24 s, needs Barracks and Blacksmith, max level 5 | Default build has **no upgrade** (Settings "HALL TIERS OFF", D-133-03). With the toggle on: sheet shows the same 240g/150w/70s, 24 s, Barracks and Blacksmith, but "Level 1/3" | Parity exists behind an opt-in toggle; max level 3 vs 5. Not played to completion (Unverified) |

Unity's deliberate slowdown (D-188-01 work ticks gold 42 / wood 48 / stone 60, D-205-01 load 25) is visible: gold per worker is about 43% below the TS number, the largest gap. The TS number is the live Options reading; the Unity number is a single-worker stats ratio. Both are Actual-played.

## 2. Orders and feedback (touch, 412x915)

| Action | TS | Unity | Verdict |
|---|---|---|---|
| Select unit / group | Tap unit; "Workers", "Idle: n", troop chips ("All troops 6", per type); chips row scrolls off-screen (Pikeman, Archer cut) | Tap unit; "Army (n)" / "Workers (n)" / IDLE counter; selection panel with portrait, HP, DMG ARM | Parity; Unity buttons clearer |
| Box select | Described in help; not exercised | Not exercised | Unverified both |
| Move | Selected troops: "Tap ground to move or an enemy to attack" (tap is the order) | "Tap to move" default; Move button arms explicitly | Parity |
| Attack-move | "Attack move" button arms, disarms after one order | "ATTACK MOVE armed: tap the ground. Tap it again to cancel." plus a bottom toast and a highlighted button (`i-am-armed.jpg`) | Parity; Unity feedback stronger (three cues) |
| Gather | Worker card opens "Mine gold / Chop wood / Quarry stone" one-tap to nearest source; tap on a deposit also works | Tap on tree or stone sends a worker (worked, loads delivered); worker card also has Gold / Wood / Stone buttons (not tapped) | Parity; tap-to-deposit verified in Unity |
| Build | Build sheet lists all, locked ones greyed with reason ("Requires Town Hall Level 2"); tap building, tap land, placement stays armed (repeat placing) with Cancel; tips "Too close to another building" | Build sheet (9 entries, no locks); tap building, tap land to move ghost, **Confirm / Queue Off / Cancel** buttons, "BARRACKS foundation placed. The Peasant is on the way." | Unity's two-step confirm is safer on a phone; TS repeat-place is faster |
| Train | Barracks: Train, Footman 75 gold, Pikeman, Cancel last, Repair, Set rally point, Demolish (buttons 108x44) | Barracks card: Footman 75g, Pikeman 105g, Rally, Tear Down, Cancel (3); text "Queue 3. Now Footman 54%." | Parity; Unity shows queue and progress inline |
| Rally | "Set rally point": new footman walked to the rally | "RALLY ARMED: tap ground (building clears)"; I set it on the mine tile; the new Peasant spawned and stood idle at the Hall | Unity: rally onto a deposit did not auto-gather (n=1, Unverified why) |
| Return cargo (tap own Hall with a loaded worker) | Workers auto-return; not tapped | Not tested this run (AI-205 landed it) | Unverified |
| BOARD / UNLOAD | Not tried (water map only) | Not reachable on First Land; AI-193 shows the flow on another map | Pending |
| Hero ability | Not played | Elf hero Faelar Swiftwind: card shows "Windstride"; one tap gave "WINDSTRIDE cast." and the button turned to "Windstride Active"; state showed an active timer | Unity works, feedback clear |
| Camera | Two fingers pan; Base button; expand map (tactical) | Two-finger pan worked (`i-pan1.jpg`); minimap tile; no Base button seen | TS has Base and Idle-cycle camera jumps |

## 3. Combat readability and computer pressure

- Unity combat: melee reads clearly at default zoom: footman vs grunt with green/red HP bars above each, yellow selection rings, Hall HP bar. A single raiding Grunt ("Raid" order) stood at the Hall and hit it from 1500 to 770 HP by about 3:05 game time while my peasants kept gathering.
- Computer pressure (Unity, Normal, First Land, passive player, n=2 runs): the AI has a Barracks built by about 24 s game, trains steadily (7 troops by 3:05) and sends raiders. My two starting footmen were gone between 1:26 and 1:41 game time (tick 1720 to 2040) in the first run; in the second run the first grunt was at my Hall by about 1:25. Totals at tick 3700: I killed 5, lost 5 (stats `enemiesKilled [5,5]`, `unitsLost [5,5]`). Raid size is small (1 to 3 grunts at a time), not a single big wave.
- TS (Normal, Expanded): no attack by about 5.8 min of match time (n=1); consistent with AI-128 (Normal never attacked in 36:42; Hard attacked at about 1:30 on the compact map). A like-for-like map was not available, so "Unity Normal is more aggressive than TS Normal" is an indication, not proven.
- Alerts: during the Unity raid the top line still said "Resource delivered." (`g-train1.jpg`, `g-barracks-train.jpg`). I did not see an attack alert. TS has "Base under attack" and a "Last attack" map button (AI-128). Unverified whether Unity shows one when the camera is elsewhere.

## 4. Production and content

| Item | TS | Unity | Verdict |
|---|---|---|---|
| Races in lobby | 5 (Valorian, Bloodfang, Ironbound, Sylvan, Hollow) | same 5, same names and icons | Parity |
| Human buildings | Barracks, Farm, Stone Wall, Blacksmith, Settlement, Archery Range, Guard Tower, Stables, Harbor (locks shown) | same 9 entries (Wall, no locks with tiers off) | Parity in list; locks absent by default |
| Elf buildings (Unity) | Blade Circle, Sacred Tree, Ranger Lodge, Leafweave Atelier, Settlement, Living Watchtower, Briar Wall, Moon Sanctuary, Willow Harbor | Race names and costs match the pattern | Good race identity |
| Heroes | Locked until Town Hall level 3 | Available at once with tiers off (Aldren/Nera 460g 80w, Faelar/Aelindra 460g 80w); one active or queued hero ("You can only have one active or queued hero.") | Deviation (tiers off) |
| Hero training time | n/a | about 45 to 55 s wall (about 30 game seconds), 40% at about 10 s wall | n/a |
| Global Production sheet (+1/+5/+10, queues) | Present (`Production n`) | Not seen on the phone HUD; per-building cards only | Gap vs TS, not verified in code |
| Army Groups, formations (Line/Compact/Spread) | Present ("Line", "Groups") | Not seen | Gap |
| Race ability played | n/a | Elf Windstride (above) | Works. Steady Aim, Raise the Fallen, Shield Wall not tried (Unverified) |

## 5. UI

| Item | TS 412x915 | Unity 412x915 | Verdict |
|---|---|---|---|
| Top bar | Wordmark, resources, Options / Pause / Sound / Leave (Leave wraps to its own row), objective line | MENU, four resources (large), one message line; about 11% of height | Unity leaner |
| Map area | about 62% of height (troop chips row plus bottom panel) | about 70% | Unity more map |
| Tap targets | Options 57x44, Pause 47x44, Stop 40x44, chips 36 high, Cancel 68x44; **below 48 dp** in several places | Command buttons about 49 css px tall (min 48 dp rule), wide; Army/Workers wide | Unity meets the 48 dp target; TS does not |
| Text | Serif headings, readable | Large sans, readable at arm's length (`h-army.jpg`) | Unity good |
| Lobby | Five cards, Play now, Customize solo, Find opponent (online, not used), Practice, Match settings; needs scrolling at 800 px | Five cards, PLAY NOW, EASY/NORMAL/HARD, MAP, SETTINGS on one screen, fits 412x915 and 360x640 (`s360-hall.jpg` is the 360x640 lobby) | Unity simpler; no Practice or Online in Unity |
| Selection names | "Barracks", "3 workers selected" | Names truncated: "ANCIENT" (Ancient Grove), "GROVE" (Grove Tender), "FAELAR" (Faelar Swiftwind) | Unity defect (cosmetic) |
| Settings | Match settings full list | "COMING LATER: CONTROL POINTS / MORE MAPS / TIME LIMIT" while the lobby already has a MAP button; "HALL TIERS" toggle is real | Stale text |
| Build sheet size | Covers about 40% of map | Covers about 45% of map | Equal |

## Strengths of the Unity version

1. Touch-first HUD: big buttons (about 49 css px), clear states (armed buttons turn amber, Cancel is red), no tiny chips.
2. Placement is safe: ghost plus Confirm / Queue Off / Cancel prevents accidental builds on a phone.
3. Strong feedback: three simultaneous cues for armed commands, a toast, queue progress text ("Now Footman 54%"), "WINDSTRIDE cast." and "Active" state, "Resource delivered." messages, HP bars and selection rings.
4. Lobby fits one screen at 412x915 and at 360x640; race identity (names, icons, build names) is clean; the Elf roster and buildings are distinct.
5. Production timing equals TS (95 ticks for footman) and the Hall upgrade sheet (behind the toggle) copies TS numbers.
6. No page errors in any of the sessions (`errors []` in all Unity drivers).

## Critique, ranked

1. **High: no visible base-under-attack alert (Unity).** Repro: start Valorian vs computer, Normal, do nothing for about 90 s game time. The raider hits the Hall; the top message stays "Resource delivered." Evidence `.tmp\ai206\g-train1.jpg`, `.tmp\ai206\g-barracks-train.jpg`. n=2 runs. On a phone the camera shows only about 1/6 of the map, so a missing alert is costly. TS has "Base under attack" and "Last attack". Unverified: whether Unity shows one with the camera away.
2. **High: early pressure and lean start make the first 2 minutes punishing for a new player.** Repro: as above. Unity start 45/55/20 with 2 footmen; the first raider arrives at about 1:25 game time; passive play loses the army and half the Hall. TS Normal sent nothing in 5.8 min. Different maps, so confirm with the specialist (game-rts-gameplay-expert). Evidence `.tmp\ai206\u8.out` (army 2 to 0, tick 1720 to 2040) and `.tmp\ai206\us-state6.json` (Hall 770/1500).
3. **Medium: gold is the slowest resource, about 0.57x of TS per worker.** Wood and stone about 0.9x. Gold is also what soldiers and peasants cost, so army growth is the most throttled. Evidence: stats in `us-state6.json` (`gathered` 1100 gold in 3700 ticks) and TS Options reading (`.tmp\ai206\t-options.jpg`, "+1260/min" for 2 gold workers). This is intended slowdown (D-188-01); the specialist should decide whether gold deserves a smaller cut than wood.
4. **Medium: new peasants spawn idle and the builder does not resume mining.** Repro: train a Peasant, set Rally on the mine tile; the Peasant stood idle at the Hall (`h-army.jpg`: "1 IDLE"). TS has the same idle spawn (AI-128), so this is a QOL gap, not a parity gap. n=1.
5. **Low: selection names truncate** ("ANCIENT", "GROVE", "FAELAR") in the panel (`d-grove.jpg`, `d-hero-sel.jpg`, `d-build-elf.jpg`). Also the hero sprite spawns on top of the Elf Hall (`d-hero-sel.jpg`), which reads as an overlap.
6. **Low: stale Settings text** "COMING LATER: more maps / time limit / control points" (`r-settings2.jpg`) next to a working HALL TIERS toggle and a MAP button.
7. **Low (own driver note, not a game defect): lobby tap order.** Saving Settings closes the panel; a following tap lands on a faction card. Normal behaviour, listed so nobody reads `r-lobby-dwarf.jpg` as a bug.

## Playing on a phone (emulation-based judgement, not a device test)

I did not run a device. Everything below is inferred from 412x915 and 360x640 emulated touch, screenshots, and button sizes. No Pixel 3 gate (AI-011) was exercised: touch latency, lifecycle, performance and thermal are all **Pending**.

- **Thumb reach.** Both HUDs keep commands at the bottom; Unity's two rows of 48 dp buttons sit in the natural thumb zone, with the Hall/unit card above. Top corners (MENU, resources) are only for reading. One-handed play looks viable for single orders, because every command is one tap and the Build sheet is at the bottom. Two hands are needed for camera pan (two fingers) and pinch.
- **Camera panning.** Two-finger pan worked in emulation. A drag is a box select, so panning needs two fingers, which makes one-handed scrolling impossible. TS offers a "One-finger camera drag" option; Unity has none that I saw. The map is about 70% of the screen but at default zoom only the base is visible, so an off-screen raid (finding 1) is a real risk.
- **Selecting groups.** "Army (n)" and "Workers (n)" are big and reliable; this is the main reason a phone player can manage a fight. Box select and per-type selection were not exercised (Unverified); the TS troop chips scroll horizontally and clip.
- **Precision of taps on small units.** Sprites are about 38 to 45 css px, under the 48 dp target. My own selection tap on a moving worker missed once (stale coordinates in the driver, so I count it as driver noise). In a crowded melee a tap may pick a neighbour; not measured. Zero-unintended-orders over 30 attempts: **not run** (Pending).
- **Readability at arm's length.** Resource numbers, button labels and the message line are large and high contrast. Sprites are readable at 412 px but small at 360 px. HP bars on units are thin (a few px) and may be hard to read at arm's length (judgement).
- **Session length.** Unity shows no clock or objective line, unlike TS's objective banner; a ten-minute match should need little scrolling because of the small First Land map. Pause and Leave live under MENU.
- **Battery and performance signals.** In headless software rendering the simulation ran at about 0.58x of real time, which is an emulation host limit, not a Pixel 3 result. No frame-time p50/p95/p99 was recorded. Treat any statement about 30 fps, heat or battery as Unverified.

## Top 5 recommended next cards

1. **Attack alert card.** Banner "Base under attack", minimap ping, and a "Last attack" or "Base" camera jump; also an idle-army auto-defend check. Acceptance: Playtester repeats the 90 s passive run and sees the alert with the camera panned away.
2. **First-minutes balance card (owner: game-rts-gameplay-expert).** Decide the opening: start resources, gold per load, and the time of the first computer raid on Normal, against the TS reference on the same map. Acceptance: a written target (first raid time, raider count) and a Playtester run on the matching map.
3. **Phone QOL card.** One-finger camera drag option (as TS), Base and Idle-worker buttons, and auto-gather for new peasants and builders ("rally onto deposit"). Acceptance: 30 touch orders with zero unintended orders.
4. **HUD text fit card.** Selection name truncation, stale "COMING LATER" text, hero sprite overlap on the Hall. Cheap, visible polish.
5. **Physical device gate (AI-011, Pixel 3).** Frame-time p50/p95/p99, touch-to-feedback p95, lifecycle and thermal, using this same scenario. Until then every "phone" statement in this document stays emulation only.

## Pending and unverified

Return cargo by tapping the Hall, BOARD/UNLOAD, box select, rally onto a deposit, Steady Aim / Raise the Fallen / Shield Wall, Hall level 2 completion and Blacksmith research, first-5-soldiers timing, Barracks completion time in Unity, the Global Production sheet and Army Groups in Unity, frame times and memory, all physical-device gates.

## Exact next action

Coordinator: commit this doc, open the attack-alert card (item 1), and ask the gameplay expert for the opening and raid-time targets (item 2) before the next balance pass.
