# AI-128 Live reference playtest (PARTIAL)

Date 2026-12-06. Tester: Game Playtester. URL https://ash-and-iron.onrender.com/ (Phaser/TypeScript, bundle `assets/index-DGrkooG2.js`; no version string shown in the UI). OS Windows 10.0.19045, Playwright Chromium headless, one session at a time. Layer: **Phaser reference, live deploy, desktop 1280x800, mouse and keyboard**. First load 22 s (cold start was mild; later loads 1.3 s). One page-level console error: a 503 for one resource on first load.

**Status: partial.** Covered: menu, settings, wiki, solo match setup, economy, building, production, hero gate, tiers, explore, attack-move, groups, pause, victory, defeat, result screens. **Not covered:** mobile portrait 412x915 touch run, Practice lessons, save/resume and Leave dialog, heroes in play, combat close-up, fog detail beyond screenshots, Control Points, other maps/races, online UI, WebKit. Those are Unverified, not passed. Normal input only (clicks, wheel, keys). Some Gather/Train menu clicks used Playwright locators (real pointer events). Evidence: `docs/team/ai-128-captures/` (80 JPEGs, 6.3 MB). Driver scripts in `.tmp/ai128-*` (not committed).

## Match 1: Valorian vs default (Orc) computer, Normal, Ashford Crossing Expanded, Classic
Played to **Victory at 36:42** (screenshot d73). Match 2: Hard, Ashford Crossing Classic: **Defeat at 1:41** (d80), no army built.

