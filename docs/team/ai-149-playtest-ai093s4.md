# AI-149 playtest: AI-093 step 4 replay plus building attacks (AI-132 S4)

Game Playtester, 2026-12-10. Gameplay code untouched. Drivers and large captures are in `.tmp/ai149-*` and `.tmp/ai149-out/` (not committed). Small captures: `docs/team/ai-149-captures/`.

## Build and environment

| Item | Value |
|---|---|
| Source | `b3681ab` (AI-127a, AI-105 and AI-093 s4 included); repo HEAD `955cdff` |
| Served | `http://127.0.0.1:4200/` from `.tmp/ai093s4-unity-20261206/unity` |
| `Web.wasm.gz` SHA-256 | `9d60dd6f5bc5a64782824b59e6587cb4b5e9975d8ae449672f7e351232cdf304` (the served bytes match the staged file, checked at start and again on 2026-12-10) |
| OS / browser | Windows 10.0.19045, Playwright 1.65.1 Chromium headless, `GFX=gpu` (ANGLE d3d11) |
| Desktop layer | Unity Web desktop, 1440x900, DPR 1, mouse (left select, right order), camera: default 5,2.1 and ortho 12.8, arrow-key pan for the attack scenario |
| Mobile layer | Unity Web **emulated** mobile, Pixel 7 descriptor at 412x915, `hasTouch`, one-finger tap and box, two-finger pan by CDP `Input.dispatchTouchEvent` |
| Live reference | Not opened. All gaps below are labelled from the written Phaser rules in the AI-127a and AI-110 reports, so they are **source-only** parity claims, not live-compared. |

Not covered: physical Pixel 3, Android emulator (none attached): **Pending**, not passed. No frame-time or memory capture was taken in this pass (**Unverified**).

## Verdicts

| Scenario | Verdict | Class |
|---|---|---|
| 1. Orc from the menu, mouse 1440x900 | PASS 21/21 steps | actual-played |
| 1. Orc from the menu, touch 412x915 | PASS 21/21 game steps (the harness "errors" check flagged a Chrome touch-cancel warning from the CDP pan, see F-9) | actual-played |
| 2. Hard against Normal, Resume, result screen, PLAY AGAIN | PASS (both difficulties, mouse) | actual-played |
| 3. Building attack, mouse | PASS: Attack accepted, HP falls, razed, no replacement Grunt from the razed building. Two expectations differ at UI level (see below) | actual-played |
| 3. Building attack, touch | PASS on the third run after a defect (F-2) | actual-played |
| 4. Regressions: save/reload, AI-110 touch, unintended orders | PASS | actual-played |

## 1. Orc from the menu

Steps and timings are from game ticks (20 ticks is about 1 s) and wall clock since page load.

| Step | Expected | Actual (mouse / touch) |
|---|---|---|
| Orc card, PLAY | `AI093_SETUP player=orc`, `AI092_SETUP play ... orc vs human normal` | as expected, 502 ms / 437 ms from PLAY tap to card state |
| Start state | Great Hall, 2 Grunts, 3 Peons; enemy Town Hall, Footman, 3 Peasants | exactly that |
| First order (tap or click Grunt, then order ground) | accepted | accepted, 1.35 s / 1.40 s from select to order (driver pause included) |
| Gather: WORKERS, WOOD, STONE | `AI077_GROUP_GATHER reason=ok` | ok, tick 75 and 176 / 118 and 204 |
| Build War Barracks (BUILD, WAR BARRACKS, click or tap-tap on cell) | placed, finished by a Peon | placed tick 331 / 369, Ready at tick 520 / 540 |
| First recruit (Grunt) | `AI087_TRAIN kind=Grunt reason=ok` | tick 764 (46.1 s) / tick 787 (46.5 s). Bank-limited (gold 45 at start), not input-limited. |
| Second Grunt, Cleaver | ok | ok, ticks 807, 845 / 828, 865 |
| Spawns | Grunt, Grunt, Cleaver on seat 0, no Human kind | ok (tick 1080 / 1100) |
| Hunting Grounds, Spearman | placed, Ready, Spearman spawns (66 HP) | ok, Ready 75 s / 87 s, Spearman at tick 1560 / 1820. Whole scenario 87 s / 102 s. |
| SELECT ARMY | 6 units, no Footman wording | "4 Grunts · 1 Cleaver · 1 Spearman", correct |
| Touch: one-finger box, two-finger pan | box selects with no order; pan makes no order | `AI070_SELECT mode=box units=4`, no ORDER/TAP; pan produced no lines |

Orc save and resume (touch, Hard): reload at tick 300, Resume, then seats `orc,human`/`hard` and the same 6 own units, tick 340. PASS.

### Human art, text or colour on the Orc side (AI-095b inputs: confirmed, plus additions)

Confirmed against the step-4 report section 4:

