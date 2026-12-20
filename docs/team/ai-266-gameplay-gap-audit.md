# AI-266: gameplay and phone-QOL gap audit, Unity milestone 21 vs the reference game (RTS Gameplay Expert, 2026-12-18)

Docs only. No code changed, nothing committed. Not edited: checkpoint.md, backlog.md, codex-*.md.

## Method and evidence boundaries

- **Unity build:** milestone 21 served on http://localhost:4220/ (frozen at `.tmp/playtest21-20261217`, e99349b). Two short Playwright sessions, Pixel 7 emulation at 412x915, normal touch input, First Land, Valorian vs Orc, Normal. Captures in `.tmp/ai-266/` (uncommitted): `01-lobby.png`, `02-match-start.png`, `03-match-30s.png`, `04-workers.png`, `05-tap-ground.png`; drivers `cap.mjs`, `cap2.mjs`. No fight, scouting or hero play in this audit: those rows are source reading or earlier playtests (AI-206, AI-225), and are marked.
- **Reference:** Phaser source in `src/` (read-only) is the truth. The live site was not opened (no login, no online match). AI-206 holds the earlier live TS observations; I reuse them and label them as such.
- **Not re-derived:** the AI-160 parity matrix and AI-206 critique are the baseline. Several backlog rows are stale: for example AI-056 reads "Backlog" but m21 shows a BASE button and `FirstMatchAttackAlert.cs` implements the TS alert rules (LAST ATTACK jump). Coordinator should refresh statuses before dispatching from this file.
- **Direction applied:** 1v1 PvP on Photon Quantum. Computer-only helpers (raid banners, pressure tuning, computer roster) are out. A rule change in the oracle (`unity/Assets/AshAndIron/Simulation`) must be followed by a Quantum port card (`unity/QuantumSim`, AI-237..AI-248 chain).

## Evidence table (systems that matter for 1v1)