## Feature inventory (matrix row = parity-matrix.md ID)
| Area | Player action | Observed live | Evidence | Matrix |
|---|---|---|---|---|
| Menu | Lobby | Battlefield voxel-art background, "Ash & Iron" title, "Five factions. One battlefield.", status pill "Online". 5 faction cards (Valorian Crown "Flexible infantry · Moderate mobility", Bloodfang Horde "Fast attacks · Shorter ranged reach", Ironbound Clans "Strong siege · Slow armies", Sylvan Covenant "Fast archers · Fragile troops", Hollow Legion "Cheap skeletons · Slow economy"). Valorian preselected. Lobby needs scroll at 800 px height. | d01 | 2.01, 2.03-2.08 |
| Menu | Buttons | Play now (primary), Customize solo (disclosure), Find opponent, Practice, Practice lesson select, Play with a friend, Join + ROOM CODE input (5 chars), Match settings, How to play, Game wiki. Footer: "Solo or 1 vs 1 / Six battlefields / Custom match rules". | d01, d02 | 2.10-2.12, 2.19-2.28, 2.36-2.38 |
| Menu | Customize solo | Computer difficulty Easy / Normal* / Hard; Computer race: Default opponent* / the five races. | d02 | 2.11, 2.12 |
| Menu | Practice lesson list | First orders, Build a farm, Attack move, Army groups, Replenish a group, Hero abilities, Naval transport (listed; not played) | DOM | 2.19-2.25 (Unverified) |
| Menu | Match settings | Game type Classic*/Control Points; Battlefield (6): Ashford Crossing Classic 88x40 "Compact · two bridges", Ashford Crossing Expanded 176x80* "Large · four bridges", Pinewatch Vale 112x64, Ironbreak Pass 144x72, Twinmere Basin 160x88, Shattered Isles 192x112; Population limit 500; Time limit (minutes) blank=Unlimited; Random starting positions (on); Allow 90 s reconnect (off); per resource Sites per side / Stock per site / Active workers per site / Starting amount: gold 7 sites, 5 workers, 300; stone 7, 5, 120; trees 1242 sites, wood 180; Reset defaults, Save settings. Control Points text: "First to 180 points wins. At the time limit only objective points are counted." | d03, d04 | 2.29-2.35 |
| Menu | How to play / Game wiki | Dialog with two tabs. Wiki: faction select, description with "Counterplay", collapsible unit entries. Rosters: Human Footman, Pikeman, Archer, Crossbowman, Knight, Aldren the Warden, Nera the Pathfinder, Siege Engine, Scout, Peasant, Transport Ship, Warship. Orc Grunt, Cleaver, Spearman, Axe Thrower, Ogre, Gorak Ironhand, Vesha Emberbow, Siege Engine, Scout, Peon, ships. Dwarf Ironbreaker, Hammerguard, Thunderer, Runebolt Gunner, Stoneguard, Thorin Stoneheart, Bromm Thunderforge, Siege Cannon, Tunnel Pathfinder, Delver, Armored Ferry, Iron Warship. Elf Bladedancer, Thorn Guard, Sylvan Archer, Forest Sentinel, Grove Warden, Faelar Swiftwind, Aelindra Moonwhisper, Thorn Ballista, Druid, Woodland Scout, Grove Tender, Leaf Ferry, Grove Warship. Undead Skeleton Warrior, Ghoul, Bone Archer, Grave Marksman, Abomination, Vorrak the Deathlord, Malachar the Lich, Bone Catapult, Necromancer, Grave Wisp, Thrall, Soul Barge, Dread Warship. | d05, d06-* | 2.27, 2.28 |
| Start | Play now | Match screen in ~1 s. Start: Town Hall, 3 Peasants (idle), 3 Footman, 1 Pikeman, 2 Archer, 300 gold / 180 wood / 120 stone, pop 9/10. Banner "Valorian Crown vs Computer · Destroy the enemy headquarters". Fog: only a disc around HQ visible. | d10 | 3.01-3.04, 3.10 |
| HUD | Layout | Top: wordmark, banner, Gold/Wood/Stone/Population, Options, Pause, Sound on, Leave. Middle: battlefield. Troop bar: All troops n, Hero n, per-type buttons (+ Scout, + group names like "Strike 36/36"). Bottom: minimap, selection portrait/name/detail/HP bar, expand-map, Base, Idle: n, Workers, Production n, then context buttons. | d10, d69 | 3.01-3.06, 3.35 |
| Select | Click a worker | Detail "Idle · Right-click a mine, tree or quarry to gather."; Gather menu may open automatically (Mine gold / Chop wood / Quarry stone); buttons Gather, Build queue, Build, Stop, Deselect, red Kill. Selection ring + HP bar. | d11 | 3.16, 3.20 |
| Select | Workers button / Idle: n / key I | Workers selects all workers; Idle cycles and recentres camera on idle worker (disabled at 0). Key Q = select all (source). | d13 | 4.03, 4.04 |
| Select | Troop bar All troops / type | Selects all army without workers; types; scouts appear after training. Drag box and double-click: described in guide, not exercised. No control-group keys (source: only Esc I Q A S H and arrows). | d58, d60 | 4.35, 3.40, 3.45 |
| Orders | Gather via menu | Mine gold / Chop wood / Quarry stone assigns selection to the nearest source. Right-click on a deposit also works. Idle workers produced by training stay idle (no auto-gather). Message "No nearby resource source has a free worker slot." appears (per-site worker cap). | d12, d27 | 3.16, 3.17, 4.01, 4.08 |
| Economy | Rates (measured) | One peasant gold about +10/s (600/min shown in Options), wood about 7/s each, stone about 5/s each. Normal-AI run: 8 workers reached 25k wood, 14k stone in about 35 min. Matches source (gold 30/28 ticks, wood 35/24, stone 25/32 at 20 ticks/s). Options sheet shows "Gold +600/min · Wood +840/min · Stone +0/min" and a worker breakdown. | d30 | 4.05 |
| Build | Build menu | Barracks 90w/45s, Farm 70w/20s, Stone Wall 28s, Blacksmith 105w/65s, Settlement 150w/75s, Archery Range 100w/40s (needs Town Hall L2), Guard Tower 55w/85s (L2), Stables 135w/100s (L3), Harbor 145w/80s (L3). Locked entries greyed with reason. | d14 | 4.11, 4.12, 4.23, 4.24 |
| Build | Placement | Click building, then ghost follows pointer as a coloured tile; tip bar "Farm · Tap to build again. Drag to cancel. Cancel". Cost deducted on placement. Repeated clicks place several (5 farms in one pass). Esc or drag across battlefield cancels and deselects. Farm +10 pop (cap 10 to 20), Blacksmith/Barracks built by workers in tens of seconds. | d15, d17, d45 | 3.08, 4.09, 4.11, 4.13 |
| Reject | Placement/insufficient | "Too close to another building." / "Blocked by terrain." / "Not enough stone." shown in the placement tip; no cost taken; placement mode stays active. | d16, d43 | 3.28, 4.10 |
| Production | Barracks selected | Buttons Train, Footman 75g, Pikeman 105g, Cancel last, Repair to full HP, Set rally point, Demolish. Detail shows "Footman · 35% · 4s". Footman about 6 s. Cancel last refunds the full price and frees reserved pop. Rally: "Choose a rally point. Cancel", new units walk to it. | d20-d23 | 4.17, 4.28, 4.27, 3.19, 4.25, 4.26 |
| Production | Town Hall | Train Peasant 60g, Scout 85g, hero entries; Upgrade; Repair; Set rally point. | d42 | 3.21, 4.16, 4.19 |
| Production | Global Production sheet | Tabs Recruit / Upgrades / Queues / Army groups / Close. Recruit rows with price, pop, "1 ready", buttons +1 +5 +10 (heroes +1 only). Locked recruits disclosure ("Archer requires Archery Range", Knight/Siege Engine need Stables, ships need Harbor). "Need more population" notice. Queues tab: per building "n queued · next 4s · total 23s" with Cancel. Batches split across producers (Barracks 20, Range 10). Game keeps running while the sheet is open. | d31, d36, d39, d50-d51 | 4.31, 4.33, 3.29, 3.31 |
| Tiers | Town Hall Upgrade | Sheet: "Level 1 to 2 · 24s", cost 240g/150w/70s, "Requires Barracks (ready) · Blacksmith (missing)", shortage line, unlock list; Confirm upgrade. L2 to 3 costs 480g/280w/150s, 44 s, needs Archery Range + Guard Tower. Max level 5. Pop cap rose 20 to 70 by farms. Upgrade progress shown on HQ detail. | d41, d44, d47 | 4.21 |
| Tiers | Heroes | Aldren the Warden and Nera the Pathfinder, 460g + 80w, **locked until Town Hall Level 3** ("Requires Town Hall Level 3"); +1 button disabled before. Not recruited or played (partial). | d41-d42 | 4.32, 4.53 |
| Tiers | Smithy research | Blacksmith: Weapons +2 dmg (85g 23w 12s), Armor +1, Ranged precision +2, Troop vitality +12 HP, Ranged reach +12, Troop speed +5%, plus Upgrade all walls/towers. Levels to 5 with HQ tier. | d32 | 4.22, 3.30 |
| Camera | Wheel, arrows, Base, minimap | Wheel zooms (wide range); arrow keys pan; Base focuses HQ; minimap click jumps camera (stays armed in attack-move); expand button opens Tactical map (Close map, Base, Army, Last attack when alert exists) with explored terrain, camera rectangle, red enemy blob. | d52-d56, d60 | 3.11-3.14, 3.13 |
| Scouting | Scout + Explore | Scouts trained at Town Hall; Explore button auto-explored and found the enemy base in about 25 s; both scouts died. | d58-d59 | 4.41, 3.24 |
| Orders | Attack move | Button Attack move (key A) arms ("Choose where to attack-move. Cancel"), disarms after one order. Army of 36 crossed bridges in two columns and reached the enemy base in about 1 min. Formation button cycles Line / Compact / Spread. | d63-d65 | 4.34, 3.42, 4.37, 4.38 |
| Groups | Army Groups | Groups button or Production tab: Create Group (from selection, name input), Add to Group, Remove from Group, Saved template + Load template, Create Empty Army Template, All groups. Group appears in troop bar as "Strike 36/36". | d66-d69 | 4.48-4.50 |
| Pause | Pause | Button toggles to Resume; resources stop. No pause overlay or banner, only the label. Sound toggle works (Sound on/off). | d70 | 3.32, 5.12 |
| Options | Options sheet | Build, Army groups, One-finger camera drag, Favorite building, Box selection (All/Military/Workers), Graphics (Auto/Low/Medium/High, default High here), Economy summary. | d30 | 3.05, 3.33, 3.40 |
| End | Victory | HUD banner "Victory · Review the battlefield", buttons Match statistics, Leave. Result dialog: map, "Victory", "Bloodfang Horde lost their headquarters.", "Match stats · 36:42 played", 16-row two-column table (gold/wood/stone gathered, soldiers trained, units trained, buildings completed, enemy buildings razed, enemy units killed, units lost, buildings lost, surviving army, resources in reserve, military value, completed research, objective control, final score), buttons Back to map, Play again, Back to lobby. Result dialog had closed by itself when I looked; reopened via Match statistics. Back to map = read-only view (Options, Sound, Match statistics, Leave, Base). | d72-d74 | 3.46-3.51, 4.66, 4.70 |
| End | Back to lobby | Lobby shows no Resume after a finished match. | d75 | 2.14, 5.07 |
| End | Defeat | "Defeat · Review the battlefield", "Valorian Crown lost their headquarters.", same stats (1:41). | d80 | 3.46, 4.66 |
| AI | Hard computer | Alert text "Base under attack" at about 90 s; at 101 s my 3 starting Footman, Pikeman, Archers were dead and HQ gone at about 122 s (match ends at 1:41 by stats; wall times approximate). Enemy had trained 19 soldiers by then. | d80 | 4.57, 2.13 |
| AI | Normal computer | **No attack on my base in 36:42** while stats say it trained 495 soldiers and 487 survived; my 34 troops destroyed its HQ in about a minute and lost 6. Looks like a stuck or idle AI on the expanded map, or stats counting something else. Unexplained. | d73 | 4.57, 4.62 |

