# Ash & Iron handoff: current state

This file is the single entry point for resuming the Unity rewrite, whether the next session is Claude or Codex. Read it before doing anything else. The coordinator updates it at every handoff. A date older than today means the state may have moved on, so check `git log` and [the checkpoint](checkpoint.md).

**Updated:** 2026-12-07 (day 3), by Claude (coordinator). The user updated the master plan to a 1,000-unit scale target (VAT, GPU instancing, Flow Fields, battalions). AI-150 is writing the scale architecture.
**Branch:** `ai-004-first-unity-match`. Push after every landed change.
**Unity:** 6000.6.5f1, project in `unity/`.

## 1. What the user wants

These goals are in priority order.

1. **Play like the old game.** The deployed Phaser/TypeScript game at **https://ash-and-iron.onrender.com/** is the gameplay reference. It is well tested, and the user wants the Unity version to play about the same way, with much better graphics and some QOL improvements. For any gameplay question, look at what that game does first. [AI-128](ai-128-live-reference-playtest.md) maps it feature by feature. The source of the same game is in `src/`, which is read-only for Unity work.
2. **Follow the master prompt.** [unity-parity-prompt.md](unity-parity-prompt.md) sets the delivery order:
   - L1: main menu, then solo match, then save and resume, then victory, then back to the menu, plus the stutter fix.
   - L2: HUD, touch, minimap, alerts, production and the first practice lesson.
   - L3: groups, heroes, tiers and five races.
   - L4: maps, Control Points, naval play, stats and load testing.
   - L5: online play.

   A feature is done only when a player can reach it through the normal menu and its reject, cancel or recovery case has been tested.
3. **Track parity.** [parity-matrix.md](parity-matrix.md) records the status of each feature. Every accepted difference from the reference goes in [deviation-register.md](deviation-register.md).
4. **Control scheme (user decision, 2026-12-06):**
   - **Mobile:** one finger drag draws a selection box, and one finger tap selects. Two fingers pan the map, and pinch zooms.
   - **PC:** the left mouse button selects with a click and box-selects with a drag. The right mouse button orders the selected units: move, attack or gather.
   - Cards: AI-127 (PC, together with the Codex merge), then AI-110 (mobile).
5. **The user's 12-05 requests:**
   - pick a race before the match
   - readable combat animation
   - an idle-worker button and box selection
   - placing a building by selecting a worker first
   - a less cluttered bottom HUD that shows only the commands that fit the current selection

## 2. Where things stand

### Landed and pushed

These are listed newest first.

