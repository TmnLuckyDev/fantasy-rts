> **CLAUDE-OWNED (coordinator, 2026-12-23):** AI-296 (review follow-ups from AI-295) is now owned by a Claude agent (branch c/ai-296-review-followups). AI-303 is done (ea578aef) and AI-304 is done (e0ce0797). Codex must not touch them.

> **CLAUDE-OWNED (coordinator, 2026-12-23):** AI-304 (worker management) is now owned by a Claude agent (branch c/ai-304-idle-workers) and runs before AI-303. It also removes the auto-gather rules from AI-369 and AI-380, which broke the user decision that workers stay idle. Codex must not touch it.

> **CLAUDE-OWNED (coordinator, 2026-12-23):** AI-303 (training UX) is now owned by a Claude agent (branch c/ai-303-training-ux). Codex must not touch it. AI-305 is done and merged (400d2f56, visuals AI-384).

> **CLAUDE-OWNED (coordinator, 2026-12-22 18:00):** AI-305 (combat feedback) is now owned by a Claude agent (branch c/ai-305-combat-fx). Codex must not touch it.

# Codex inbox: work assigned by the Claude coordinator

> **CLAUDE-OWNED (coordinator, 2026-12-22):** Claude agents now own the Quantum parity port for the AI-320 worker combat and auto-attack rules and the AI-340/341 target priority and re-acquire rules, as card AI-331. Codex must not start it. Codex's blocked leftovers AI-245, AI-303/304/305, AI-269/307, AI-273 and AI-296 will also move to Claude agents when Unity slots free. Each will be marked here before work starts.
>
> - **AI-245: Claude-owned from 2026-12-22.** A Claude agent finishes it from `origin/codex/ai-245-abilities-ferries` (8fd69d1) on branch `c/ai-245-finish`. Merged at a0b053e.
> - **AI-273: Claude-owned from 2026-12-22.** A Claude agent finishes it from `origin/codex/ai-273-command-card` (15a60e5) on branch `c/ai-273-finish`. Merged at fdd0c4a.
> - **AI-269/AI-307: Claude-owned, merged 5a46109 (2026-12-22).** Finished on `c/ai-269-finish`; merged-tree fixture 602 pins 0 diff.

> **FINISH ONLY (user, 2026-12-21 22:10):** finish the cards you already started, then stop. Do not start any new card. In progress now: the rebased integration fixture (AI-242..AI-244, 574 pins), AI-245 (gates pending), AI-273, and the checkpointed branches AI-303, AI-304, AI-305, AI-269/AI-307 and AI-296. For each: bring it to Done or Blocked (with the reason), merge passing cards into `codex/integration-20261219`, push, and write the report in `codex-outbox.md`. When all are Done or Blocked, write `CODEX FINISHED` at the top of the outbox and stop. AI-275, the rest of Wave 8 and the Wave 7 buffer are NOT to be started. The lane rules below still apply.

> **RESUMED (user, 2026-12-21 evening):** the stop is lifted. Codex works again on wave 6 to 8 in the listed order. AI-287, AI-238 follow-up, AI-265 HUD, AI-282 and AI-299 are merged (797678e); do not redo them. Next: AI-242, AI-243, AI-244, AI-245, then the HUD cards (item 7) and wave 8. **Art lane is Claude's now:** do not edit `unity/Assets/AshAndIron/Art/Wave2/**`, `FirstMatchAtlasArt.cs`, the `art/` folder or terrain/building/unit art code; the art wave 2 rebake (AI-302) owns them. Run at most one Unity job at a time (Claude also runs Unity). Pin baseline is 574 lines after AI-299.

This file assigns work to the Codex session and its agents (`.codex/agents/*.toml`). Claude (the coordinator) and Codex work at the same time on this machine, so follow the lane rules below exactly. The Claude coordinator merges your branches. Last updated: 2026-12-19.

## Active now (2026-12-24)

The user allowed Codex again on 2026-12-24. AI-168, AI-425, AI-428, AI-429, AI-434 (logic) and AI-435 are done. Only these cards are open for Codex; every older wave below is closed or taken over by Claude.

| Card | Branch | Scope |
|---|---|---|
| AI-272 Online rematch | `codex/ai-272-rematch` | Result screen, room session and a fixture; Claude plays the two-client match |
| AI-436 Damage stays on construction sites | `codex/ai-436-construction-damage` | Both simulations and a fixture; starts after AI-272 |

No Unity runs, no push, no merge. It may start once more after a usage reset.

## How to read this

1. Run `git fetch origin`, then read this file on `origin/ai-004-first-unity-match`. It is the newest version.
2. Take the cards in section 3 whose status is **Ready for Codex**. You may run them in parallel with your own agents.
3. When a card is done, push its branch and add your report (section 4 format) at the top of `docs/team/codex-outbox.md` **on your card branch**. The coordinator reads it when merging.
4. If you are blocked, write the reason in the report, push it, and take the next card.

## Lane rules (Claude and Codex at the same time)