| Scenario | Reference behavior | Unity behavior (m21) | Platform/build | Evidence | Impact | Severity | Measurable retest |
|---|---|---|---|---|---|---|---|
| Ruleset defaults | `Match.start` sets `progression: settings.progression ?? true`: Hall tiers L1-5, Blacksmith research, heroes only at Hall L3 (`src/server/match.ts:178`, `:870`, `:1059`) | Hall tiers default OFF (D-133-03); heroes at once; `FirstMatchSettings.cs:23,104` | Web, emulated 412x915; AI-206 observation at m16, default not toggled in m21 (unverified) | AI-206 section 1 and 4; source | A PvP match has no mid-game ladder: no tech choice, no tier timing, heroes at minute 2 | High | New PvP ruleset starts with progression on; hero not trainable before Hall L3 (fixture) |
| Opening economy pace | Start 300/180/120; per-trip 30g/28t, 35w/24t, 25s/32t (`src/shared/economy.ts:9-14`); Footman 75g/95t, Worker 60g/95t | First Land start 180/110/60; skirmish start is the TS bank; loads 25 with work ticks 42/48/60 (AI-210: Unity/TS pure work-time ratio gold 0.56, stone 0.53, wood 0.36). Production times equal TS | Source (AI-210 model), AI-206 measured gold about 6/s vs TS about 10.5/s | `docs/team/ai-210-opening-balance-targets.md`, `ai-206` | Income is cut about half while unit and building times stay at TS: a Barracks starves, tempo and upgrades slow, 1v1 games get longer; the AI-210 "keep" ruling was made for the First Land computer opening, not for PvP | High | Time to the first 8 soldiers and to Hall L2 with 4 gold workers; compare against `node scripts/ai-league.mjs . 100 normal,normal` timelines |
| Start workers | Three workers start idle, player assigns them (`match.ts:165-170`; TS gather orders only exist for the computer, `computer.ts:160`) | Same: `03-match-30s.png` shows "3 IDLE" and "Workers selected: 3. Pick GOLD, WOOD or STONE." (`04-workers.png`) | Web 412x915 | captures | Parity. Trained peasants and builders after a build also stay idle (AI-206 critique 4; TS the same) | Medium (QOL) | New peasant to a rally on a deposit gathers without a tap |
| Build and train on a phone | Build sheet with locks and reasons; placement stays armed; per-building train, cancel last, rally | Build sheet 9 tiles with "Requires Town Hall Level N" locks (FirstMatchSheet.cs:55), ghost plus CONFIRM/QUEUE/CANCEL, queue progress text; Peasant card has Move, Stop, Dismiss, Select, Gold, Wood, Stone, Build in 8 slots | Web 412x915 | `04-workers.png` | Flow is good. Dismiss sits in the row with Move and Stop (destructive action next to the two most used buttons); SELECT toggle takes a prime slot | Medium | 30 mixed taps with zero unintended Dismiss or Select toggles; confirm still guards Dismiss |
| Group control and orders | Troop bar: All, per type, Hero, re-tap centres camera, Army Groups, Replenish, formations Line/Compact/Spread (`src/client/troop-bar.ts`, `src/server/formations.ts:6-10`), box select, Stop, Retreat | Army (n), Workers (n), IDLE n, SELECT toggle box, double-tap same kind (`FirstMatchSelection.cs:23`), attack-move, Explore, Retreat. Missing: per-type chips, hero chip, formations, Army Groups, Replenish, global production | Web 412x915 | `03-match-30s.png`, `FirstMatchCommandCard.cs:49`; AI-160 rows P-65, P-66, P-68 | In a two-army fight a phone player cannot split ranged from melee or send a line vs a spread | High | Select melee only in 2 taps; Compact vs Spread produce the slot gaps of `formations.ts` layout (22/30/43 px) |
| Combat readability | Hits tick 1 then every 12 (AI-009); HP bars, target ring on attack | HP bars and selection rings read at default zoom (AI-206); thin bars at arm length unmeasured; FX scored 1/5 in AI-040 | Web; AI-206 | `ai-206` section 3; AI-265 slice 5 | Owned by AI-265 slice 5 (feedback and FX) | Medium | AI-021 gate re-run on the frozen AI-265 build: wind-up, hit and recovery visible in a 12-tick cycle (video frames) |
| Scouting | Fog 0/1/2 shades (`src/server/visibility.ts:118`), Scout explore, placement rejected on unexplored ground (`src/client/battle.ts:768`) | Fog and Explore exist in fixtures; per-seat fog (AI-222). Minimap is a plain green rectangle with dots, no terrain, fog, camera rectangle (`03-match-30s.png`); only about 11 cells across the view (about 1/6 of the map, AI-206) | Web 412x915 | captures; AI-160 P-77 | With a two-seat match the minimap is the only wide view; today it does not show what is explored | High | Play 0 to 2 to 1 on a file map: scout out, retreat, minimap shows the explored shade; hidden-target tap rejected with a notice |
| Heroes | Recruit one at a time, XP, +26 HP and +4 damage per level (`src/shared/heroes.ts`), level in the card (`src/client/main.ts:726`), abilities War Cry, Arrow Storm | Hero XP and "Lv N - XP x/y" (`FirstMatchCommandCard.cs:502`), abilities cast, spawn on TS slot cells (AI-263). No hero chip or fast re-select; availability ungated | Source | AI-186b, AI-263, AI-206 | Mostly parity; gating is card 1, shortcut falls under AI-126 | Low | One tap from the match view to the hero, then to its ability |
| Match end | Result screen with reasons, rematch with map and side swap (`src/shared/protocol.ts:146-147`, `:210`), forfeit and reconnect (AI-167c) | Result screen has two buttons: PLAY AGAIN and MENU (`FirstMatchResultScreen.cs`); no surrender, no opponent-left result, no rematch handshake. MENU holds pause | Source | `FirstMatchResultScreen.cs:11`; grep "rematch" in Runtime: none | A PvP match must be left cleanly; pause cannot exist in PvP | High | Surrender, opponent leave, HQ loss each end the match for both clients with the right reason |
| Lobby and setup | Five race cards, Play now, Customize solo, Find opponent, Practice (live TS); private room code, Ready (`rooms.ts`) | Lobby fits 412x915 (`01-lobby.png`): five race cards, PLAY NOW, EASY/NORMAL/HARD, MAP, SETTINGS, OPPONENT: ORC, HOW TO PLAY. Solo only; no online mode entry | Web 412x915 | `01-lobby.png` | PvP cannot start; layout must change | High (blocker for PvP) | Two clients reach a started match from the lobby in 6 taps or fewer |
| Attack alert and Base | Alerts with region merge and ping, Base button | `FirstMatchAttackAlert.cs` (TS rules ported) and BASE button present | Web | `03-match-30s.png`; source | Parity (AI-206 critique 1 closed in code; the alert with the camera away is unverified) | Low | Passive run: alert text and LAST ATTACK jump with the camera panned away |