- **AI-151 scale lab (S1-S5):** a 1,000-unit battle with the cheap looks, served at http://192.168.1.222:4210/ for the user's phone-browser test.
- **AI-149 playtest:** AI-093 s4 (Orc playable, difficulty live) and building attacks pass on mouse and emulated touch; findings went to AI-146, AI-148 and AI-095b.
- **AI-117b:** the Simulation can run a match on the Ashford Crossing Classic map (`NewMatchOnMap`), with the A* walk and the AI-130h raid guard. Nothing in the menu starts it yet (AI-143, AI-144). 363 keys.
- **AI-151 S4:** scale lab battalion script W1-W5 on port 4210.
- **AI-129:** HP bars sit above the head, buildings under 50% HP burn (including the Town Hall), the crowd ring and flash cap are in, `?fxhold=1` slows effects, and the AI-095 polish is done. Served on port 4199, and the Art Director is re-reviewing it.
- **AI-138:** a balance guard that compares Unity values with a snapshot of Phaser `src/`. The only difference is the Scout radius (D-138-01, fixed by AI-138a).
- **AI-110:** mobile controls. One finger drag box-selects. A one-finger tap selects, or orders the current selection through the same resolver as the PC right click. Two fingers pan and pinch. A double tap or double click selects every unit of that kind. The AI-087c fixes are included. Served on port 4197.
- **AI-094:** difficulty knobs for Easy, Normal and Hard. Normal is byte-identical. The Runtime row that turns difficulty on in the menu is still pending. **Open issue:** a Grunt can never strike a Peasant (reach 31 against 32), and the Architect is ruling on it.
- **AI-137:** an integer A* library in `Simulation/FirstMatchNav.cs`. Path costs match Phaser `findPath` on Classic. It is not wired into the match yet; AI-117b does that.
- **AI-117a:** Ashford Crossing Classic map file (88x40) and a pure loader, not wired into `NewMatch` yet.
- **AI-127:** the Codex branch is merged. PC controls: left click selects, left drag box-selects, right click orders by target (move, attack, gather, resume, repair). The wheel and arrow keys move the camera. Melee swings show on the strike tick. Served on port 4196.
- **AI-092:** main menu with race cards (Orc still locked), RESUME, a replace-save confirm and a result screen with stats. Served on port 4191 together with AI-087.
- **AI-087:** contextual command card. The bottom HUD shows only the commands that fit the selection, and the MENU sheet holds PAUSE, SAVE and NEW. It also includes AI-093 step 0: `MatchState` is now in `Simulation/FirstMatchState.cs`.
- **AI-095:** original art for Pikeman, Archer and Archery Range.
- **AI-093 step 1:** race and role table. It changes nothing in a normal match, and its review passed.
- **AI-089:** combat animations. The art review found two problems to fix: HP bars cover faces, and building fire is not readable.
- **AI-097:** Phaser gather timings.
- **AI-090:** symmetric CallDefenders.
- **AI-099**, **AI-075** (placement UI), **AI-081** (Pikeman and Archer), **AI-083**, **AI-080** (match stats), **AI-079** (repair), **AI-076**, **AI-077**, **AI-074**, **AI-072** and **AI-073**.

The fixture run is `FirstMatchFixtureVerifier.RunOpeningEconomy`. On a pass it prints the marker `AI004_OPENING_FIXTURES_SUCCEEDED` with 373 keys, all set to 1. It must also print these baseline lines unchanged:

```
AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954
AI083_PASSIVE end_tick=3742 outcome=Defeat
```

### Done but not yet on the branch

| Card | Where | What is left |
|---|---|---|
| Codex branch `playtest/desktop-controls-20261205` | 7 commits, the newest 1165029: desktop RTS controls, melee swings, and earlier versions of AI-089, AI-090 and AI-092 | **AI-127** integrates it. Take AI-092 from `0769473`, not from 98f1a36. Codex's `ai-100-desktop-mouse-controls.md` needs a new number, because AI-100 is the stutter card. |

### In progress (all paused at the 2026-12-06 night stop; each has a checkpoint in its report)

| Card | Where it stopped | Exact next action |
|---|---|---|
| AI-093 step 4 (holds the Runtime writer lock) | Unlock Orc in the menu, wire the race through the Runtime (F-093-05 and -08), and enable the difficulty row | Opus coder; build on port 4200; report in `docs/team/ai-093-step4-runtime.md`, including the list for AI-095b |
| AI-134 (playtest) | Pacing and match-length probe, Phaser against Unity, scenarios S1-S4 | Sonnet playtester; `docs/team/ai-134-pacing-probe.md` |
| AI-094 (Simulation chain) | Difficulty: four knobs, no bank bonus, Normal byte-identical. AI-093 steps 1-3 are done and passed review | Sonnet coder; report in `docs/team/ai-094-difficulty.md`; next on this chain: AI-127a |
| AI-087 replay | Partial: steps 1–9 played with touch at 412x915. The background run finished after the commit, so its output in `docs/team/ai-087-captures/run1/` (frames 18–21, `drive.json`, `logs-*.txt`) was committed at the night stop and probably holds steps 10–12. | Read those logs, then run steps 10–12 and the 420x740 and 320x568 passes. Do the 10-minute comparison with the Phaser game. Check findings 1 and 2: the box select caught 5 units, and MOVE aimed at Footman 6 went to unit 5. |
| AI-128 live reference | Partial: desktop only. It played Normal to Victory (36:42) and Hard to Defeat (1:41), covering menus, maps, races, economy, tiers and heroes. The top 10 gaps are in the report. | Run `.tmp/ai128-server.mjs mobile` for a 412x915 touch pass, then Practice "First orders", Leave and Resume, hero recruitment at Town Hall level 3 with a combat close-up, and the Normal AI's first-attack time on Ashford Crossing Classic. Open finding: the Normal AI never attacked in 36 minutes. |
| AI-075 touch replay | The mouse pass is complete and passes. Touch tap-tap, pan and pinch are not verified. | Run `SHORT=1 node .tmp/ai075-play.mjs touch 412 915` against 4189. |

