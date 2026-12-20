# AI-300 Mobile UI ideas: friction log and upgrade shortlist (Game Playtester, 2026-12-21)

Goal: find ideas that make the game easier and more fun to play on a phone, from real play of the public build. This file does not repeat AI-298 (safe area, 48 dp, loader, gesture guards, orientation) or AI-266 (cards AI-267..AI-277). It references them. Already queued for Codex and excluded here: AI-287 (sticky build placement, queue, assign worker), AI-299 (drag walls), AI-273 (command card), AI-275 (PvP HUD identity), AI-269 (minimap, overview zoom, default zoom), AI-265 (HUD frame).

## 1. Layer, method and caveats (read first)

| Item | Value |
|---|---|
| Layer | Unity Web emulated mobile (Playwright, no physical device). Not a Pixel 3 or iPhone result. |
| Target | https://ash-and-iron-unity.onrender.com (public build, SHA not exposed by the page; record from the Render deploy log). Reference: https://ash-and-iron.onrender.com (TS game, read-only). |
| Browsers | Chromium (Playwright 1234/1255) 390x844 and 412x915, DSF 2, hasTouch + isMobile; WebKit 2388 390x844 (touch via `touchscreen.tap`). Windows 10.0.19045. SwiftShader GL. |
| Input | Emulated touch (`touchscreen.tap`; pan and pinch via CDP `Input.dispatchTouchEvent`). No fixture, save or Unity-internal calls. |
| Sessions | S1 Chromium 390x844, Valorian vs Orc Normal, full match to **Victory** (economy, Barracks, Farm, 7 Footmen + hero, attack-move, razed the Hall). S2 Chromium 412x915, Sylvan vs Human Hard, **Defeat x3** (computer raid, see F14). S3 WebKit 390x844, lobby, Play Now, Workers, Gold (log lines `AI070_SELECT`, `AI077_GROUP_GATHER` seen, touch works in WebKit). S4 TS reference Chromium 390x844: lobby, Play now, Workers, Production sheet. |
| Timing caveat | A driver step plus a screenshot takes about 2 to 10 s under SwiftShader, and one call per step is slower than a thumb. Anything about "how fast the computer kills a slow player" is an upper bound on my latency, not a measured human reaction time. Frame time was not measured (no p95 data from this layer; Pixel 3 budgets stay Pending). |
| Evidence class | Actual-played for everything below unless marked "source/help text". Dismiss two-step confirmation is only stated in the in-game How to play text and was not exercised (Unverified). |
| Screenshots | `c:\projects\Ash and Iron\.tmp\ai-300\` (names below). Driver: `c:\projects\Ash and Iron\.tmp\ai300-drv.mjs` (throwaway). |

First-minute numbers (S1, 390x844): Play Now to first useful order (Workers, Gold) = 2 taps; first recruit = Hall tap + Peasant tap (3 taps after the first order); first building (Barracks) = about 7 taps (Workers, Build, Barracks row, Barracks row again, move ghost, Confirm; ghost first appeared on top of the Town Hall).

## 2. Friction log

Severity: H = costs real time or loses a game, M = repeated annoyance, L = polish. "Good" entries are moments that felt good and should be protected.

| # | Moment | What happened | Sev | Screenshot |
|---|---|---|---|---|
| F1 | IDLE badge | "4 IDLE" selects one peasant per tap ("Idle Peasant #15 selected. 4 idle."). Sending 4 idle peasants to wood took 8 taps (IDLE, Wood, IDLE, Wood ...). | M | c390-09-idle, c390-12-idle2, c390-13-allwood |
| F2 | New units | Every trained worker spawns idle; 3 IDLE at match start; in S2 two new Grove Tenders stood idle for over a minute next to 800 unspent gold. Already filed as AI-274 (auto-gather); this log confirms it is the top first-minute friction. | H | c390-02-start, c412-11-rush-6 |
| F3 | Training | One unit per tap. Six Footmen = six taps; the card then shows "Queue 6. Now Footman 68%." as plain text, no per-item icons or cancel-one. | M | c390-24-train |
| F4 | Pop cap, silent | At POP 10/10 tapping Footman did nothing visible; the status line immediately returned to "Resource delivered." No reason, no hint that a Farm is the fix. Same for 2400 idle gold with nothing to spend it on. | H | c390-21-popcap |
| F5 | Status line spam | The one-line hint area is dominated by "Resource delivered." Useful messages ("Rally set", "7 workers assigned") are replaced within seconds. | M | c390-14-army, c390-21-popcap |
| F6 | Stale text | At the start of a new match the status line still shows the previous result ("Defeat. Headquarters destroyed."). | L | c412-07-again |
| F7 | Build placement | Tap 1 on a row shows the description, tap 2 arms it (documented). The ghost then appeared overlapping the Town Hall, the "site is clear" toast sat on top of the ghost, and a third tap on the land moved it. Ghost is small and the finger covers it. (Sticky/queue is AI-287, walls AI-299; default position, finger occlusion and toast placement are not in those cards.) | M | c390-15-ghost, c390-16-ghost2, c390-17-ghost3 |
| F8 | Select vs order | With workers selected, tapping the Town Hall did not select it (no feedback, no order that I could see). I had to press X, then tap the Hall. | M | c390-05-hall, c390-06-hall2 |
| F9 | Camera | Camera never follows the army. After Attack Move I had to pan manually 3 times to watch the push (each pan is a CDP drag). The hero walks slower than the Footmen, so the army arrives as a stream of single units (a column) instead of a clump. | M | c390-31-amgo, c390-33-fight1, c390-35-hq1 |
| F10 | Zoom and fog | Pinch zoom-in has no upper limit that I could find (screen full of one Town Hall); maximum zoom-out still shows only about 8 cells in a dark fog. Finding the enemy took a pan plus reading red dots on the minimap. Overview and minimap terrain are AI-269; the unclamped zoom-in is a new data point. | M | c390-27-zoomout, c390-28-zoomout2, c390-32-push |
| F11 | Combat read | Footmen stack on one pixel column in front of the Hall; there are health bars and a hit flash but no damage numbers, no death puff; I could not tell who was winning without watching the minimap or the final table. Combat gate is AI-277; this is the phone-sized view of it. | M | c390-35-hq1, c390-36-hq2 |
| F12 | Economy balance by hand | "Workers" then "Stone" sends all 7 workers to one resource. Gold stopped at 2430 for the rest of the match while stone reached 5000 (final table: stone gathered 5375). There is no view of "how many on each resource", so I never noticed. | H | c390-19-stone, c390-27-zoomout, c390-37-hq3 |
| F13 | Group card label | Army group card reads "7 Footmen x8" (hero plus 7). Type mix is not shown, and there is no way to select only the hero or only archers except tapping them on the map. | L | c390-30-am |
| F14 | Hard-mode opening | On Hard (S2, 3 attempts) a computer raid reached my workers and killed them within roughly one to two minutes of wall time while I had issued four orders. "Workers under attack!" appeared, but by then both skirmishers and the hero were not in position. No countdown, no pre-match pause. Treat as an upper bound (driver latency), but it means a phone player who answers one message loses. | H | c412-08-opening, c412-10-atk |
| F15 | Tiny taps (see AI-298 F2) | X (close card) still a small glyph; "Select" sits in a prime slot. Confirmed the same on 412x915; not repeated here. | L | c390-03-workers |
| G1 | Good | Gold/Wood/Stone with one selected worker auto-picks the nearest node and walks there ("Worker assigned. It will gather and deliver."). One tap, no targeting. | Good | c390-11-wood |
| G2 | Good | Armed orders show a bold amber banner ("ATTACK MOVE ARMED: tap ground", "RALLY ARMED") and a second tap cancels. No accidental orders in about 60 taps. | Good | c390-25-rally, c390-30-am |
| G3 | Good | "Units under attack!" top banner plus a LAST ATTACK button appearing in the top bar. | Good | c390-35-hq1, c390-36-hq2 |
| G4 | Good | Build sheet: icons, costs in red when unaffordable, readable rows; Victory/Defeat screen with a stats table and PLAY AGAIN returning straight into a match in about 3 s. | Good | c390-10-buildsheet, c390-37-hq3, c412-07-again |
| G5 | Good | WebKit and Chromium behave the same for tap flows; no console errors observed in S3. | Good | wk390 log lines |

### What the live TS reference does better on a phone (S4, 390x844)

Observed in the live reference (read-only), described in general terms:
- Army type chips above the bottom panel ("All troops 6, Hero, Footman 3, ...") select a subset in one tap. Unity has two group buttons only (F13).
- A "Production" button opens a sheet with Recruit, Upgrades, Queues, Army groups, and +1 / +5 / +10 buttons per unit, plus an explicit reason line ("Need more gold, Need more population"). This directly fixes F3 and F4.
- Shows more of the map at the default zoom, an expand-map button, a "Base" and an "Idle: n" button, a Pause button and a one-line objective ("Destroy the enemy headquarters").
- Practice lessons ("First orders") from the lobby.
- Not better: its buttons are smaller than Unity's (Stop, Deselect, More are about 30 dp high), the layout is denser, and the status area is plain text. Do not copy density; copy the information.

## 3. Upgrade ideas

All ideas are original proposals. Ease and fun are 1 to 5 (5 = biggest gain). PvP fairness: every idea gives both seats identical rules and information; none is monetized; none depends on the computer (items that touch the simulation are marked). Effort: S under about 1 day, M a few days, L a week or more or a sim and Quantum change. Do not edit `FirstMatchRuntime.cs` while Codex owns it; most items live in new HUD files.

| ID | Idea | Problem it solves | Proposal | Effort | Ease | Fun | PvP fairness note |
|---|---|---|---|---|---|---|---|
| I01 | Select all idle | F1: 8 taps for 4 idle workers | Tap IDLE selects all idle workers; a second tap within 1.5 s (or a long press) cycles one by one and centres the camera. Badge shows count; pulses when a worker has been idle over 10 s. | S | 4 | 3 | Same for both seats. Does not auto-act (unlike AI-274), so it stays a skill choice. |
| I02 | Worker split panel | F12: gold starved, stone 5000, never noticed | Tap the resource strip (or Workers card) to open a small sheet with Gold / Wood / Stone rows, a count, and +/- to move one worker between resources; shows income per minute. | M | 4 | 4 | Information about your own economy only. No enemy data. |
| I03 | Batch training and queue strip | F3: 6 taps for 6 Footmen, text-only queue | Add x1 / x5 toggle (long press on a unit button queues 5) and a row of queue icons with progress; tap an icon to cancel that item. | S | 5 | 3 | Same buttons for all; no free queue slots. Respect pop and gold checks exactly as now. |
| I04 | Global production sheet | Selecting the Hall/Barracks just to train takes a camera trip; TS Production sheet does this well | A PROD button in the HUD opens one sheet listing every production building with its trainables, queues and a "which building is busy" dot. Training without leaving the army you control. | M | 5 | 4 | Own-team info only. Same costs. |
| I05 | Reason toasts with a fix button | F4: pop cap and "no gold" are silent | When an order fails, show a one-line toast with the reason and an action: "Population full. [Build Farm]", "Need 30 more wood. [Gather wood]", "Barracks required. [Build Barracks]". The button opens the sheet with the right row already armed. Disabled buttons also show a 1-word reason label under them. | S | 5 | 3 | Teaches rules, reveals nothing hidden. Works in PvP identically. |
| I06 | Priority status line + tiny log | F5, F6: "Resource delivered." drowns useful text, stale text at start | Suppress routine events; priority order alert > error > confirmation > hint; clear on match start; tapping the line opens the last 5 messages. | S | 3 | 2 | Presentation only. |
| I07 | Smart ghost and finger-offset placement | F7: ghost on the Hall, hidden under finger and toast | Ghost starts on the nearest valid free spot near the screen centre (not over buildings); while dragging, draw the ghost 60 dp above the finger with a line to the touch point; legality tint (green/red) and footprint outline; move the "site is clear" toast to the top strip. | M | 4 | 3 | Placement rules unchanged. Complements AI-287 (sticky/queue) and AI-299 (walls). |
| I08 | Camera follow and jump chips | F9: pan after every order | A FOLLOW toggle on the selection card keeps the camera on the selection centre (smooth, cancels on manual pan); tapping the selection portrait centres once; Attack Move offers "follow" briefly. | M | 4 | 4 | Own units only. No fog bypass: follow uses visible units. |
| I09 | Move-together order | F9: hero lags, army arrives as a column | Option on the group card "Keep together": a group moves at the speed of its slowest member until it meets an enemy, or fans out on arrival. | L | 3 | 4 | Sim rule change: needs oracle, pins and Quantum port. Symmetric for both seats; ship only after a ruling. Alternative cheaper version: a rally gather point (S) so units wait for the slowest before the player orders. |
| I10 | Order feedback ripple and path | Armed orders are clear, but the result is not visible on the map after tapping | After an order, draw a short ripple at the target and a thin dotted line from each selected group centre (fades in 1.2 s); enemy targets get a red ring. Helps the player confirm "I hit the thing I meant". | S | 4 | 3 | Presentation of your own orders only. |
| I11 | Combat juice | F11: cannot see who is winning | Floating damage numbers (toggle), small hit sparks, death puffs, a coloured flash on the unit hit, and a one-line "Army 7 vs Enemy 3" strength readout over a fight (visible units only, no fog bypass). Complements AI-277 gate. | M | 3 | 5 | Visible information only; no hidden stats. Numbers off by default in a competitive mode if the PvP lead wants a quieter UI. |
| I12 | Directional attack alerts | F14: "Workers under attack!" arrives with no direction | Edge-of-screen arrow in the direction of the attack with an icon (workers / army / building); tap to jump; two-tone audio cue. Extends the existing Last Attack button; the 3 s banner can stay. | S | 4 | 4 | Own side's combat only; equal for both seats. |
| I13 | Army groups as chips | No saved groups; TS has groups | Long-press the selection card to save it as chip 1 to 4 above the bottom panel; tap selects, double-tap selects and centres. Chips show a count and a mini icon. | M | 5 | 4 | Same limits for both seats. Matches the reference feature set. |
| I14 | Army type chips | F13: "7 Footmen x8" mixes the hero | Under ARMY add one chip per unit type present (Footmen 7, Archers 2, Hero) to select that type only; fix the group label to list the mix. | S | 4 | 3 | Same for both seats. |
| I15 | Forgiving target resolver | F8: tap Hall with workers selected did nothing visible | Tap resolution by intent: with an army selected prefer visible enemies within 48 dp; with workers selected prefer resource nodes and own buildings (tap own building = select it, press-and-hold = "send here"); highlight what will be hit on touch-down (before release). | M | 5 | 3 | Hit radius is the same for both seats; no tap advantage. |
| I16 | Drag-from-unit order | Arm/tap/cancel is 3 steps for the commonest order | Press-hold a selected unit and drag to a target: release on ground = Move, on enemy = Attack; a clear cancel zone (drop on the HUD). Shows the order preview line (I10) during the drag. | M | 4 | 4 | Not a computer helper. Risk: accidental orders; gate with the AI-016 "zero unintended orders in 30" test and a minimum drag distance. |
| I17 | Match start countdown | F6, F14: no time to read the board before a raid | 5-second 3-2-1 intro with a camera ease onto the base, the objective line and the race passive; economy and AI start together. In PvP both seats see the same countdown (synchronised). | S | 3 | 3 | Fairer start. The computer difficulty itself is not touched. |
| I18 | First-60-seconds checklist (practice only) | New players had to discover Gold, Train, Farm, Barracks | Dismissable chips: "Send workers to gold", "Train 3 peasants", "Build a Farm", "Build a Barracks". Completed by normal play; auto-hides after the first match or in PvP. Reuses the TS "Practice lessons" idea. | S | 3 | 3 | Off in PvP modes; it teaches rules only and gives no map information. |
| I19 | Resource strip with income and idle-gold nudge | F4, F12: unspent 2400 gold, no sense of rate | Resource strip shows +gold/min next to each number; a number pulses amber when above a threshold (for example 2x the cheapest unit cost) and idle producers exist. Tapping opens I02. | S | 3 | 3 | Own economy only. |
| I20 | Left-hand and size options | Reach on a tall phone; thumb zones | Setting: mirror the bottom card, and Large buttons (adds to AI-298 F2, never below 48 dp). Optionally swap minimap side. Stored locally. | M | 4 | 2 | Purely ergonomic; identical information and rules. No premium tier. |
| I21 | Haptics and audio signature | Little tactile feedback; alerts are visual only | Short vibration (Android, `navigator.vibrate`; iOS Safari has none) on: order accepted, "cannot do that", attack alert. Distinct audio ticks per order type and a low horn for an attack. Sound and vibration toggles in Settings. | S | 3 | 4 | Own events only. Do not use sound to leak enemy position. |
| I22 | Zoom steps with clamps | F10: unclamped zoom-in, small zoom-out | Clamp zoom to 3 named levels (Close, Normal, Far) and add a one-tap zoom cycle button next to BASE. Pinch snaps to the nearest level on release. (Default zoom, overview toggle and minimap are AI-269: take this inside that card, not separately.) | S | 4 | 3 | Same limits for both seats; Far reveals no extra fog. |

## 4. Top-8 shortlist (ranked)

Ranking = (ease + fun) first, then effort (S before M), then fit with the queued Codex cards (fewer file conflicts). Sorted:

| Rank | Idea | Why it is on top | Effort | Ease / Fun | Conflicts or dependencies |
|---|---|---|---|---|---|
| 1 | I03 Batch training and queue strip | Biggest tap saver in the opening, tiny change, matches the reference | S | 5 / 3 | New card area; coordinate with AI-273 (same bottom panel) and AI-265 slice 6. |
| 2 | I05 Reason toasts with a one-tap fix | F4 cost a real player time; teaches the rules; makes pop cap and no-gold obvious | S | 5 / 3 | HUD only. No sim change. |
| 3 | I01 Select all idle (plus I02 worker split panel as the follow-up) | F1 + F12: idle workers and a lopsided economy decide games | S (I01), M (I02) | 4 / 3 and 4 / 4 | AI-274 (auto-gather) overlaps; I01 is the manual version and still useful if AI-274 is declined. |
| 4 | I11 Combat juice | The fight is the fun; today it reads as stacked sprites. Highest fun gain | M | 3 / 5 | Gate with AI-277 combat readability; presentation only. |
| 5 | I13 Army groups as chips (with I14 type chips) | Control of two or three squads on a phone; matches the TS reference; fits PvP | M | 5 / 4 | Takes UI space: do after AI-265 slice 6 and AI-273. |
| 6 | I08 Camera follow | Fewer pans, more watching the fight | M | 4 / 4 | AI-269 touches camera zoom; keep input handling in a separate file. |
| 7 | I12 Directional attack alerts | Raids (F14) were noticed late; this is the phone answer to a small view | S | 4 / 4 | Extends Last Attack; AI-275 top bar, so do after it. |
| 8 | I15 Forgiving target resolver | Removes silent misses (F8) and builds trust; also supports the AI-016 zero-unintended-orders gate | M | 5 / 3 | Needs a 30-order tap test on the candidate. |

Next in line (not in the top 8): I04 global production sheet, I02 worker split panel, I07 smart ghost placement, I10 order ripple, I16 drag-from-unit order, I21 haptics and audio.

Suggested follow-up ids (proposals only; I did not edit the backlog): AI-3xx-A "Training UX: batch, queue strip, reason toasts" (I03, I05, I06); AI-3xx-B "Worker management: select all idle, split panel, income" (I01, I02, I19); AI-3xx-C "Combat feedback pack" (I11, I12, I10); AI-3xx-D "Selection and groups" (I13, I14, I15); AI-3xx-E "Camera follow and zoom steps" (I08, I22 inside AI-269).

## 5. Pending and unverified

- No physical Pixel 3 or iPhone. All performance, thermal, touch-to-feedback and 48 dp gates stay Pending (AI-011, AI-024, AI-298 F1/F2).
- Dismiss and Tear Down two-step confirmation is stated in the How to play text; not exercised. AI-298 F3 may be out of date; retest before AI-273 is specced.
- The Hard raid (F14) timing is bounded by driver latency; a human-speed Hard run on a device is needed before changing the difficulty. The computer's behaviour is not a PvP concern, but opening safety is.
- Frame-time p50/p95/p99, memory and load time were not measured in this assignment (S1 showed no visible stutter in screenshots; not evidence).
- Only Valorian and Sylvan were played; Hollow Legion corpse magic, Bloodfang and Ironbound command cards were not opened.
- TS reference observed in Chromium emulation only.

## 6. Exact next action

Coordinator: file the five follow-up cards above (or fewer), assign AI-3xx-A (training UX) first because it is small and conflict-light; send the Playtester a 30-order unintended-order test for I15/I16 candidates. Codex stays on AI-287/299/273/275/269/265 as queued.
