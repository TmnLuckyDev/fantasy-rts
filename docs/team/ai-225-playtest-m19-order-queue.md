# AI-225 Playtest: milestone 19 tick-boundary order queue (m19 `ed94bd2`) vs milestone 18

Date 2026-12-15 to 2026-12-17. Tester: Game Playtester. Not committed. Evidence: `c:\projects\Ash and Iron\unity\Logs\ai225-order-queue\` (screenshots, `lat-*.json` per-trial latency, `rl-*.json`). Drivers (throwaway): `.tmp/ai225/*.mjs`.

## Builds and environment

| Item | m19 | m18 |
|---|---|---|
| Source | `ed94bd2`, http://localhost:4220/ (not stopped) | `7109951`, `.tmp/playtest18-20261215`, served by me on 4232, now stopped |
| `Build/Web.wasm.gz` SHA-256 | `63fa4f2469f71e8dad65411516376524e0fecdcc24d4c9f9b31def84f844908e` (served bytes equal the staging copy) | `9861e0ccbdb3c68cecc16a80cf1b6b4be5db4026723ad25a3631bbbcdc6d113a` |
| Layer | Unity Web, emulated mobile (Pixel 7 descriptor, `hasTouch`, `isMobile`), 412x915 portrait (main) and 915x412 landscape (smoke) | same |
| Input | emulated touch (CDP `Input.dispatchTouchEvent`, Playwright `touchscreen.tap`) | same |
| OS / browser | Windows 10.0.19045, Playwright Chromium headless, **desktop GPU (D3D11, `GFX=gpu`)**, DPR 2.625 | same |
| Matchup | Valorian vs Orc computer, Normal, First Land (default); Sylvan (Elf) session for name fit and hero | same for latency |

Software-GL run first: the headless renderer was CPU bound (frame p50 288 ms), useless for a 50 ms question. All numbers below are from the GPU runs (frame p50 8.5 to 9.2 ms, p95 12.7 to 12.9 ms). This is a desktop GPU, not a phone: absolute values do not transfer to a Pixel 3. Physical Pixel 3 gates (touch latency, performance, thermal) stay **Pending**.

## 1. Order acknowledgement latency (Actual-played, measured)

Method: an `addInitScript` hook wraps `requestAnimationFrame`, records the pointerdown time (page clock) and, after each Unity frame, a 1/4-scale luminance copy of the canvas. For each trial the first frame after the tap whose pixels differ from the last pre-tap frame in a region around the target (marker) is taken. Move order to one footman, 12 trials per session, ping-pong between two ground targets, 2 sessions per build alternating (m18, m19, m18, m19), n=24 per build. The marker region and the unit region changed on the same first frame in every trial, so the number is "first visible feedback" for marker and unit pose together. Real unit displacement starts at the next simulation step; not separable at this sampling (Unverified).

| Build | n | min | median | mean | p90 | max |
|---|---|---|---|---|---|---|
| m18 | 24 | 23 ms | 25 ms | 25.7 ms | 30 ms | 33 ms |
| m19 | 24 | 23 ms | 27 ms | 35.4 ms | 57 ms | 59 ms |

m19 values cluster at about 24, 42 and 58 ms: the 60 Hz frame grid plus 0, 1 or 2 frames of waiting for the 50 ms tick (3 frames at 60 Hz). Mean delta +9.7 ms, worst delta +26 ms. The theoretical 0 to 50 ms is bounded by the frame rate: on a 30 fps device the wait is 0 to 50 ms plus a frame, so expect a mean of about +25 ms there (inference, Unverified on device).

**Verdict on the delay: acceptable.** Measured touch-to-first-feedback p90 57 ms, max 59 ms on m19, inside the AI-014 budget (p95 <= 100 ms) with margin; extra cost vs m18 is about +10 ms mean, +26 ms worst on this host. Subjectively the difference is below what I would call perceptible at 17 ms frames; I did not run a blind feel test and the specialist owns the final feel call. Re-measure on the Pixel 3 (Pending).

Lost / doubled / stuck-state checks (all m19, touch, portrait):

| Case | Expected | Actual | n |
|---|---|---|---|
| 3 x Peasant (Hall) with 120 ms gaps | queue 3, pop +3 | Queue 3, "Peasant queued ... Queue 3", pop 8/10 | 1/1 |
| 3 x Peasant with 0 ms gaps | queue 3 | **Queue 1** (two taps never reached the game) | 1/1, not compared on m18 (Unverified whether m18 differs; likely same-frame tap coalescing in the input layer, not the queue) |
| 3 x Footman + Pikeman (150 ms) then Cancel newest | queue 4 then 3, refund | Queue 4, pop 9/10, then Queue 3, gold refunded | 1/1 |
| CONFIRM Barracks (0 ms double) | one foundation | one foundation, ghost gone, notice "BARRACKS foundation placed. The Peasant is on the way." | 2/2 |
| CONFIRM wall line (0 ms double) | one line | 5 segments, stone 660 to 520 (5 x 28), no stuck ghost | 1/1 |
| CONFIRM UPGRADE (3 taps, 60 ms gaps) | charged once | wood -150, stone -70 once; sheet shows "UPGRADING 6%", button disabled | 1/1 |
| Research START Weapons then START Armor (60 ms) | second rejected | Weapons started (-85g -23w); Armor "LOCKED", toast "The Blacksmith is already researching."; no charge; sheet stays consistent | 1/1 |
| CONFIRM DEMOLISH (60 ms double) | one demolish | Farm removed, cap 20 to 10, card reverts to the previous selection | 1/1 |
| Windstride (60 ms double tap) | one cast | one ability timer, button "Windstride Active" | 1/1 |
| Attack armed, tap own unit | reject, stays armed | "That is your unit. Tap an enemy. ATTACK stays armed." Attack stays amber | 1/1 |
| Reload 600 ms to 2.5 s after a Move order | order in the save | order saved in both builds (Move to the new target) | m19 3/3, m18 3/3 |
| Reload 0 to 400 ms after an order | n/a | not reliably saved in either build (IDB sync lag, driver also failed to give the order in that run); no m18/m19 difference observed | Unverified |

No armed button stuck, no stuck ghost, no double CONFIRM, no wrong state after a rejected order was seen.

## 2. All order types (m19, Actual-played unless noted)

| Order | Result |
|---|---|
| Move (group and single) | works, "Group move accepted (5 units)." portrait and landscape |
| Attack | explicit Attack + tap on own unit rejected correctly; a real tap on a grunt was not achieved (the fight resolved before my tap, driver lag). Footmen auto-engaged (state `Defend`). Explicit Attack on an enemy: **Unverified** this run |
| Attack-move | button present, not tapped. Unverified |
| Gather | tap tree gives Gather and delivers (wood rose); Gold button via Workers group works |
| Return cargo (tap own Hall with a loaded worker) | "Resource delivered." and worker resumed gathering. Worked (n=1) |
| Build two-tap (info tap, place tap, ghost, CONFIRM) | works (Barracks, Blacksmith, Farm). A tap on blocked ground leaves no ghost; the next card button then lands on whatever card is shown (driver artefact) |
| Resume foundation (tap foundation with a worker) | works, HP progressed |
| Wall line | works, 5 segments, "WALL start is clear. Tap again or CONFIRM, then pick the end." |
| Train and Cancel newest | works |
| Research | works (above) |
| Hall upgrade (HALL TIERS on) | works; the sheet stays open and shows progress |
| Rally | works on Hall and Barracks; rally onto a stone deposit: workers move, no auto gather (as in the m16 report) |
| Hero cast (Elf Windstride) | works; hero trained from Ancient Grove, cast, "Active" |
| Unit ability | only Windstride seen (hero). Thorn Guard has no ability button. Other abilities Unverified |
| Ferry board/unload | **Pending**: needs a water map and Harbor; lobby MAP toggles First Land / Ashford Expanded, not played |
| Demolish | works (two-step, "No refund") |
| Save + reload mid-order | works from 600 ms after the order (parity with m18) |
| Pause/menu edge | source read: orders while `paused` are rejected before queueing; a queued order is flushed by `Save()` and `OnApplicationPause`. Not played |

## 3. m18 features on m19

| Feature | Result |
|---|---|
| One-finger pan on empty ground | works, selection kept, no stray order (Hall stayed selected) |
| BASE button | re-centres on the Hall |
| Name fit | "A. GROVE" fits ("ANCIENT" truncation gone); "FAELAR" not checked on the card |
| First Land opening | 180 / 110 / 60 gold/wood/stone, pop 5/10 (screenshot `a19-start`) |
| First raid | Normal: grunts near the Hall at about tick 3720 (3:06), first Hall damage by tick 3960 (3:18), consistent with a 3:00 raid time plus walk (state-read) |
| Attack alert | "Base under attack!" banner (amber) and a minimap marker while the Hall was hit; "Units under attack!" when 3 troops were hit; "LAST ATTACK" button visible. A two-footman skirmish raised no banner (rule needs 3 distinct troops) |
| Passive play | with no orders the Hall fell about 4:45 game time (one raid, 3 grunts) on Normal; economy ran but stone stayed 15 because no worker was on stone |

## Findings

1. **Low, parity risk (Unverified vs m18): rapid zero-gap taps are dropped.** Repro: select Town Hall, three back-to-back Peasant taps with 0 ms gap; Queue shows 1. With 120 ms gaps all three register. Probably frame-level tap coalescing in the input layer; I did not run m18 with the same driver, so I cannot say it is new. Humans cannot tap at 0 ms; n=1.
2. **Low, cosmetic, both builds:** the top message line is overlapped by the BASE button (first text row clipped in every screenshot, same on m18), the toast clips on both sides ("is your unit. Tap an enemy. ATTACK stays ar"), the unit card truncates ("CARR", "3 Bladedancers · 1 Thorn Guard · 2"), and in landscape the area left of the map is flat grey instead of fog black. Evidence `lat-m19-r2.jpg`, `i-attack-done.jpg`, `i-3builds.jpg`, `e-army.jpg`, `l-play.jpg`.
3. **Low, behaviour note:** after CONFIRM UPGRADE the sheet stays open (button disabled with progress) and the Hall card slot becomes "Upgrading n%", which re-opens the sheet when tapped; a second tap meant for the next card can land there. Not compared with m18.

## Critique, strengths, mobile feel (emulation based, no device)

Strengths: the queue introduces no visible loss or duplication in 10+ rapid-tap cases; rejections are surfaced with toasts and leave armed/sheet state consistent; confirm-gated destructive actions (demolish, upgrade, build) make double-tap harmless; alert banner is clear; Army/Workers buttons are reliable. Critique: message line and toast clipping make the main feedback channel partly unreadable; new workers still idle after rally onto a deposit; passive early defence is thin (one 3-grunt raid ends the match at 4:45). Feel: on a 60 Hz desktop GPU the m19 delay is not noticeable in the numbers (about 1 frame on average); the real risk is a phone running at 30 fps, where up to 50 ms plus a frame accrues, still below the 100 ms budget but needs the Pixel 3 run.

## Pending / unverified

Pixel 3 and Android emulator (none attached); explicit Attack and Attack-move on a live enemy; ferry board/unload; other unit abilities; 0 to 400 ms reload race (IDB lag hides it); m18 comparison of the 0 ms tap coalescing; landscape latency (only a smoke move order, accepted); pause-versus-queued-order race (source read only); 30-attempt unintended-order gate.

## Exact next action

Game-rts-gameplay-expert (card gate AI-021): accept the one-tick delay on this evidence (mean +10 ms, worst +26 ms at 60 Hz) and schedule the Pixel 3 touch-to-feedback measure under AI-011; propose follow-ups: AI-226 message-line vs BASE overlap and toast/card truncation fix (cosmetic), AI-227 playtester re-run of finding 1 on m18 and m19 with identical zero-gap taps.