## Existing cards to re-rank (not duplicated here)

Per backlog and AI-160, these are real gaps that already have cards; PvP raises their priority.

| Existing card | Why it matters for 1v1 | Suggested priority |
|---|---|---|
| AI-126 troop bar: per type, hero chip | Needed to split armies on a phone | P0 for PvP |
| AI-124 formations Line/Compact/Spread | TS combat identity: melee ahead of ranged | P1, oracle rule, needs a Quantum port |
| AI-125 production sheet (global Recruit 1/5/10, Queues) | Macro in a 1v1: one place to see and refill queues | P1 |
| AI-139 Army Groups and Replenish | Core TS macro tool; replenish after a fight | P1 (large) |
| AI-122 rally points for groups | Reinforce to the front | P1 |
| AI-140 per-unit movement speed | Scouts, ranged kiting, passage timing differ from TS | P1, oracle rule |
| AI-109 minimap fog, drag, overview | See card 3 (re-cut with gates) | Retire into card 3 |
| AI-121 timed match / Control Points | TS `objective: 'control'` exists; decide if PvP ranked needs it | P2 |
| AI-176 computer roster | Skip for PvP | P3 |

## Candidate cards (ranked by player impact)

Ids are placeholders for the coordinator. "Quantum port" lists the follow-up for oracle-rule cards. Elsewhere in this file "card N" means rank N: card 1 = AI-267, 2 = AI-268, 3 = AI-269, 4 = AI-270, 5 = AI-271, 6 = AI-272, 7 = AI-273, 8 = AI-274, 9 = AI-275, 10 = AI-276, 11 = AI-277.

### AI-267: PvP ruleset defaults: Hall tiers, Blacksmith and hero gating on
- **Problem:** the Unity default ruleset has tiers off, so no tier ladder and heroes at once; the reference starts a match with `progression` on (`src/server/match.ts:178`). Evidence: AI-206 section 1 and 4, `FirstMatchSettings.cs:23,104`, AI-131 still Backlog.
- **Expected:** a new "PvP 1v1" ruleset id: tiers on (max level 5 per TS, not Unity 3), Blacksmith research, hero from Hall L3, TS start bank 300/180/120 and 9-unit roster (skirmish path, `FirstMatchSimulation.cs:79-100`), pop cap TS 10 base.
- **Area:** oracle Simulation setting default plus Quantum ruleset data (AI-243, AI-248). Pins: no change to First Land or existing skirmish pins if it is a new ruleset id; a ruling document must say Hall max level 5 vs 3.
- **Gate:** one fixture line `AI267_PVP_RULESET` (tier gates, hero rejected below L3, bank); AI-021 gameplay gate on the frozen candidate.
- **Owner:** Claude (ruling and spec), then Codex for the oracle default. **Needs a Quantum port follow-up** (AI-243 and AI-248 carry the same table).