**AI-100 stutter: measurement done** (`02836ad`). It is **not reproduced** on a quiet desktop with hardware graphics: no frames over 33 ms, and no snapping to the 20 Hz tick. Hitches appear only when the host CPU is at 90% or more. A cause on a phone has not been checked. A new card, **AI-100a**, should print `AI025 F` frame lines and a per-frame position line for the selected unit on the Web console, then repeat the test on a Pixel 3. AI-111 (the stutter fix) is on hold until a device capture exists.

### Two serial chains that run in parallel (D-130-08)

**Runtime writer lock.** Only one card at a time may edit `FirstMatchRuntime.cs`, `FirstMatchHud.cs`, `FirstMatchGesture.cs`, `FirstMatchSelection.cs`, `FirstMatchPlacement.cs`, `FirstMatchCommandCard.cs`, `FirstMatchSetup.cs` or `FirstMatchFlow.cs`. The order is:

1. ~~AI-127~~ (done).
2. ~~AI-110~~ (done).
3. **Lock-window commit, now in progress**: the AI-093 step 4 Runtime part. It includes the switch to `NewMatch(setup)`, unlocking Orc, F-093-02, and every site in the step 3 report plus F-093-08: the Great Hall card at CommandCard :122, the Hunting Grounds card at :137, the text at Runtime :366, the Cleaver swing at CombatFx :104 and :242, and the corpse tint at :428. This also covers the F-093-05 sites from the step 2 review (the Human-only build and train paths in CommandCard, Placement and Selection, plus structure and minimap checks). AI-095b supplies the Orc art.
4. **AI-102a/b**, then **AI-104**, then **AI-106**.
5. **AI-130j**, then **AI-130k**.

**Simulation chain.** This chain covers `Simulation/*` plus the fixture verifier, one card at a time. The order is:

1. **AI-093 step 2**, in progress on Opus. It closes F-093-01, -03 and -04.
2. **AI-093 step 3**.
3. ~~AI-094~~: done (311a6d1), review in progress.
4. **AI-105**: the Simulation part, including the `progression` bool.
5. **AI-127a**, in progress: the reach floor (D-094-01), then attacks on enemy buildings.
6. Then, per D-133-08: **AI-105**, **AI-091** (missiles), **AI-117b** (map, with AI-137 and AI-130h), **AI-143** (skirmish start), **AI-135** (computer economy and waves), **AI-136** (strategies), **AI-140** (speed), the Simulation part of **AI-039**, **AI-130** b-i and **AI-141**.

### Ready when their blocker clears

- **AI-130** (in progress, spec only): tiers, research, hero gating and real difficulty behaviour, taken from `src/`. It will propose AI-130a and later cards.

- **AI-129**, after AI-127: art fixes. It moves HP bars off faces, makes building fire readable, enlarges the selection ring in crowds, and polishes the AI-095 art.
- **AI-100a**: Web telemetry for frame times and unit positions. Sonnet can do it, but it touches Runtime and so must wait for the writer lock.
- **AI-111**: the stutter fix, on hold until AI-100a and a device capture.
- **AI-103**: an end-to-end journey test.
- **AI-094**: difficulty.
- **AI-096**: race parity runs.
- Also waiting: AI-107 to AI-113, AI-125 and AI-126. See [the backlog](backlog.md).