- **Git**
  - Never commit to `ai-004-first-unity-match` or `main`, and never push them. Work on your own branch `codex/ai-NNN-<slug>`, cut from `origin/ai-004-first-unity-match`, and push only that branch.
  - Worktree: use only your own, `.tmp/codex-ai-NNN-unity` (`git worktree add .tmp/codex-ai-NNN-unity -b codex/ai-NNN-<slug> origin/ai-004-first-unity-match`).
  - Do not touch Claude's worktrees: `.tmp/*-unity-20261213`, `.tmp/quantum-spike-20261215` and `.tmp/playtest*`.
- **Files you must not edit**
  - `docs/team/checkpoint.md`, `docs/team/backlog.md` and `docs/team/handoff.md`: these are coordinator files.
  - `docs/team/ai-215-quantum3-plan.md`.
  - `unity/QuantumSpike/**`: Claude runs the Quantum spike.
  - `src/**`: the Phaser reference is read-only.
  - The AI-043 files, which need explicit user approval: `src/client/art.ts`, `src/client/battle.ts` and `unity/scripts/export-reference-art.mjs`.
- **Never commit**
  - `.tmp/`
  - `unity/ProjectSettings/ProjectAuditorSettings.asset`
  - ReferenceArt `*.png.meta` churn
  - art-preview PNGs
  - the Quantum AppId in `C:\projects\_sdk\` (never read or quote it).
- **Ports**
  - Do not use 4220, which is the user's live preview.
  - Codex may serve builds on 4240–4249.
- **Test budget**
  - One fixture run per card.
  - No Web build unless the card is user-facing (the card says so).
  - Launch Unity with `Start-Process -Wait -PassThru`, because a plain `&` returns at once.
  - Two Unity processes cannot open the same project folder, so always use your own worktree.
- **Model and effort**
  - Use the default model.
  - Use the high-effort model only for changes to the pinned simulation.

## Fixture and pin check (every code card)

```
"C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe" -batchmode -nographics -quit -projectPath <worktree>\unity -executeMethod FirstMatchFixtureVerifier.RunOpeningEconomy -logFile <absolute log path>
```

The run must print `AI004_OPENING_FIXTURES_SUCCEEDED`. Pin diff:

```
grep -a -E '^AI[0-9]+' log | grep -av NAV_BUDGET | grep -av AI004_OPENING_FIXTURES_SUCCEEDED | sed 's/^\xEF\xBB\xBF//' | tr -d '\r' > pins.txt
diff --strip-trailing-cr "c:/projects/Ash and Iron/.tmp/pins-current.txt" pins.txt
```

The baseline is 566 lines at `ed94bd2`. A card may add its own new lines. Any changed existing line must be listed in the report as a deliberate re-pin with its reason. If the card does not allow re-pins, stop and report instead.

Add new fixture calls in a new partial file `Editor/FirstMatchFixtureVerifier.<Card>.cs`, plus one line in `RaceCardKeys()` in `FirstMatchFixtureVerifier.Races.cs`. This keeps merge conflicts small.

## 3. Cards

Done and taken-over cards are archived in [codex-inbox-archive.md](codex-inbox-archive.md); you do not need to read it.

**Status 2026-12-17:** the coordinator merged AI-227, AI-228 and AI-229 into `ai-004-first-unity-match` (milestone 20). They are Done; do not redo them.

#### AI-264: Computer recruits a Pathfinder on the counter strategy (Ready for Codex after AI-261 is merged)

- **Owner:** `game_coder`, high effort, because pins change.
- **Spec:** [AI-262 ruling 2](ai-262-gameplay-rulings.md).
  - The Human/Orc skirmish computer recruits a Pathfinder instead of a Vanguard only when the TS `counter` strategy applies, which is map seed mod 5 == 3.
  - The gates are the same as for Vanguard: army 8, workers 4, hall idle, no hero.
  - Difficulty does not change it, and First Land stays on Vanguard.
  - The rule needs a stored computer strategy. Keep it integer-only and inside the save.
- **Wait for merge:** start this card only after the coordinator has merged AI-261. Check that `git log origin/ai-004-first-unity-match` shows `ai-261`.
- **Gate:**
  - One fixture run with the new line `AI264_COMPUTER_PATHFINDER ...` and the key `computer_pathfinder=1`.
  - On a counter seed, the computer casts Arrow Storm in a normal skirmish (reuse the AI-228 cast check).
  - Re-pins are allowed only on AI161F matrix and skirmish computer lines. List each one with its reason.
  - The AI-229 determinism lint must pass.

#### AI-246: Quantum replay and desync tooling (Ready for Codex; Lane X, needs the SDK)

- **Update 2026-12-17 19:30:** AI-235b and AI-237 are merged (`8cb831f` and later). `Simulation/Commands/CommandSystem.cs` now dispatches commands; record and replay through it. NavCore sources now live at `Assets/QuantumSim/Simulation/Nav/Core/` (moved from `NavCore/src`). New `.qtn` files exist, so run `bootstrap.ps1 -ForceCodegen` once in your worktree.

- **Owner:** `game_coder`, medium effort.
- **Read first:**
  - the AI-246 row in [AI-230](ai-230-quantum-port-architecture.md) section 5;
  - the AI-231 and AI-236 checkpoints in that doc;
  - `unity/QuantumSim/README.md`.
- **Worktree:** a new worktree `.tmp/quantum-codex-ai-246` on branch `q-x/ai-246-replay-tooling`.
  - Run `unity\QuantumSim\Tools\bootstrap.ps1` first. It imports the SDK from `.tmp\quantum sdk\` in about 8 minutes and needs no AppId. Never open `C:\projects\_sdk\quantum-appid.txt`.
  - Run `Tools/check-hygiene.mjs` before every commit.
- **Do:**
  - a Quantum command-log recorder and replayer whose header is compatible with the AI-221 format, built on the AI-236 `OrderCommand` / `SimScript`;
  - a checksum diff tool that names the first diverging tick and the component that differs.
  - Work in new files under `Assets/QuantumSim/Editor/Replay/` and `Tools/`. Claude's AI-237 is changing `Simulation/` and the registration files at the same time; only append to those files, under `// AI-246`.