### AI-268: PvP economy tempo ruling and a time-to-army benchmark
- **Problem:** gather rates are about 0.36 to 0.56 of TS (AI-210) while training and build times equal TS. AI-210 kept the slowdown for First Land; a PvP ruleset needs its own decision, which also affects Quantum parity (AI-237 economy is pinned at tolerance 0).
- **Expected:** TS 30/28, 35/24, 25/32 (`economy.ts:10-14`), or a documented, uniform scale of all three rates with matching start bank. The ruling must be symmetric and recorded as table data, not code constants, so the Quantum tables regenerate (AI-233).
- **Area:** oracle Simulation constants or ruleset data; **pins change** for any skirmish map line that includes gathering. **Needs a Quantum port follow-up** (re-run AI-237 economy parity with the new table).
- **Gate:** written ruling with a measured table: time to 5 and to 8 soldiers, to Hall L2, at 1, 3 and 4 gold workers, TS model vs Unity run (one fixture run); no card to implement until the ruling is signed.
- **Owner:** Claude (RTS expert ruling); Codex implements after.

### AI-269: Phone awareness pack: default zoom, overview toggle, minimap with terrain, fog and camera rectangle (re-cut of AI-109)
- **Problem:** about 11 cells fit the view and the minimap is a plain green box (`03-match-30s.png`, `04-workers.png`); TS offers an expanded tactical map and Base/last-attack jumps (AI-206, AI-071 rows). With two human seats this is the only scouting tool.
- **Expected:** minimap draws terrain, explored and visible shades (0/1/2), own and visible enemy dots, camera rectangle, tap and drag to jump, alert pings; an OVERVIEW toggle shows the whole map; pinch limits keep at least 14 cells across.
- **Area:** Unity Runtime/HUD only; pins unchanged. Reads per-seat fog from `MatchState` (works with the Quantum view seam AI-249/251).
- **Gate:** playtester scenario: scout reveals ground, minimap shows explored shade; 5 minimap drags land within 2 cells; no frame-time regression; check-web `--mobile` PASS.
- **Owner:** Codex (presentation). **Conflicts with AI-265 slices 2 and 6** (terrain art, HUD frame): take after slice 6 or confine to new files (`FirstMatchMinimap.cs`).

### AI-270: PvP match flow: MENU without pause, surrender, opponent-left and result reasons
- **Problem:** the MENU sheet has pause and save-style exits; the result screen has PLAY AGAIN and MENU only (`FirstMatchResultScreen.cs:11`). TS has forfeit and reconnect (`network-lifecycle.test.ts`, AI-167c).
- **Expected:** in a PvP match MENU shows SURRENDER (confirm), no pause, no save; result says Victory, Defeat, Opponent left, Surrendered, Disconnected, with the stats rows.
- **Area:** Unity Runtime/HUD plus session events from Quantum (AI-253). Pins unchanged. Presentation first with a stubbed event source.
- **Gate:** two-client run: surrender and leave give the same result on both screens; PLAY AGAIN returns to the lobby, not the old match.
- **Owner:** Codex (UI), Claude for the session contract. **Conflicts with AI-265 slice 6** (menu and result art) and with AI-253 (Quantum session).

### AI-271: PvP lobby on the phone: mode switch, room code, ready, seat race
- **Problem:** the Unity lobby is solo only (`01-lobby.png`: OPPONENT: ORC, EASY/NORMAL/HARD). TS lobby has Find opponent, private room, seats, Ready (`rooms.ts`, AI-160 P-100..P-104).
- **Expected:** one top-row VS COMPUTER / VS PLAYER switch; VS PLAYER shows create or join by code, the opponent's race and Ready, with the map chosen by the host; keep 412x915 and 360x640 one-screen fit and 48 dp targets.
- **Area:** Unity Runtime/HUD (menu-geometry.mjs mirror must be updated). Pins unchanged. Backend is the AI-253 Quantum session.
- **Gate:** `menu-geometry.mjs` mirror test; two emulated clients start a match from the lobby; check-web `--mobile` PASS; 360x640 screenshot.
- **Owner:** Codex after AI-253's API. **Conflicts with AI-265** (lobby geometry in slice 6) and **AI-253**; not before both land.