1. **Own Grunts draw as blue Human soldiers** (blade art, blue tint) at both sizes. Capture `orc-mouse-army-human-art.jpg`. (Site 1, `FirstMatchKindArt.RaceOf`.)
2. **Own War Barracks draws as the blue Human Barracks** (the Great Hall is correctly red). Capture `orc-mouse-war-barracks-blue.jpg`. Same site.
3. **Cleaver, Spearman and Hunting Grounds are the purple "?" checkerboard placeholder** (Spearman and Hunting Grounds also in the selection panel icon). Site 2. Boar Farm not built in this pass: **Unverified** visually (card only).
4. Unit and building colour fidelity otherwise: Peons and Great Hall correct (red). The enemy Footmen look correct (blue).

Additions (new, not in the step-4 table):

5. **POP indicator and the HUD resource-icon strip use a blue POP square** for an Orc player. Low, cosmetic. May be intended as a neutral colour; flag for the Art Director.
6. **Selection panel title is clipped at 412 wide**: "HUNTING GROU" ends under the X button (capture `orc-touch-hunting-grounds-card.jpg`). Medium text fit defect on mobile; the long Orc name is the cause. Hunting Grounds is the only long name; "WAR BARRACKS" fit on the card but not checked in the panel on touch.
7. The menu itself is race-correct (Orc card red, bars icon). The "COMPUTER RACE" row reads "DEFAULT OPPONENT (HUMAN)", disabled, as designed.
8. Minimap dots follow race (D-093-04): own dots are red for the Orc player. Consistent, but the player's own colour on the minimap flips with race. Architect ruling still open per the step-4 report.

## 2. Hard against Normal (Human player, passive, mouse 1440x900, from the menu)

| | Normal | Hard |
|---|---|---|
| Seats from snapshot | `human,orc` / `normal` | `human,orc` / `hard` |
| First snapshot with a computer unit on Raid | tick 1620 | tick 1260 (-360 ticks, 18 s earlier) |
| Raiders | 2 | 3 |
| First Peasant killed | none before the Hall fell | tick 1520 |
| First Town Hall hit | tick 1960 | tick 1680 |
| Defeat | tick 3742 | tick 2258 |

These match the fixture pins (`AI027` 1601, `AI094_HARD` 1241/1661/2258).

Feel (subjective, for the specialists): Hard is a clear step up, because raiders go for workers first and the match is over in about 113 s of play if the player is passive. Normal gives about a minute more of warning. The raid has no on-screen warning in either case beyond the existing HUD.

- **Resume line after reload (Hard):** "Human vs Orc · Hard · First Land · 0:35 played · saved Dec 10 11:02" while the menu row also shows HARD selected. PASS. Capture `hard-resume-line.jpg`. The same line appears for the Normal save with "Normal".
- **Resume continues the match** (tick 720 after resume with seats `hard`).
- **Result screen** names races and difficulty: "Human vs Orc · Hard", "Your Town Hall has fallen.", columns HUMAN and ORC. PASS. Capture `hard-result.jpg`.
- **PLAY AGAIN keeps the setup:** new match seats `human,orc`/`hard` (and `normal` for the Normal run), tick 20. PASS.
- Result table: the 9th row ("Buildings razed") sits flush against the table bottom at 1440x900; a 10th would clip. Cosmetic, low.

## 3. Building attacks (AI-149 / AI-132 S4)

Set up as Human against the Orc computer on Normal. **The literal scenario "two Footmen right-click the War Barracks" does not work as a first move.** Two attempts: one marched the Footmen at tick 25 and one walked up at tick 190. Both times the Footmen died to the Grunt guard (3 Grunts by tick 360, 2 earlier). The test then used a 6-Footman army (Barracks built, 4 Footmen trained, gold-limited, tick 1040), an attack-move to clear the guard, and then the order below.

| Check | Expected | Actual mouse (1440x900) | Actual touch (412x915) |
|---|---|---|---|
| Attack on the visible War Barracks | accepted | `AI127_RIGHT kind=Attack ... units=6 target=12 reason=ok` | `AI110_TAP kind=Attack ... units=5 target=12`, `accepted=5` (third run) |
| HP falls | yes | 502 to 430 to 274 to gone | 286 to 106 to gone |
| Destroyed | yes | tick 1580, 72 ticks (4.0 s) after the order, 6 Footmen | tick 2540, 3.9 s |
| No new Grunts from it | yes | Its queue was 3 when hit and nothing came out. After 300 ticks Grunt id 22 appeared, but the computer had **rebuilt** a War Barracks (id 21) in that time and it came from that one. | none in 300 ticks, nothing rebuilt in this run |
| Own building rejected, "That target cannot be attacked." | text shown | **Not reachable by this path.** Armed ATTACK on the own Town Hall: "That is your unit. Tap an enemy. ATTACK stays armed." (no order). A plain right-click on the own Hall is a **Move**. No Attack line either way, so nothing wrong happens; only the quoted text differs. | same (AI-110 step 07 re-passed) |
| Fogged building rejected, "Target is hidden by fog. Scout it again." | text shown | **Not reachable by this path.** Armed ATTACK on the fogged barracks: "Tap an enemy to attack. ATTACK stays armed." A plain right-click on it is a **Move** onto its cell (Footmen walked in and met the guard). Seen in every run (5 mouse and touch runs). | same message |
| Attack on a worker | n/a | not tried | A tap on an enemy Peon gives `AI087_ORDER order=Attack accepted=0 ... That target cannot be attacked.` So this text is reachable on a worker (the known worker-attack gap, AI-127a open item). |
| Target ring and HP bar on a building | | The selected Footmen carry the yellow ring. **The targeted building shows no ring of its own.** A thin red/green HP bar appears above it as soon as HP is under max (capture `building-attack-full.jpg`), and fire at 50% HP (`building-attack-crop.jpg`). On the destroyed building, no rubble, notice or sound cue: it just disappears. | similar; the bar is the same thickness at 412 and is very small |