## Matrix rows that disagree with live
- **3.45 / 4.35 shortcuts and groups:** reference has no Ctrl+digit control groups; "groups" are Army Groups. Row 3.45 lists right click, Shift, A, Q, S, H: live also has I, Esc, arrows, wheel; Shift not exercised.
- **4.31 / 4.16:** matrix assumes Hall trains Peasant 60 gold, 95 ticks: live peasant batch of 5 took about 23 s (about 4.6 s each), consistent. Footman about 6 s. Fine, but heroes need **Town Hall Level 3** (4.32/4.53 should say so; 2.24 hero practice also).
- **4.12:** build list live also includes Stables and Settlement; Stone Wall costs 28 stone only; Guard Tower needs Town Hall L2.
- **3.17 Gather here:** works by right-click on a deposit on desktop and via Mine/Chop/Quarry buttons; no "Gather here" button seen for a worker (button exists in HTML but hidden).
- **3.46/3.51:** result dialog dismisses itself; Match statistics button re-opens it; finished match is viewable read-only (matches 3.51).
- **4.57:** "Orc as computer" is verified in Unity; live Normal AI never attacked in 36 min, so Unity's scripted raid time cannot be compared to a live first-attack time. Hard AI attacked at about 1:30.
- **2.14-2.16 Resume/confirm:** not observed (Leave dialog untested).

