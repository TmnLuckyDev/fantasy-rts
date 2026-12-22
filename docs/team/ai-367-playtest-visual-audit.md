# AI-367: Phone playtest and visual-design audit (Unity Web, emulated mobile)

Date: 2026-12-22. Roles: Game Playtester and visual-design tester. No code was changed.

## Status

Done for the emulated-mobile layer. Physical-phone checks (feel, thermals, real DPR, frame time) are Pending: no device was attached.

## Build and environment

| Item | Value |
| --- | --- |
| Build | `.tmp/ai-364/unity/Builds/Web`, staging worktree at `5dc6d795` (AI-364 branch; merged to main as `cc24a24f`) |
| Web.wasm SHA-256 | `fc71d93034b1884667a6d1d53a70323d1f49428096dd0c481fbfb95eee3e33ee` (uncompressed build, no `.gz`) |
| Served | `node unity/scripts/serve-web.mjs 4264`, run from the AI-364 staging copy so it serves that build. Stopped afterwards. |
| Browser | Playwright Chromium 159.0.8154.6, headless, SwiftShader GL, Windows 10.0.19045 |
| Viewport | 412 x 915 CSS px, DPR 2, `isMobile`, `hasTouch`, Android Pixel 7 user agent |
| Input | Emulated touch through CDP `Input.dispatchTouchEvent`: single-finger tap and drag, and a two-finger pinch. No fixture calls and no save edits. State was read only through `readWebMatch`. |
| URL flags | `?art=atlas&seat=<player>,<opponent>`, Normal difficulty, map First Land |
| Layer | **Unity Web emulated mobile**. Nothing here applies to the Pixel 3 gates. |
| Game time | 20 ticks per second (`FirstMatchCombatFx.TickSeconds = .05`). The minute figures below come from the tick count. |
| Screenshots | `c:\projects\Ash and Iron\.tmp\ai-367\shots\` (not committed). Every file name below refers to that folder. |

Known issue left out of the findings: units pause after each diagonal step (AI-366).

## Matches played (actual-played)

| # | Seats | Length | Result | What happened |
| --- | --- | --- | --- | --- |
| 1 | Human vs Orc | 9315 ticks (7.8 min) | **Defeat**: the Town Hall fell | I tapped `Workers (3)` then `Gold`, which sent all three workers to gold. New Peasants spawned idle. Stone stayed at 0, so I could not build a Farm (20 stone) and population capped at 10. An early raid at about 3.5 min killed a Footman, which I did not see. Grunts arriving one or two at a time from about 5.5 min wore the Hall down to 10 HP. Workers killed two Grunts, but repair taps missed the Hall (finding F3), and the Hall fell before any Footmen trained. |
| 2 | Undead vs Human | 10396 ticks (8.7 min) | **Victory** | I split the workers by hand, queued 4 Thralls and put up 2 Graveyards and 1 Crypt by 3.8 min. I queued about 16 units by 5.7 min, attack-moved through the MAP overview into black fog with FOLLOW on, and razed the Human base in about 20 s. The computer had 3 Peasants, 3 Footmen and 1 Barracks for the whole match. I bought a 460 g hero by accident (F2). |
| 3 | Elf vs Dwarf | 12051 ticks (10.0 min) | **Victory** | I played on purpose: Seed Grove x2, Blade Circle, Ranger Lodge and 16 army. I missed one raid (lost 2 Bladedancers, Hall at 1086/1500). I attacked at 9 min and won at 10.0 min. The computer had 3 Delvers, at most 3 Ironbreakers and 1 Iron Barracks throughout. |
| 4 | Orc vs Undead | about 1 min | (art look only) | Opening and zoom frames for Orc art. |

Matches 1 and 2 were shorter than the 10 minutes asked for. The computer either won through my economy mistakes or folded to a single push, so neither match could last longer. Match 3 reached 10.0 min. Time to first order and first recruit was not recorded per tap: **Unverified**.

## 1. Game feel

### What works (seen)

- **Tap and box select work on touch.** I selected single units and buildings, used `SELECT` mode plus a drag box, and used the `Army (n)` / `Workers (n)` group buttons. Every one did what it said. No accidental orders came from two-finger pans.
- **Command feedback is clear for a single order.** Every order shows a top-line notice ("7 units attacking.", "3 workers assigned."), an armed-mode banner ("ATTACK MOVE ARMED: tap ground"), an orange highlight on the active button and white rings on the selected units (`18-attack-tap.png`, `m2-24-amove-enemy-view.png`).
- **Attack-move through the overview plus FOLLOW is a strong phone flow.** Arm, open MAP, tap the far side, close MAP, tap ground, then FOLLOW. The army marched and the camera tracked it (`m2-26-follow-march.png`, `m3-12-march.png`).
- **Building damage reads well.** Flames, smoke and a red HP bar appear on a damaged Hall (`21-repair.png`, `m3-11-last-attack.png`).
- **LAST ATTACK** jumps the camera to the attack (`m3-11-last-attack.png`).

### Defects and confusing moments (each with repro)

| ID | Severity | What I saw | Repro (n/N) |
| --- | --- | --- | --- |
| F1 | High | **Economy trap.** The resource buttons send the whole selection to one resource, trained workers spawn idle, and a rally on a resource does not gather. | Human seat: tap `Workers (3)`, then `Gold`. All 3 mine gold, and stone stays 0 until you notice (`03-gold-order.png` → `16-farm-two.png`: "Need 150 wood and 75 stone", stone 15). Undead seat: select the Necropolis, tap `Rally`, tap the stone quarry, queue Thralls. They walk to the quarry and stand Idle (`m2-05-rally.png`, `m2-06-after-rally.png`; state: Thralls 16–18 at (9,19) `Idle`). 1/1 for each. |
| F2 | High | **Unintended 460 g hero purchase.** A tap meant for a worker selected the Necropolis behind it. The next tap landed on the bottom-right slot, which is `Build` on a worker card but `Malachar 460g 80w` on the HQ card. | Undead, about 3 min: tap a Thrall that is walking past the Necropolis (`m2-08-econ.png`, CSS 142,525), then tap the bottom-right card slot (CSS 356,883). The hero is queued and gold drops to 32 (`m2-09-undead-build.png`). 1/1. |
| F3 | High | **Repair (and probably select) misses most of the HQ art.** | Human, Hall damaged: tap `Repair`, then tap the Hall roof (CSS 112,295), walls (110,320) or left base (70,352) at ZOOM CLOSE. Each tap answers "Tap one of your damaged buildings. REPAIR stays armed." (`23-repair-tap2.png`). Only a tap near the anchor cell (100,372) is accepted (`25-repair-tap4.png`). Misses: 3/4. Source-only cause: `FirstMatchCommandCard.RepairSiteAt` uses a 1.6-cell radius around the HQ's anchor cell, because the HQ is a unit and not a building footprint. |
| F4 | Medium | **Workers go idle next to an enemy that is hitting the Hall.** | Human, Grunt attacking the Hall: select 7 Peasants and tap the Grunt. They kill it, then all 7 stand Idle while a second Grunt keeps hitting the Hall (`19-fight-workers.png`: 7 IDLE, Grunt on the Hall). 1/1. |
| F5 | Medium | **Placement stays armed after CONFIRM, and the build grid covers the map.** | Human: Build, Barracks, Barracks, tap land, tap again. The site is placed and the bar reads "Barracks x1 – Tap land to place another". Then tap the Hall to select it: this tries a second Barracks ("Not enough wood", `06-hall-selected.png`). Separately, with the build grid open during a raid, taps meant for the map picked `Settlement` (`16-farm-two.png`). 1/1 each. |
| F6 | Medium | **The command card changes slot positions with the selection.** | Workers: `Move` is slot 1 and `Attack` slot 3 (`02-workers-selected.png`). Army: `Attack` is slot 1 and `Move` slot 3 (`m2-23-army-more.png`). Once a building is damaged, worker slot 3 changes from `Attack` to `Repair` (`17-base-under-attack.png`). Seen every time. |
| F7 | Medium | **The rally line starts off-screen.** After setting a rally, a yellow line runs from beyond the top-right screen edge to the flag instead of from the building. | Undead: select the Necropolis, tap `Rally`, tap the quarry (`m2-05-rally.png`, `m2-06-after-rally.png`). Seen in 2 frames in 1 session. The cause is not known. |
| F8 | Low | **The result screen's "Buildings razed" looks wrong.** | Match 2 shows `Buildings razed 12`, but the Human seat had a Town Hall and a Barracks (`m2-29-victory.png`; state `buildingsRazed [12,0]`). 1/1. Unverified: it may count something else. |
| F9 | Low | **The default placement ghost sits on the Hall's roof yet says "site is clear".** | Human: Build, Barracks, Barracks. The ghost first appears overlapping the Town Hall art (`05b-barracks-place.png`). It is probably a footprint behind the Hall and drawn under it, which confuses a player. 1/1. |

### Pacing and opponent (seen, with my judgement marked)

- **Income is very fast.** Three Peasants on gold took gold from 180 to 1305 in about 2.3 min (`08-hall-card.png`). By about 5 min, wood and gold each sat at 1500–2000 unspent in matches 1 and 3. Buildings look finished within seconds of placement (`05d-barracks-confirmed.png`, `m2-14-after-gold.png`). Judgement: the bottleneck is not resources but knowing which resource. That makes F1 the deciding factor of a match.
- **The computer is flat.** In all 3 matches it had a Barracks by tick 100–660. It stayed at 3 workers and 1 production building to the end, and the result screens show "Buildings built 1". It raids with 2–3 melee units at about 3.5–5.5 min and repeats. It never escalated, expanded or defended. An 18-unit push killed the HQ in about 10–20 s. Judgement: the computer is not fun at Normal. It punishes inattention early, then offers no resistance. Raids at 3.5 min were silent unless the camera was there: the "Base under attack!" banner showed only in match 1, during the later raid.
- **Combat is readable one-on-one** (a Grunt with a red cape against blue Peasants, `18-attack-tap.png`) but **not at army scale** (see V5).
- No stuck units or pathing failures were seen beyond AI-366. Units did park on top of buildings (V5).

## 2. Visual design at phone zoom (emulated 412 x 915 at DPR 2)

| Topic | Seen | Judgement |
| --- | --- | --- |
| V1 Unit silhouettes | Units are chunky, with a white outline and a ring when selected. Heroes are large and distinct (the Lich, `m2-14-after-gold.png`). Dwarf units are squat and round and clearly different (`m3-12-march.png`). Undead Skeleton Warriors read as bearded little men with cleavers rather than skeletons (`m2-01-opening.png`). Sylvan Archers read as rabbit-eared figures (`m3-11-last-attack.png`). | Good for size and outline. Some units are hard to identify by species. |
| V2 Team colour | Human blue, Orc red, Undead violet and Dwarf marigold all stand clear of the grass. **Elf green sits on green grass**: Grove Tenders and Bladedancers merge into the ground, and only the white outline separates them (`m3-01-elf-opening.png`, `m3-12-march.png`, `m3-13-big-fight.png`). | Elf seat colour fails the contrast check on the default terrain. |
| V3 Building identity per race | All five HQs use one template: a stone box, a pitched roof and a banner skirt in the race colour (`01-opening.png`, `m2-01-opening.png`, `m3-01-elf-opening.png`, `m4-01-orc-opening.png`). The Elf Elder Hall has a **violet slate roof** like the Undead, while its card portrait is a tree (`m3-02-hall.png`). The Undead Necropolis, Crypt and Graveyard are nearly the same shape (`m2-14-after-gold.png`). The Elf Blade Circle repeats the hall roof (`m3-07-base.png`). Seed Grove (a lilac tree on a plinth) is the stand-out exception. | Race and building identity rely on tint, not silhouette. That is the opposite of the chunky, recognisable outlines in the style reference. |
| V4 Terrain value separation | Flat mid-green grass, soft blurred patches, one brown path and grey boulders. The fog edge is a blurred staircase of grid cells (`01-opening.png`, `m2-21-zoom-far.png`). At the opening, about 40% of the play area is black unexplored void above the base. | Low value range. Units and buildings get little support from the ground, and it reads as a blurred grid rather than painted ground. |
| V5 Clutter in fights and at base | Trained units stand on top of their production building, and the x-ray silhouettes behind buildings are drawn as big translucent colour blobs (`m2-19-army-growing.png`, `m3-08-placing.png`, `m3-11-last-attack.png`). An army fight becomes one ball in which HP bars, unit types and the enemy cannot be told apart (`m2-27-big-fight.png`, `m3-13-big-fight.png`). | The biggest readability problem at real zoom. |
| V6 HUD hierarchy and thumb reach | The top bar takes 100 CSS px and the bottom HUD plus the awareness row about 290 px, leaving about 63% of the screen for the world. The command card and group buttons sit in the thumb zone and are at least 48 px. **MENU, BASE and the alert button `LAST ATTACK` sit at the top edge**, out of one-handed reach, and the "Base under attack!" banner is up there too (`17-base-under-attack.png`). The minimap is about **44 x 30 CSS px** (`m4-03-minimap-clip.png`). ZOOM covers ortho size 15.5 to 19 on this aspect (source: `AwarenessMinZoom`), so CLOSE and FAR look almost the same, and a pinch cannot go further (`m2-19-army-growing.png` vs `m2-21-zoom-far.png` vs `m2-22-pinch-out.png`). The MAP overview is mostly black early and has no gold, tree or enemy-HQ markers (`m2-17-map-overview.png`). The ZOOM button shows the current state ("ZOOM FAR") rather than what a tap will do. | The thumb zone is used well. Awareness tools are present but too small or too narrow in range to change decisions. |
| V7 Text legibility | HUD labels are 14–18 CSS px with high contrast and legible. Some hints are cryptic: "60g, 105g, 72g. Queue 0." (`m2-15-crypt-card.png`). Green and red placement toasts are drawn right over the ghost being placed (`05c-barracks-moved.png`, `m3-04-bladecircle-ghost.png`, `m2-12-two-graveyards.png`). | Readable, but toasts hide the thing they describe. |
| V8 Effects | Flames and smoke on damaged buildings are clear. Hit flashes are small white puffs (`m3-13-big-fight.png`). There is no clear death or kill beat in an army fight. | Building damage works. Unit combat feedback gets lost in the clutter. |
| V9 Cross-race and cross-screen consistency | The in-game atlas art is soft painted. The lobby race icons and the lobby/result background are voxel-pixel style (`m2-00-lobby.png`, `28-defeat-result.png`). The lobby names the races "Valorian Crown / Bloodfang Horde / …", while the result screen says "Human vs Orc". | Two art languages and two naming schemes side by side. |

No cosmetic change proposed below adds a competitive advantage. A colour or outline change has to apply equally to both seats.

## 3. Top 10 improvements (ranked)

| # | What I saw (shot) | Why it matters to a phone player | Concrete fix | Owner | Size |
| --- | --- | --- | --- | --- | --- |
| 1 | One tap sends every worker to one resource, new workers spawn idle, and a rally on a resource does not gather (`03-gold-order.png`, `16-farm-two.png`, `m2-06-after-rally.png`). This lost match 1. | Managing workers one at a time is the most tap-heavy chore on a phone, and the mistake shows up minutes later as "can't build". | Newly trained workers auto-gather the nearest resource with the fewest workers. A rally on a deposit means gather. Add a `Split` (auto-balance) button to the Workers card. Show a low-stone/low-wood hint when a build is blocked. | Sim + HUD | M |
| 2 | Card slots move between selections, and a hero costing 460 g sits in the slot that is `Build` for workers. Repair replaces Attack, and placement stays armed after confirm (`m2-09-undead-build.png`, `02-workers-selected.png` vs `m2-23-army-more.png`, `06-hall-selected.png`). | Muscle memory decides phone play. A misplaced thumb spends a fortune or issues the wrong order. | Pin Move, Stop and Attack to the same slots on every unit card. Put contextual actions (Repair, abilities) in their own slot, never in place of a core order. Ask for a second tap to confirm a purchase of 300 g or more. End placement after one confirm unless the player taps `+1`. | HUD | S |
| 3 | Raids are silent unless the camera is there. The alert button sits at the top edge, the HQ HP is not shown in the HUD, and workers go idle beside attackers (`17-base-under-attack.png`, `19-fight-workers.png`, state in match 3). | On a phone you are usually looking elsewhere, and match 1 ended because I learned too late. | Move the attack alert into the bottom HUD as a large pulsing button. Add the HQ HP to the top bar when it is below 75%. Pulse the minimap edge. Workers and army that finish a target auto-acquire the nearest attacker within a short leash. | HUD + Sim | M |
| 4 | Units park on top of their production building, x-ray silhouettes render as filled colour blobs, and an army fight becomes one ball (`m2-19-army-growing.png`, `m3-11-last-attack.png`, `m2-27-big-fight.png`). | You cannot count your army, see who is losing or pick a target at phone size. | Spawn units at a door cell and send them to a default rally 2–3 cells in front of the building. Draw x-ray as a 1–2 px team-colour outline, not a translucent fill. Add a separation radius so idle and attacking units spread into a loose blob. Draw HP bars above the outline, sorted to the front. | Art + Sim | M |
| 5 | Elf green team colour on green grass (`m3-01-elf-opening.png`, `m3-12-march.png`). | The Elf seat is the hardest to find and select on the default map. | Move the Elf seat colour to a saturated teal or jade with a darker outline, or give every unit a team-colour ground disc under its feet. Check all five seat colours against every terrain tile. | Art | S |
| 6 | All five HQs share one template, the Elf hall has an Undead-like violet roof with a tree portrait, and the Undead Crypt, Graveyard and Necropolis look alike (`m4-01-orc-opening.png`, `m3-02-hall.png`, `m2-14-after-gold.png`). | Silhouette is how a player reads the enemy's tech and their own build at a glance. A tinted twin breaks it. | Give each race one strong silhouette motif (Orc: spikes and a tall hide tent; Elf: a living tree hall matching its portrait; Undead: a ziggurat and spires; Dwarf: a squat mountain gate). Give each production building its own roofline. Keep team colour on banners. | Art | L |
| 7 | The computer stays at 3 workers and 1 barracks, raids with 2–3 units and never escalates. Normal was beaten by one push at 8.7 min (result screens, state logs). | After the first 5 minutes there is nothing to beat, so there is no reason to use the awareness tools or upgrades. | Give each difficulty a worker target, a second production building by about 4 min, and waves that grow on a timer (for example 3, 6, 10 units). Announce waves ("Enemy force approaching from the east"). Keep a home guard when the HQ is attacked. | Computer AI | M |
| 8 | The minimap is about 44 x 30 px, ZOOM spans only 15.5 to 19, and the overview is black with no landmarks (`m4-03-minimap-clip.png`, `m2-21-zoom-far.png`, `m2-17-map-overview.png`). | Awareness tools that barely change the view are not used. Players fall back on scrolling with two fingers. | Make the minimap at least 96 px or a tap-to-expand tile. Raise the FAR zoom so the view shows roughly twice the area on portrait. Mark gold, quarry and the enemy start (or last-seen buildings) on the overview. Label ZOOM with the next state. | HUD | M |
| 9 | The HQ repair hit area is a 1.6-cell circle at the anchor, so taps on the roof and walls miss (`23-repair-tap2.png`, `25-repair-tap4.png`). | The player taps the big building they can see, gets "Tap one of your damaged buildings", and the HQ dies under pressure. | Hit-test the HQ against its drawn sprite or its full footprint rectangle for Repair, select and Attack targeting. Then do the same for every building. | HUD / Sim | S |
| 10 | Flat, low-contrast grass with a blurred grid-staircase fog edge, and about 40% black void at the opening (`01-opening.png`, `m2-21-zoom-far.png`). | Units and buildings need a calm, warm ground with value steps to read against. Black void wastes the scarce screen space. | Paint a warm two- or three-value ground (light dirt around bases and paths, darker grass at the edges) and add a soft painted fog vignette in place of the stepped blur. Frame the opening camera so the base sits centre-low with the explored area filling the view. | Art | M |

Also noted (not ranked): the rally line starts off-screen (F7), placement toasts cover the ghost (V7), the result-screen stat (F8), lobby voxel art vs in-game painted art (V9), and the cryptic "60g, 105g, 72g" hint.

## Pending and unverified

- Physical touch, real-device DPR, frame time p50/p95/p99, memory and thermals: **Pending** (no device; SwiftShader frame times say nothing about a phone).
- Time to first order and first recruit, and touch-to-feedback latency: **Unverified** (not instrumented this session).
- Hard difficulty: **not played**.
- F7 and F8 causes: **Unverified**. F3's cause is source-only. Everything else in Findings is actual-played, with n/N as given.

## Proposed follow-up IDs (the coordinator decides)

- AI-368 Worker auto-gather, gather-on-rally and Split (item 1).
- AI-369 Command-card slot pinning, a confirm for expensive purchases, and single-shot placement (item 2, F5, F6).
- AI-370 Attack alert in thumb reach, HQ HP in the HUD and an auto-acquire leash (item 3, F4).
- AI-371 HQ hit area matches its art (item 9, F3).
- AI-372 Computer escalation: workers, second production and growing waves (item 7).
- Art wave follow-ups for items 4, 5, 6 and 10, plus the rally-line fix (F7).

## Exact next action

The coordinator triages items 1, 2, 3 and 9 (HUD/sim, mostly S–M) into the next card batch. The art director reviews items 5 and 6 against the WC3-style brief before art wave 2 continues.