### AI-272: Rematch with side swap and map proposal on Quantum
- **Problem:** TS protocol supports `rematch` with map and swap (`protocol.ts:146-147,210`, AI-167d); Unity has none.
- **Expected:** both players press REMATCH; the first proposer picks the map; seats swap optionally; a new Quantum session starts with the same race picks.
- **Area:** Quantum session plus Runtime/HUD; pins unchanged.
- **Gate:** two clients rematch with side swap: seat 0 and 1 swap and the HQ positions follow the map's start order.
- **Owner:** Claude (session design), Codex for UI. **Needs the Quantum session (AI-253)**; lower priority than 270 and 271.

### AI-273: Command-card ergonomics: keep destructive and mode buttons off the main row
- **Problem:** with workers selected, Move, Stop, Dismiss and Select share one row (`04-workers.png`; slots at `FirstMatchCommandCard.cs:271`). Dismiss is a destructive order beside the commonest ones; Select uses a prime slot for a rarely used mode.
- **Expected:** Dismiss and Demolish behind a "more" or inside the unit card; SELECT toggle moved next to the selection panel; keep the confirm guard.
- **Area:** Unity Runtime/HUD only; text pins may change (declared).
- **Gate:** playtester: 30 mixed orders, zero unintended Dismiss or Select toggles; button targets at least 48 dp.
- **Owner:** Codex. **Conflicts with AI-265 slice 6 (HUD frame)**: do it inside that slice or after it.

### AI-274: Workers resume work: auto-gather after building and for new peasants
- **CANCELLED 2026-12-21 (user decision):** workers must not auto-gather after building or when trained. Replaced by the ALL IDLE TO WORK button in AI-304 (Codex inbox, Wave 8).
- **Problem:** a builder and a new peasant stand idle (AI-206 critique 4; `03-match-30s.png` shows "3 IDLE" at start). TS also leaves them idle, so this is a **proposed improvement**, not parity.
- **Expected:** after a foundation completes the builder returns to its last deposit; a new worker walks to the producer's rally if it is a deposit, else to the nearest gold. Symmetric for both seats, so PvP fairness holds.
- **Area:** oracle Simulation (new order rule) and Runtime text; **pins change** (opening and economy lines). **Needs a Quantum port follow-up** (AI-238/AI-239 command layer).
- **Gate:** one fixture run; list each moved pin with the reason; measure idle-worker seconds over the first 3 minutes (target near 0 with one tap rally).
- **Owner:** Claude (decide whether PvP wants it) then Codex. Skip if the user prefers strict TS parity.

### AI-275: PvP HUD identity: match clock, opponent name and race, seat colours
- **Problem:** no match clock or objective line (AI-206 "Session length"); the top bar shows only resources (`03-match-30s.png`); TS shows a timer and objective.
- **Expected:** a small top-line clock and an opponent chip (name, race, connection state), team colour consistent across units, buildings and the minimap.
- **Area:** Unity Runtime/HUD only; pins unchanged.
- **Gate:** the top bar stays within 11% of height at 412x915; clock equals `tick/20` within one second.
- **Owner:** Codex. **Conflicts with AI-265 slice 6**; also reads Quantum frame time (AI-249).

### AI-276: Scouting played-verification and per-seat fog check
- **Problem:** the fog 0 to 2 to 1 sequence has never been played in Unity (end-state-map known state); with two seats a hidden-target order must be rejected per seat.
- **Expected:** Scout leaves and returns; minimap shows the explored shade (needs card 3 for a visible result); ordering an attack on a hidden unit is rejected without side effects; the other seat's fog does not leak in `readWebMatch`.
- **Area:** playtest evidence only; if it fails, a Simulation fix and a Quantum fog card (AI-240).
- **Gate:** playtester scenario with measured values: explored cell count after N ticks, rejected-order count (equal fixture 7063/3549 style pin from AI-222).
- **Owner:** Claude (game-playtester). Do after card 3 and AI-240.