### Waiting on the user

- **AI-043:** approval to edit `src/client/art.ts`, `battle.ts` and `unity/scripts/export-reference-art.mjs`. No agent may touch these files until the user approves.
- **AI-050 and AI-055:** these need real players.
- **AI-011 and AI-063:** these need a Pixel 3 device.
- **Mobile:** whether a match should pause when the app comes back from the background.

## 3. Working rules

- **Communication.** Talk to the user in Danish. Write the docs in English.
- **Staging work.** Work in a staging worktree at `.tmp/<id>-unity-<date>`. Rebase onto HEAD, keep every fixture marker key, then cherry-pick clean commits into the main checkout. Never commit `.tmp/`.
- **Before committing in the main checkout,** check that `.git/CHERRY_PICK_HEAD` does not exist, because another agent may be mid-pick. `git add` only your own paths.
- **Pushing.** On Windows, push from PowerShell: `$env:GIT_TERMINAL_PROMPT='0'; git push -q`. Pushing from Bash fails on credentials.
- **Unity batch runs.**
  - Executable: `C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe`.
  - Use `Start-Process -PassThru` followed by `.WaitForExit()`. `-Wait` can return early.
  - Quote the `-projectPath` and `-logFile` values.
  - To save import time, copy `Library` from an earlier worktree.
- **Checking edits.** Check every edit with `git diff`. A multi-line replace that ignores CRLF line endings once failed silently.
- **Web build and serving.**
  - Build: `FirstMatchWebBuild.BuildWeb`. It prints `AI018_WEBGL_BUILD_SUCCEEDED`.
  - Serve: `node scripts/serve-web.mjs <port>`, run from the worktree's `unity/`.
  - Smoke test: `node scripts/check-web.mjs <url> --mobile`.
- **Simulation and saves.** The Simulation is deterministic: an integer tick at 20 Hz. Save changes use optional versioned blocks and keep `revision=1`. Use Opus for work on determinism, the save format and gate verdicts, and Sonnet otherwise.
- **Art.** All art is original. Warcraft III is a style reference only. No pay-to-win and no ad breaks.
- **Usage.** At 95% Claude usage, stop starting new work, checkpoint every agent and hand over through this file.

## 4. Next actions

**User brief (2026-12-11): Ashford skirmish + Town Hall progression and research.** Build playable features and keep testing short (see "Test budget" in README). Scope:

- **Delivery 1, Ashford as a playable skirmish:**
  - AI-144 (running): menu map choice, map drawing and fog, saves, and Resume/Play Again keeping map, race, difficulty and settings.
  - AI-135 (running): the computer gathers, trains workers, builds Barracks, Farms and ranged production, defends, sends growing mixed armies and recovers.
  - Item 3, the visible fixes:
    - AI-147, attack a visible enemy worker (Simulation, first step of the AI-130 agent);
    - AI-148 + AI-146, the crowded-building tap, a discreet attack-target marker and clipped titles (Runtime + CombatFx, after AI-144);
    - AI-095b, Orc art for Grunt, War Barracks, Cleaver, Spearman, Hunting Grounds and Boar Farm (KindArt + Presentation, after AI-144, in parallel with AI-148).