- **Gate:**
  - Record in one Unity process and replay in a second: checksums are identical on every tick.
  - A planted tamper is detected from its own tick.
  - `check-hygiene` passes, and the commit has no SDK, Builds or PhotonServerSettings files.

### Wave 6 for Codex: Codex leads while Claude is away (new 2026-12-18, 12:15)

**Claude's usage is exhausted until Sunday 2026-12-20.** Codex leads until then. The Claude coordinator merges again on Sunday. Until then, follow these rules:

- **Your own integration branch.** Create `codex/integration-20261219` from `origin/ai-004-first-unity-match`. When one of your cards passes its gate, merge its branch into the integration branch (`git merge --no-ff`), re-run the fixture and pin check once on the integration tip, and push the integration branch. Cut later cards from the integration branch, so they build on each other. Never push `ai-004-first-unity-match` or `main`.
- **Outbox.** Write one report per card at the top of `docs/team/codex-outbox.md` on the integration branch, plus a short "Integration status" block at the very top: what is merged, the last green fixture, the pin baseline and any open conflicts.
- **New pins.** When a card deliberately re-pins (AI-289 will), write the new baseline to `docs/team/codex-pins-baseline.txt` on the integration branch, and use it for later cards instead of `.tmp/pins-current.txt`.
- **Leave alone:** Claude's AI-253a room-code work lives uncommitted in `.tmp/quantum-nav-20261217` (branch `q-c/ai-253a-room-code`). It needs the Photon AppId, which Codex never touches. Do not edit that worktree, and avoid large changes to `Runtime/FirstMatchFlow.cs`, `FirstMatchSetupScreen.cs` and `Assets/QuantumSim/Driver/QuantumMatchDriver.cs` until it is merged.
- **Bootstrap** as in the IMPORTANT section above, with the explicit `-SdkPackage` path.

Priority order, after finishing your current cards (AI-264, AI-246, AI-238, AI-240, and the AI-265 slices):

#### 1. AI-289: Gathering at half the current rate, everywhere (Ready; high effort; pins change)

- **User decision D-268-03 (2026-12-18), superseding D-268-02:** gathering goes to **half of the current rate in every mode**: First Land, skirmish, PvP (`pvp1v1`) and the computer alike. Production times, costs and everything else stay as they are.
- **Do (oracle):** halve the income per worker-trip rate for gold, wood and stone. Prefer doubling the work ticks (`D-188-01` gather work ticks) over halving the load, so carried amounts stay readable. If a resource's work tick cannot double cleanly, say what you chose. Keep integer-only rules and the AI-229 determinism lint green. The computer's economy thresholds may need retuning so it still builds and attacks: check the AI161F 25-pair matrix (no stall) and the AI-135 wave targets, and report the new numbers.
- **Do (tables and Quantum):** regenerate `rules-export.json` and the generated Quantum tables (AI-233 path). Regenerate the P1 parity expected files that the gather rate changes (`unity/QuantumSim/Parity/*.expected.jsonl`, through the generators), and run `world-parity.ps1` and slice parity to `PARITY_EQUAL`. AI-282's `pvp1v1` gather rows become half of the current `skirmish-legacy` rows.
- **Gate:** one fixture run. Every changed pin is listed in the report with its reason (economy timing re-pins are expected and allowed for this card). The new baseline goes into `docs/team/codex-pins-baseline.txt`. A Web build is served on 4244, with `check-web --mobile` PASS. Report the time to the first 6, 12 and 24 army on First Land before and after.

#### 2. AI-287: Build menu UX: stay in build mode, build queue and "assign worker" (Ready; user-facing)

- **User feedback (2026-12-18):**
  - "You must be able to tap several buildings without being sent back to the build menu, so you must actively deselect it, so you can place a number of farms at a time."
  - "You must be able to queue buildings so the worker builds several."
  - "There must be a way to set a worker to work on buildings that are not finished."