### AI-277: Combat readability gate on the AI-265 art
- **Problem:** the art overhaul changes the combat look; wind-up, hit and recovery readability must stay intact (AI-009 cadence: hit on tick 1 then every 12).
- **Expected:** a Footman vs Grunt at the AI-009 values shows a clear wind-up, a hit flash and a recovery pose; hero and soldier targets are distinguishable at 412x915; a hit unit flashes.
- **Area:** playtest and review only; pins unchanged.
- **Gate:** AI-021 combat row re-run: frame captures at ticks 1, 6, 12, 13; separate input, sim and animation timing in the report.
- **Owner:** Claude (RTS expert plus game-playtester) after AI-265 slice 5.

## Conflict map

- **With the running Codex AI-265 graphic overhaul** (Unity presentation, `Runtime/`):
  - Slice 2 (terrain) and slice 6 (HUD frame) overlap cards 3, 5, 6, 7, 9 (minimap art, menu and result art, lobby geometry, command card layout, top bar). Plan: sequence these cards after slice 6 or put them in new files and keep edits to `FirstMatchRuntime.cs` and `FirstMatchHud.cs` small, as AI-265 asks.
  - Slice 5 (feedback and FX) feeds card 11 (gate only).
  - Cards 1, 2, 8 (oracle or ruleset) do not touch Runtime and have no conflict.
- **With the Quantum port** (`unity/QuantumSim`, Lane C and X):
  - Cards 1, 2 and 8 are rule changes and each needs a port follow-up: AI-243 and AI-248 (ruleset data), AI-233 (tables), AI-237 economy parity at tolerance 0, AI-238/239 (orders).
  - Cards 5, 6, 7 depend on the AI-253 session and AI-249/251 view seam; do not build a second session path.
  - Cards 3, 4, 9, 10 are Runtime-only and should read the `MatchState` through the same frame reader the AI-249 seam defines; keep them engine-agnostic.
- **Sequencing suggestion:** rulings 1 and 2 first (no code risk, unblock the Quantum ruleset), then Runtime cards after AI-265 slice 6.

## Gate verdicts

| Criterion | Verdict | Note |
|---|---|---|
| Opening economy pace (PvP) | **revise** | Rates about half of TS with TS production times (AI-210 model); not measured in a PvP ruleset |
| Build and train flow on a phone | **pass** with one polish (card 7) | Sheet, locks and ghost placement read well at 412x915 |
| Group control and orders | **revise** | No per-type chips, formations, groups, global production (existing cards) |
| Combat readability | **unverified** | Not played in this audit; depends on AI-265 |
| Scouting | **unverified** | Fog 0 to 2 to 1 unobserved; minimap lacks terrain and fog |
| Heroes | **pass** (source, earlier playtests); gating **revise** (card 1) | |
| Match end | **revise** | No PvP exit or rematch |
| Lobby and setup | **revise** (PvP) | Solo lobby is clean; no PvP entry |
| Physical device | **unverified** | No Pixel 3 or emulator evidence (user action) |

## Handoffs

- **game-architect:** record rulings for cards 1 and 2 (PvP ruleset, Hall max level 5, economy table) in the AI-230 doc.
- **game-coder / Codex:** cards 3, 5, 6, 7, 9 after AI-265 slice 6; card 8 only after the ruling; cards 1 and 2 only after the ruling.
- **game-playtester:** cards 10 and 11 as scenarios; also run the passive attack-alert scenario with the camera away.
- **game-art-director:** minimap art and HUD framing inputs for cards 3 and 9 within AI-265.

## Exact next action

Coordinator: refresh stale backlog rows (AI-056, AI-109 and others), then put cards 1 and 2 to the RTS expert as rulings so the Quantum ruleset tables (AI-233, AI-243, AI-248) can use them.