- **Delivery 2, progression:**
  - AI-130b..i (running in staging, Opus; lands after AI-135): hall L1-5 from TypeScript (overrides the spec's L1-3), all six research lines including Troop Speed, ×3 per level, the save block, and computer investment.
  - Then AI-130j, the Runtime UI: an Upgrade button between Train and Deselect, a compact sheet with a separate confirm button, the research UI, and a tap outside the sheet closes it without issuing an order.
- **Hand-off:** a playtest branch plus a Web build on localhost:4220, with a short list of what to try and what is missing.
- **Out of scope:** new races, heroes, navy, Control Points, Photon and ScaleLab integration.

**Usage stop, 2026-12-10 (95%).** See the newest checkpoint entry. AI-135 and AI-106 are checkpointing on their staging branches. Next steps:

1. Resume AI-135 and AI-106.
2. Patch the scale-lab analyzer (F1 rule).
3. Run AI-144.
4. Build the skirmish playtest on port 4220.

**User request (2026-12-10): skirmish playtest branch.** When the running cards finish (AI-143, AI-106, AI-129d, AI-151 S5), pause other queued work and assemble a playable skirmish build in this order:

1. AI-143 lands (Simulation).
2. AI-144 (Runtime lock, Sonnet) draws the map and lets the menu or settings screen start a normal skirmish on Ashford Crossing.
3. Cut branch `playtest/skirmish-20261210` from the integrated head and push it.
4. Build Web from it and serve it on a fixed port (4220), on the LAN as well.
5. The Playtester smoke-tests one full skirmish.
6. Give the user the URL.

**Update (user, 2026-12-10):** AI-135 (computer economy, production and growing waves) is included. After AI-143 lands, AI-135 runs on the Simulation chain at the same time as AI-144 on the Runtime lock. The branch is cut after both land.

0. **Usage stop, 2026-12-07.** Resume four agents after 20:10: AI-093 s4, AI-091, AI-129c and AI-151. Where each stopped is in the newest checkpoint entry. Codex can take over any of them from its staging worktree under `.tmp/`; the same card IDs and rules apply.

1. **New master plan (2026-12-07):** [unity-parity-prompt.md](unity-parity-prompt.md) now requires 1,000 live, active, simultaneously visible units on mid-range phones. A URP + VAT + GPU-instancing + Flow Field prototype must pass on a physical phone before full content production. The Pixel 3 100v100 target becomes a separate smaller-battle track.
2. **AI-150 (Architect, done ca5eb66; see [ai-150](ai-150-scale-architecture.md)):** AI-151 (scale lab in `unity/ScaleLab/`, URP Web, LAN port 4210) and AI-154 (battalion rules) are in progress. Then AI-152, AI-153, AI-155, AI-156, and the phone-browser gate AI-157. Original description: the scale architecture, updates to `docs/architecture.md`, `MAALEPLAN.md` and the SL cards, and cards AI-151 onward. Its first card is the scale-lab prototype in its own file area, outside the Runtime lock and the Simulation chain.
3. **Resumed after the usage reset:**
   - AI-093 step 4 (Runtime lock, build on port 4200).
   - AI-129b (Presentation): **landed** as f863066..9832ff2. Re-review 2 was Revise, so AI-129c is in progress and will build on port 4201.
4. **Simulation chain:** AI-127a landed (327 keys; `AI094_HARD` re-pinned to hq 1661 and end 2258). AI-138a landed (Scout radius 7). AI-105 landed (340 keys). AI-091 + AI-091p landed (355 keys, 4df791a). AI-117b landed (363 keys, ced28b1). AI-091t landed (368 keys, e38164c). AI-143 landed (373 keys, cd86346). AI-135 is in progress (Opus, skirmish playtest path). Then AI-147.
5. **Runtime chain:** AI-093 s4 landed (Orc playable, difficulty live, port 4200). AI-106 is in progress. Then AI-144 (site list in the ai-117b report), AI-102a/b, AI-104, AI-142, AI-146, AI-148.
6. **Presentation:** AI-129c and the AI-091 batch have landed. Art re-review 3 is in progress. Next is AI-095b (Orc art gaps listed in ai-093-step4-runtime.md §4).
7. **User decision (2026-12-07): no adb/APK phone testing.** The scale lab ships as a Web (WebGL2) build, served on the LAN. The user opens it in the phone browser and sends back the in-page measurement export. Label these results "browser on phone", not native. The design must work on WebGL: no compute shaders, and no dependence on Burst or threads.