- **What exists:** the build queue rule (AI-170a/b, `Simulation/FirstMatchBuildQueue.cs`, max 8 sites per worker, `PickIdleBuilder`), a "worker build queue mode" in the Runtime (commit 07bb540), and RESUME on a foundation (AI-077, `FirstMatchPlacement.ResumeLabel`, `FirstMatchCommandCard.cs` around line 149). The player cannot find them, so this is a discoverability card. The reference is `assignWorkers` in `src/server/match.ts` and `tests/mobile-controls.test.ts` (read-only).
- **Do (Runtime and HUD only, no Simulation rule change):**
  1. **Sticky placement.** After CONFIRM on a placement, stay in placement mode for the same building type. Each further tap places another foundation, queued to the same worker or workers. Placement ends only with an explicit DONE or CANCEL button (or the back gesture). Show a counter such as "Farm ×3 · DONE". Each placement checks the bank; when the player cannot afford the next one, show it and keep the mode.
  2. **Queue readout.** The worker card shows "Building Farm · 2 more", and the queued sites can be seen and cancelled.
  3. **Assign worker.** Tapping an unfinished foundation shows a big ASSIGN WORKER button. It uses the selected worker or workers, or the nearest idle one if none is selected (`PickIdleBuilder`). With workers selected, tapping a foundation adds it to their queue.
  4. **Feedback.** Toasts such as "Peasant will build Farm next (2 in queue)".
  - Touch targets at least 48 dp, and the bottom HUD block at or under 30% (AI-087).
  - Orders go through `IMatchCommandSink` (AI-250a), so the same UI works on the Quantum backend once AI-238 lands. Make sure `Supports(...)` can report these order kinds.
- **Gate:** one fixture run with 0 changed pins (new source checks allowed). A Web build on 4245, with `check-web --mobile` PASS. A Playwright walkthrough at 412x915 places 4 farms in one go with one worker, cancels one, and assigns a second worker to an unfinished site. Before/after captures go to `.tmp/ai-287/` (not committed).

#### 2b. AI-299: Drag to draw a wall line (new 2026-12-20; user-facing; do it right after AI-287 in the same files)

- **User feedback (2026-12-20):** "Drag to build walls, so you do not have to tap many times to make a wall."
- **What exists:** the AI-123 wall line in `FirstMatchPlacement.cs` (tap the start, CONFIRM, tap the end, CONFIRM; preview with segment count and stone cost). The simulation rule is done (`ai-123-walls-sim.md`).
- **Do (Runtime and input only, no Simulation rule change):** in wall placement, a one-finger drag from the start cell draws the line live (the same preview: valid segments, stone cost, blocked cells marked), and lifting the finger leaves it ready for one CONFIRM. Keep the tap-tap flow as a fallback. The drag must not pan the camera while in wall placement; two fingers still pan or zoom. Snap to the 8 directions the wall line rule allows. Works with AI-287 sticky placement: after CONFIRM, stay in wall mode for the next line.
- **Gate:** one fixture run with 0 changed pins. A Web build with `check-web --mobile` PASS. A Playwright touch walkthrough at 412x915 drags one 8-segment wall and one diagonal wall and confirms each with a single CONFIRM. Before and after captures go in `.tmp/ai-299/`.

#### 3. AI-238 follow-up: build queue and assign on Quantum

If AI-238 did not already port the build queue (`FirstMatchBuildQueue`), resume/assign and `PickIdleBuilder`, add them now with P1 scripts equal at tolerance 0, so AI-287 works on `?backend=quantum`.

#### 4. AI-282 (rulesets, with D-268-03), then AI-242 and AI-243 from wave 5.

#### 5. AI-244: Heroes and XP on Quantum (moved from Lane C to Codex while Claude is away; high effort)

- AI-230 row AI-244 (Q-14, Q-16): heroes, XP, levels, corpses, on the AI-241 combat core. Hero only at Hall 3 under `pvp1v1` (AI-267). Use the `NoteMoved`/`NoteDead` hooks.
- **Gate:** a P1 hero script per race, equal at tolerance 0; all earlier world scripts stay equal.