## Top 10 gaps for Unity (L1 to L5 order)
1. (L1) Real main menu with five race cards, Play now, Customize solo (Easy/Normal/Hard + opponent race) and Match settings; difficulty must change real AI behaviour (live Hard kills an undefended base in under 2 min).
2. (L1) Solo result screen with the 16-row two-sided statistics, Back to map (read-only), Play again, Back to lobby; defeat path as well.
3. (L1) Finished match removes the save; lobby shows no Resume afterwards (resume/leave semantics still to verify live).
4. (L2) Contextual HUD: Gather menu (Mine/Chop/Quarry), Build menu with locked reasons, placement tip bar with Cancel and reject text, drag-to-cancel, repeat placement.
5. (L2) Global Production sheet (Recruit +1/+5/+10, Upgrades, Queues, locked recruits, ETA) and per-building Train, Cancel last, Set rally point.
6. (L2) Tactical map, Base, Idle: n, Workers, troop bar with All troops/types, minimap, wheel zoom, Esc/I/Q/A/S/H/arrows.
7. (L2) Attack move arm-and-point, Explore, Stop, formations Line/Compact/Spread.
8. (L3) Town Hall tiers (L1 to 5), Blacksmith research, Archery Range/Guard Tower/Stables gating, heroes at L3.
9. (L3) Army Groups (create, add/remove, templates, All groups), five races with full rosters from the wiki lists.
10. (L4) Six maps with Classic/Control Points, time limit, stock and worker caps per site; naval.

## QOL suggestions (not parity)
- Pause shows only a button label; add a clear paused overlay.
- Result dialog vanished unprompted; keep it until dismissed.
- New peasants spawn idle: offer auto-gather or a rally-on-resource.
- Gather menu auto-opens on a click-select but not via Idle; make consistent (the button toggles, so scripted clicks failed twice).
- Tell the player the stat reason when "No nearby resource source has a free worker slot." is stale in the HUD (kept showing for minutes).
- Lobby needs scroll at 800 px; the Play now button is visible, secondary actions are not.
- Attack-move disarms after one order; Shift to chain would help.
- No confirmation for Kill (red button) was observed; consider one.

## Open / unverified
Mobile touch run (412x915), Practice (7 lessons), Leave dialog and save/resume, hero play and abilities, ranged/melee combat close-up (I zoomed in too far and missed the fight), fog detail, double-click select, box select, Control Points, other maps and races, Hard/Easy comparisons, online UI.

## Exact next action
Resume AI-128 with a fresh session: run mobile 412x915 touch (`.tmp/ai128-server.mjs mobile`), then Practice First orders, Leave then lobby resume check, a Level 3 hero recruit with a close-range combat capture, and a Normal-AI first-attack timing on Ashford Crossing Classic. Append to this file.