Fog and own-building texts come from the Simulation `Issue` path and are fixture-covered, but the pointer layer filters those cases first. This is **not a defect**; the Game Coder or coordinator should know that the quoted expectations cannot be met through the UI as written.

## 4. Regressions

- Save and reload mid-match: Human Hard and Normal, Orc Hard (above). All three resume with the same seats and units. PASS.
- AI-110 touch driver `.tmp/ai110-touch.mjs` at 412x915 on 4200: **PASS 17/17** (tap, double-tap same-kind, ground tap order, one-finger box, deposit gather, X empties, armed friendly toast, MENU+SAVE in the same frame x5 with no order, placement drag cancel, two-finger pan safe, finger lifts first, pinch, no mouse paths).
- Unintended orders: in all touch runs here, box and two-finger pan produced no ORDER or TAP line. Counts: 5 MENU+SAVE same-frame races, 3 two-finger pans (in the Orc run, AI-110 step 11, and 13), 0 unintended orders in about 40 touch attempts. This is emulated touch only. The AI-011 30-attempt gate on a physical Pixel 3 stays **Pending**.

## Findings

| ID | Severity | Finding | Repro | Class |
|---|---|---|---|---|
| F-1 | High (Orc art) | Own Grunts and own War Barracks draw as Human blue art and Cleaver, Spearman, Hunting Grounds are "?" placeholders. Already known (AI-095b). Confirmed. | 3/3 runs | parity (Phaser has Orc art) |
| F-2 | High (touch) | **A tap on a building the army is standing on selects a Footman and drops the group, instead of ordering Attack.** 6 of 7 tap offsets around the barracks with an army on it selected a Footman (`AI023_SELECT unit=16/17`). Rule 8 of AI-110 (own unit under the tap wins) is what does this. It worked once the army stood 3 to 4 cells away, and the armed ATTACK button also took the tap (rule 4). So the player has to step back, or use ATTACK, to attack a building the army is crowding. | 2/2 crowded runs | QOL (Phaser's tap is also nearest-first, per the AI-110 reading, **unverified live**) |
| F-3 | Medium | Plain right-click or tap on a fogged enemy building is a Move, and armed ATTACK says "Tap an enemy to attack". Neither the sim text "Target is hidden by fog. Scout it again." nor "That target cannot be attacked." (own building) shows. | 4/4 | QOL |
| F-4 | Medium | No feedback ring on the targeted building, no destruction effect or notice. HP bar is thin. | 4/4 | QOL (AI-127a already lists it) |
| F-5 | Medium (balance) | Two Footmen cannot take the War Barracks at Normal: the guard kills them. The brief's scenario needs about 6 Footmen. | 3/3 | balance note, not a defect |
| F-6 | Medium | The computer rebuilds a War Barracks within 300 ticks of losing it, and gets a Grunt out. The razed one produced nothing, as required. | 1 of 2 successful runs | observation |
| F-7 | Medium | Mobile: Hunting Grounds selection-panel title is clipped ("HUNTING GROU"). | 1/1 seen at 412x915 (not retested at other sizes) | defect |
| F-8 | Low | POP square is blue for an Orc player. Result table is flush at 9 rows. | seen | cosmetic |
| F-9 | Low | The harness flagged "Ignored attempt to cancel a touchstart event with cancelable=false" for one touch run (Orc, two-finger pan by CDP while scroll was in progress). It was not in the AI-110 runs, and no page errors. Probably driver or emulation noise. | 1/3 touch runs | environment, unverified |

No cosmetic proposals were tested, so there is no check of competitive advantage this time.

## Pending / unverified

- Physical Pixel 3: touch gate, lifecycle, performance, thermal. Pending.
- Frame time and memory under the Orc build: not captured.
- Live-site comparison: not run. Parity labels are from written sources.
- Boar Farm in play, Orc Easy, Orc against Hard match, and the Scout.
- Easy difficulty feel.

## Exact next action

Coordinator: send F-2 (touch tap on a building crowded by own units) and F-7 (panel title clip) to the Runtime lock holder with F-3 and F-4 as one small card, send the F-1 confirmation to AI-095b, then ask the Game Coder to confirm that the two quoted reject texts are fixture-only. Then run a physical-device touch pass when a Pixel 3 is attached.