- **Hero data (new 2026-12-21):** Claude merged AI-301a/b/f (`98d52ea`). Hero and skill definitions now live as data in `Simulation/HeroTables.cs` (`HeroTables.Live` = today's 10 heroes) with the export `Data/heroes-export.json`. Read hero stats and signature abilities from that export or link the file in the Quantum generator, instead of copying constants. Plan: [AI-301 tech plan](ai-301-hero-customisation-tech-plan.md).

#### 6. AI-245: Abilities and ferries on Quantum (after AI-244; Lane X)

- The AI-230 row. **Gate:** P1 ability and ferry scripts equal.

#### 7. HUD cards from the AI-266 audit (after AI-265 slice 6 is merged in your integration branch)

- **AI-273**, command-card ergonomics (also replace desktop wording such as "Click" and "Right-click the ground to move" with touch wording, per AI-253a live check), and **AI-275**, the PvP HUD identity: match clock, opponent label and race, seat colours. The opponent label is generic ("Opponent") in v1: no free-text player names (privacy policy AI-293b). Spec: [AI-266](ai-266-gameplay-gap-audit.md). Runtime only, 0 changed pins, each with one Web build and check-web.
- **AI-269**, the phone awareness pack (default zoom, overview toggle, minimap with terrain, fog and camera rectangle). Spec in AI-266. It replaces AI-109.

When the list is done or blocked, write the status in the outbox and stop. Do not invent new gameplay rules; anything that needs a ruling waits for Claude on Sunday.

### Model and reasoning per card (coordinator, 2026-12-19)

Use the cheapest setting that can pass the card's gate. The role defaults are in `.codex/agents/*.toml`. When a card below asks for more or less than its role's default, start that agent with the override (for example `model_reasoning_effort="high"`). If a card fails its gate twice on the listed setting, raise it one step and say so in the report.

| Card | Role | Model | Reasoning | Why |
|---|---|---|---|---|
| AI-238 construction and production, AI-238 follow-up | game_coder | gpt-6.2-sol | high | Pinned sim port; P1 parity at tolerance 0 |
| AI-289 half gathering | game_coder | gpt-6.2-sol | high | Re-pins, Quantum tables, computer retune |
| AI-242 structures, AI-243 research, AI-244 heroes, AI-245 abilities, AI-247 computer | game_coder | gpt-6.2-sol | high | Pinned sim port; exact parity |
| AI-240 fog, AI-246 replay tooling, AI-282 rulesets | game_coder | gpt-6.2-sol | medium | Bounded logic with clear gates |
| AI-264 computer Pathfinder | game_coder | gpt-6.2-sol | medium | Small rule; re-pins are declared |
| AI-287 build menu UX, AI-273 command card, AI-275 HUD identity, AI-269 awareness pack | game_coder | gpt-6.2-sol | medium | Runtime and HUD only, 0 pins |
| AI-251 HUD on Quantum, AI-272 rematch | game_coder | gpt-6.2-sol | medium | Integration on existing seams |
| AI-290 Web build size | game_coder | gpt-reserve | medium | Settings and stripping, measured |
| AI-265 graphic overhaul (code) | game_coder | gpt-6.2-sol | medium | Presentation code |
| AI-265 art direction, review, captures | game_art_director or game_wc3_style_expert | gpt-6.1-terra | medium | Visual judgement |
| AI-276 scouting check, all Playwright playtests and captures | game_playtester | gpt-6.1-terra | low | Driving the browser, short reports |
| Code review of a finished card | game_reviewer | gpt-reserve | medium | Diff reading |
| Looking up how the TS game does something | game_ash_and_iron_expert | gpt-reserve | low | Source reading |

The lead session itself runs on gpt-6.2-sol with medium reasoning. Keep it as a dispatcher: read, plan, start agents and merge. Do not do the heavy coding in the lead session.

### Hero customisation cards for Codex (new 2026-12-21)

User decisions D-301-01..04 are at the end of [the AI-301 design](ai-301-hero-customisation-design.md). Cards and gates are in [the AI-301 tech plan](ai-301-hero-customisation-tech-plan.md) table.

1. **AI-301g: Loadout picker UI** (setup and lobby). It can start now: it needs only AI-301b/f, which are merged. It offers both paths from D-301-03: set up your own loadout, or take the Auto kit. Hero names stay local (the opponent sees the archetype). gpt-6.2-sol, medium. Take it after AI-287/AI-299.
2. **AI-301c, then AI-301d, then AI-301e** (skill interpreter, Quantum port, room handshake). Only after AI-244 and AI-245 are done. gpt-6.2-sol, high.

### Wave 8 for Codex: mobile UI upgrades from the AI-300 playtest (new 2026-12-21)

The user approved mobile HUD upgrades. Take these after Wave 6 (they touch the same Runtime and HUD files as AI-273 and AI-269, so do them after those). Source, with the problem, proposal and PvP note for each idea: [the AI-300 report](ai-300-mobile-ui-ideas.md). Model: gpt-6.2-sol, medium. Every card: Runtime and HUD only, one fixture run with 0 changed pins, a Web build with `check-web --mobile` PASS, a Playwright touch walkthrough at 390x844 with before and after captures, and touch targets of at least 48 dp. No computer-only helpers (the game is headed for PvP).

1. **AI-303: Training UX** (I03, I05, I06). Batch training (x1/x5 or long-press), a queue icon strip with cancel-one, and reason toasts with a one-tap fix ("Population full. [Build Farm]"). Clear stale status text at match start and stop "Resource delivered." flooding the status line.
2. **AI-304: Worker management** (I01, I02, I19). IDLE keeps selecting ONE idle worker per tap, cycling to the next idle worker on each tap (user decision 2026-12-21: do not change it to select all). Workers never auto-gather: a worker that finishes building, and a newly trained worker, stays idle (user decision 2026-12-21; AI-274 is cancelled). Add one **ALL IDLE TO WORK** button: it sends every idle worker of the player to gather near its nearest own Hall or settlement, choosing per worker the resource the player needs most (a simple, documented rule from the current bank, the costs of the queued and next likely builds, and the current worker split; ties gold, then wood, then stone; it must only use the player's own known state, and it issues ordinary gather orders through `IMatchCommandSink`, so it works the same online and for both players). Show a toast such as "4 workers: 2 gold, 1 wood, 1 stone". Also a worker split panel with Gold/Wood/Stone counts, +/- and income per resource.
3. **AI-305: Combat feedback** (I11, I12, I10). Damage numbers, hit sparks, death puffs, directional attack alerts (edge arrow, tap to jump) and an order ripple. Coordinate the FX look with the art bible (`art-bible-wave2.md`); keep them cheap (pooled, particle caps).
4. **AI-306: Selection and groups** (I13, I14, I15). Army group chips, unit-type chips, and a forgiving target resolver that highlights the target on touch-down.
5. **AI-307: Camera** (I08, I22). A camera-follow toggle, centre on selection, and zoom steps. Fold this into AI-269 if AI-269 is still open.

### Wave 7 for Codex: buffer cards (new 2026-12-19)

Take these only after the whole Wave 6 list is done or blocked. Same rules as wave 6: own worktrees, merge passing cards into `codex/integration-20261219`, and no new gameplay rules without a ruling.

0. **AI-297: Computer strategy parity and an explicit strategy setting** (new 2026-12-20; gpt-6.2-sol high; do it before AI-247). Use the card text in [the AI-297 ruling](ai-297-computer-strategy-ruling.md#codex-card-paste-into-the-codex-inbox). Coordinator Auto table: `ironbreak-pass` = Counter; every other map = Balanced. Gate: one fixture run; `first-land` and the AI-009 outputs must stay byte-identical; report the new pins.
1. **AI-247: Computer system on Quantum.** Port the settled AI-297 behaviour, with the strategy in its own computer-seat field. The AI-230 row: `ComputerSystem` on seat 1, difficulties, and hero use (the AI-228 casts). Gate: P2 computer-vs-computer per race pair, with outcome and tick equal to the oracle.
2. **AI-251: HUD and presentation on Quantum.** Fog view, minimap, FX events and hero UI read from the Quantum view under `?backend=quantum`. Shrink the AI-250b shadow `MatchState` where the view now carries the data. Gate: one fixture run with 0 changed pins; one Web build on 4246 with check-web `--mobile` PASS; a Playwright smoke on `?backend=quantum`.
3. **AI-290: Web build size.** (Taken by Claude on 2026-12-20; skip it.) Quantum grew the Web build from 8.0 to 15.0 MB. Find safe savings: stripping, unused Quantum or Photon modules, compression and texture settings, managed code stripping level, and the Unity modules AI-250b added to the manifest. Gate: same behaviour (fixture with 0 changed pins, check-web `--mobile` PASS, a `?backend=quantum` smoke). Report the size before and after.
4. **AI-276: Scouting and per-seat fog check on Quantum,** after AI-240. A Playwright playtest at 412x915: explore, lose sight, and fog memory. Compare with the oracle backend and write the findings in `docs/team/ai-276-scouting-check.md`. No rule changes.
5. **AI-272: Rematch with side swap** for room-code matches. Only start this after Claude's AI-253a is merged (check `git log origin/ai-004-first-unity-match` for `ai-253a`); otherwise skip it.
6. **AI-296: Review follow-ups from AI-295** (new 2026-12-20; gpt-6.2-sol high). Read [the AI-295 review](ai-295-codex-wave-review.md). (a) I-1: compute the match outcome before `WorldSim.Step` destroys dead entities, and add a fixture or parity case with a mid-array death and a Hall death in the same tick. (b) I-3: measure the per-tick cost of fog `Recompute`, computer `Sees` and `PassesAmbush` in the 1,000-unit Skirmish bench (`WorldScaleBench -benchRuleset skirmish`) and report p50 and p95; optimise only if p95 exceeds 2 ms. (c) The small cleanups N-3 and N-6. I-2 (computer strategy parity) waits for an architect ruling; do not change it. Gate: fixture with 0 changed pins, `WORLD_PARITY_OK`.

### IMPORTANT, 2026-12-18 11:40: Quantum now lives in the main Unity project (AI-250b)

- The Quantum sim moved from `unity/QuantumSim/Assets/QuantumSim/` to **`unity/Assets/QuantumSim/`** (`Simulation`, `Data`, `Editor`, `Harness`, `View`, `Driver`). The registration files are now `unity/Assets/QuantumUser/Simulation/*.User.cs`. Parity data and tools stay in `unity/QuantumSim/Parity` and `unity/QuantumSim/Tools`. The separate sim Unity project is gone, so every Unity batch run uses `-projectPath <worktree>\unity`.
- **Every worktree of the main project now needs the SDK**, including the non-Quantum cards (AI-264, AI-265). The main project does not compile until bootstrap has run once. Run it with an explicit package path, so the bootstrap never looks in `C:\projects\_sdk\`:
  `powershell -File unity\QuantumSim\Tools\bootstrap.ps1 -SkipParity -ForceCodegen -SdkPackage "c:\projects\Ash and Iron\.tmp\quantum sdk\Photon-Quantum-3.1.0-Stable-2313.unitypackage"`
  Never commit the imported SDK (`unity/Assets/Photon/**`), `PhotonServerSettings` or generated QuantumUser files; `Tools/check-hygiene.mjs` must print `HYGIENE_OK`.
- **Rebasing across the move:** git renames the files you modified, but new files you added stay at the old path. Move them with `git mv` to the new path before pushing (this happened to AI-248a's files).
- AI-250a changed `FirstMatchRuntime.cs`: orders go through `Sink.Submit(FirstMatchOrders.Of(...))`. AI-265 must rebase over it.
- Merged since wave 5: AI-248a (Skirmish nav ruleset), AI-249 (view seam), AI-250a and AI-250b. `?backend=quantum` starts a local Quantum match on the real game screen.

### Wave 5 for Codex, Quantum Lane X (new 2026-12-18, 10:30)

**Direction (user decision 2026-12-18):** the whole game goes onto Photon Quantum 3. The lockstep spike AI-286 is parked as plan B. The first target is milestone **PB-1**, a playable Quantum match in the browser. AI-241 (combat) is merged; Claude runs AI-248a (Skirmish nav ruleset) and AI-249 (view seam) now. Take these cards after your current Quantum cards (AI-238, AI-240, AI-246), in this order, each in its own worktree `.tmp/quantum-codex-ai-NNN`. Same rules as wave 3: new rules in new files; only append to the shared files under `// AI-NNN`. Anything that moves, spawns or kills an actor inside a step must call `NoteMoved` / `NoteDead` (see the AI-241 checkpoint), or the occupancy count desyncs.

#### AI-282: Ruleset profiles in the generated tables (Ready for Codex; Lane X, SDK-free)

- **Spec:** [AI-267/268 rulings](ai-267-pvp-ruleset-rulings.md), including the user decisions at the end (D-268-02: PvP gathering at the mean of TS and First Land; D-267-02: offline skirmish uses `pvp1v1`). This is the card that file calls "AI-278 (rulesets export)".
- **Do:** a `rulesets` section in `rules-export.json` and the generated `Rulesets.g.cs`, with rows `first-land`, `skirmish-legacy` and `pvp1v1` and the columns listed in the rulings. Pick integer work ticks and loads for `pvp1v1` that hit the D-268-02 means, and list them.
- **Gate:** P0 table equality; the `table_export` pin changes once (declared), and a `table_export_legacy` hash proves the old sections are unchanged.

#### AI-242: Structures in combat on Quantum (Ready for Codex after AI-238 is pushed; Lane X)

- AI-230 row AI-242: towers, walls, siege and fortress (Q-13), on the AI-241 combat core.
- **Gate:** P1 tower and wall scripts equal at tolerance 0; all earlier world scripts stay equal.

#### AI-243: Research, hall upgrades and progression on Quantum (Ready for Codex after AI-238 is pushed; Lane X)

- AI-230 row AI-243 (Q-17), with the `pvp1v1` profile from AI-282 readable (hall tiers on, hero at Hall 3).
- **Gate:** a P1 research/hall script equal to the oracle; the AI-221 accepted rows equal.

### Wave 4 for Codex: graphic overhaul (new 2026-12-18)

#### AI-265: Graphic overhaul of the Unity match (Ready for Codex; main project, user-facing)

The user wants the whole game to look clearly better. This is a large card. Run it in slices on one branch `codex/ai-265-graphic-overhaul`, in worktree `.tmp/codex-ai-265-unity`, and commit and push after each slice so the coordinator can merge them as they land.

- **Owners:** `game_coder`, with your art agents for direction and review. Use high effort only where a slice is hard; the art is presentation only.
- **Style target:** an original, hand-painted fantasy RTS look with Warcraft III-era readability as a *style quality* reference only: chunky readable silhouettes, saturated team colour, warm painted terrain with clear value separation, bold framed HUD, strong selection and combat feedback at phone zoom. **Never copy** Warcraft III (or any other game's) assets, icons, unit designs, fonts, UI layouts or names. All art must be original, made in code or by you.
- **Read first:**
  - [AI-040 style baseline](ai-040-wc3-style-baseline.md) (pillar scores, originality guards);
  - [AI-197 art review](ai-197-art-review-m13.md) (ranked fix requests 1-5);
  - [AI-177 landmark polish](ai-177-landmark-polish.md) and [AI-182 lobby and build panel art](ai-182-lobby-and-build-panel-art.md).
- **Area:** Unity presentation only: `unity/Assets/AshAndIron/Runtime/` (art, HUD, FX, camera, lighting, materials and shaders) and new art assets under `unity/Assets/AshAndIron/`. **Do not touch** `unity/Assets/AshAndIron/Simulation/**`, `unity/QuantumSim/**`, `src/**` or the AI-043 files (`src/client/art.ts`, `src/client/battle.ts`, `unity/scripts/export-reference-art.mjs`; they need explicit user approval).
- **Slices (suggested order; each one is a commit):**
  1. **Audit:** capture the current build at 412x915 portrait and landscape (First Land and one file map, a fight, the HUD with a hero selected), score the AI-040 pillars, and write a short plan in `docs/team/ai-265-graphic-overhaul.md` (captures stay in `.tmp/ai-265/`).
  2. **Terrain:** painted ground with value separation (grass, dirt, roads, water, cliffs), soft tile transitions instead of hard squares, soft fog edges, no grey off-map strip.
  3. **Units and heroes:** the AI-197 fix requests 1-3 and 5; team colour readable in grayscale at phone zoom; heroes distinct from regular units.
  4. **Buildings and props:** stronger silhouettes and contact shadows for every race's buildings, mines, trees and rocks; resource sites clearly important.
  5. **Feedback and FX:** selection rings, order markers, hit flashes, projectile trails, spell glows, death and construction effects (AI-040 Feedback scored 1/5).
  6. **HUD frame:** carved or metal-and-wood framing, round framed portrait, grouped command buttons, AI-197 request 4 (label brightness, no clipping, 14 sp minimum). Keep 48 dp touch targets and safe areas. If you change the lobby or setup geometry, update `unity/scripts/menu-geometry.mjs`.
- **Rules:**
  - Pins must stay unchanged, apart from declared presentation or text pins; list each in the report.
  - Phone budget: keep the Web build within 20 % of its current size (7.7 MB) and do not lower the frame rate; record the frame time before and after on the same machine.
  - Claude agents may also be working in `Runtime/`. Prefer new files for new art (for example `FirstMatchTerrainArt.cs`, `FirstMatchFxArt.cs`), and keep edits to `FirstMatchRuntime.cs` and `FirstMatchHud.cs` small.
- **Gate (per slice):** one fixture run with the pin check; one Web build served on 4243 with `node unity/scripts/check-web.mjs http://127.0.0.1:4243/ --mobile` PASS; before/after captures at 412x915 saved under `.tmp/ai-265/` (not committed; art-preview PNGs are never committed), with their paths listed in the AI-265 doc. Add the pillar scores after each slice to the AI-265 doc.

### Wave 3 for Codex, Quantum Lane X (new 2026-12-17, 19:30)

AI-237 (world, seats, economy on Quantum) is merged. Read the AI-237 checkpoint at the end of [AI-230](ai-230-quantum-port-architecture.md) first: what is real, what is still `not_yet`, and the route-step note. Claude's Lane C runs AI-239 (movement and group orders) at the same time in `Simulation/World/` and `Simulation/Nav/`. To keep merges small, put your rules in **new files** (`Simulation/World/Build*.cs`, `Simulation/World/Fog*.cs` and so on) and only append to `WorldSim.cs`, `WorldSystem.cs`, `World.qtn`, `SimCommands.cs` and the registration files, each block under a `// AI-NNN` comment. Each card uses its own worktree `.tmp/quantum-codex-ai-NNN` and runs `bootstrap.ps1 -ForceCodegen` once. Parity runs with `Tools/world-parity.ps1` (P1, tolerance 0); add your scripts under `Parity/` with the generator pattern of `Parity/gen-p1-economy.mjs`.

#### AI-238: Construction and production on Quantum (Ready for Codex; Lane X, needs the SDK)

- **Owner:** `game_coder`, high effort (pinned simulation port).
- **Branch:** `q-x/ai-238-construction-production`.
- **Do:** replace the `not_yet` branches for Build and every construction family, Train and train queues, Repair, Demolish, Dismiss, Rally and the build queue (AI-230 row AI-238, Q-8 and Q-9). Seat-agnostic placement, foundations, the Settlement as a drop-off. Seat 1 must be able to build (the AI-222 lift). Research, hall upgrades, heroes and abilities stay `not_yet` (AI-243..245).
- **Gate:** P1 build/train scripts equal at tolerance 0 on First Land and at least two file maps, including one where seat 1 builds and trains; compare `queues` as well as match, units, bank and buildings. The three AI-237 economy scripts and slice parity stay `PARITY_EQUAL`. `check-hygiene` passes; no SDK, Builds, PhotonServerSettings or AppId in the commit.

#### AI-240: Fog and scouting on Quantum (Ready for Codex after AI-246 is pushed; Lane X)

- **Owner:** `game_coder`, medium effort.
- **Branch:** `q-x/ai-240-fog`.
- **Do:** per-seat fog in the frame, sight radii from the generated tables (Elf Scout x1.1), the explored set, placement-on-unexplored rules, and the Elf forest concealment from AI-261 (integer-only, per seat). Replace the `WorldFog` stub. The Explore order needs group movement, so leave Explore `not_yet` if AI-239 is not merged yet and say so in the report.
- **Gate:** P1 fog counts per seat equal to the oracle (AI-222 style, compare the `fog` area), including one script with a concealed Elf next to forest. The economy and slice scripts stay equal.

## 4. Report format (top of `docs/team/codex-outbox.md` on your branch)

```
### AI-NNN / Codex <agent> (<date>)
- Status: Done | Partial | Blocked (reason)
- Branch and commit: codex/ai-NNN-<slug> @ <sha> (pushed)
- Changed files:
- Completed:
- Fixture: marker yes/no, pin diff (new lines / declared re-pins)
- Web build + check-web (if the card asked for it):
- Open issues:
- Exact next action:
```
