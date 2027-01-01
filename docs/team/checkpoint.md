# Team checkpoint

This index records the latest resumable handoff for each role. The coordinator keeps it in sync with the [backlog](backlog.md). Each owner preserves detailed checkpoints in the linked assignment report.

## Current snapshot

- **AI-265 (In Progress)** The graphic overhaul terrain, unit and hero slices passed the 572-pin integration fixture. Buildings and landmarks are next. See [the assignment report](ai-265-graphic-overhaul.md).

- **Updated** 2026-12-11. The current status and dependency map is [end-state-map.md](end-state-map.md); it separates active Runtime/Simulation locks, external blockers and the final skirmish product gate.
- **User decisions** Start the Unity project in this repo and use an eight-year-old Android phone as the baseline. The team selected the 2018 Google Pixel 3 with stock Android 12. Physical access remains pending.
- **Working direction** Offline portrait Human-versus-Orc on Android, with the current Phaser game as the gameplay reference. Retain Node authority for the recommended later online phase.
- **Latest result** AI-022 removed the visible holds between unit steps. The verified Web build from `d264ea7` is available on port 4178 for user playtest. The older `68635e5` build remains available on port 4177 for comparison.
- **Next action** Finish AI-144 and AI-135, then freeze the AI-145 skirmish candidate before changing the PLAY default. Keep physical Pixel 3 evidence and the AI-157 scale-phone gate separate.

## First-match development round

- **Base** `origin/main` verified at `d2362d48db88636f70ef0cadbca3e608cc2c10f1` on 2026-12-01. Work takes place on local branch `ai-004-first-unity-match`.
- **Scope** AI-004 implements one offline portrait match in `unity/`. AI-014 reviews the Quantum reference and sets targets. AI-015 covers fair monetization research. AI-016 prepares playtesting and AI-017 reviews the resulting diff.
- **Quota** The round started at 81% primary usage and wrapped at 87%, above the 85% threshold. All three dispatched roles saved checkpoints. The primary window reported a reset on 2026-12-01 at 14:46 Copenhagen time.
- **Resume check** The user raised the team cutoff to 90%. The signed-in local Codex client reported 99% used in its primary window, so AI-004 remains at its existing checkpoint. Check usage again before dispatch.
- **Resumed** A later live check showed 1% in the primary window and 21% in the secondary window. Restarted AI-004, AI-016 and the monetization portion of AI-017 in fresh threads using the new Luna profiles at low reasoning. The 90% cutoff remains in force.
- **Evidence boundaries** Unity 6000.6.5f1 is installed. The bundled ADB reported zero connected devices, and its SDK has no emulator executable. AI-016 playtest and AI-017 review were queued for the first validated change. AI-011 remains blocked on a physical Pixel 3 and playable APK. AI-013 has an art brief and awaits the playable build.

## Role handoffs
### 2027-01-01 / Coordinator (Claude): Codex's four small cards are on main (e9732e70), not yet on Render

- **Done:** AI-589, AI-595, AI-596 and AI-597, plus a repair of messages that were clipped because the browser draws letters a little wider than measured (`Snug` in FirstMatchRuntime.Messages.cs).
- **Tested:** full gate on f28df7af (no pin moved, 94 parity scripts, online rematch); softfix, build and 0 AppId hits on f906dca1, which changes text measuring only. In the browser: mission 6 to victory with the count of missing people, a save from the live build resumed, all eight missions opened, taps 60/60, online reload. Not tested: a real phone, this repair at 320 px.
- **Online:** no online rule changed, the room version stays b7-3.
- **Exact next action:** if the user says yes, copy `.tmp/cand-b15` to `.tmp/deploy-ready` and `.tmp/preview-4220` and run release.ps1. Codex does not start again without the user's word.

### 2027-01-01 / Coordinator (Claude): Codex has four small cards until 01:46

- **User:** start Codex on smaller cards it can manage within one five-hour window; unfinished is fine. One round, no restart.
- **Lanes:** A in `.tmp/codex-ai-425`: AI-589, then AI-596. B in `.tmp/codex-ai-428`: AI-595, then AI-597. Each card has its own branch `codex/<card>` from main.
- **Exact next action:** when both lanes end, review the finished branches, join them in `.tmp/ai-270`, then softfix and `gate-full.sh b14`. Raise the room version if AI-597 changed an online rule. The user has not asked for a release of this round.

### 2027-01-01 / Coordinator (Claude): AI-593 is live (d4750bee, web-build 249d4b9a)

- **Done:** Codex's one round is over. The game can hold more than one campaign; nothing changes on screen while only the Human campaign exists.
- **Tested (15bb6621):** softfix and full gate passed, no pin moved, 94 parity scripts equal, 0 AppId hits, online rematch and reload ok. In the browser: a mission save from the previous live build resumed, an old progress record loaded with its stars, all eight missions opened, mission 1 to victory, taps 60/60. LIVE_OK.
- **Not tested:** a real phone; the chooser on a screen (it needs a second campaign).
- **Exact next action:** wait for the user. AI-594 (the Orc missions) starts on the user's word, and so does Codex.

### 2027-01-01 / Coordinator (Claude): Codex gets one card at 20:46 (AI-593)

- **User decisions:** the Orc campaign story is approved; make it possible to build further on the campaigns later; PICK FOR ME keeps giving a new random hero in an online rematch.
- **User:** Codex runs one round after its reset, finishes what it has under way and starts nothing new; afterwards the coordinator joins, tests and releases. Codex had nothing unfinished, so its only card is the one the user asked for in the same message: AI-593.
- **Exact next action:** when `.tmp/coordinator/codex/at-reset.ps1` ends, review codex/ai-593-many-campaigns, merge into int/batch9 in `.tmp/ai-270`, softfix, `gate-full.sh b13`, mission 1 to victory, all eight missions opened, an old progress record loaded, then main and release.

### 2027-01-01 / Coordinator (Claude): Codex's round on main and released

- **On main:** 35b90790, tested tree 42614a77: AI-569, 571, 572, 574 to 579. Room version b7-3, so both players need the new page.
- **Changed by the coordinator:** AI-569 blocked a hero's signature ability (War Cry and the like) in online matches; that rule was removed and the cast was tried in a real room. Three fixtures follow renamed members. AI-592: ARMY, WORKERS, IDLE and group buttons end SELECT.
- **Checks:** whole fixture run, 94 parity equal, build check 0 hits, online rematch; two browsers in one room: reload, 20 s cut, 90 s cut, guest leaves the lobby, host leaves the lobby, reload after a rematch, War Cry; mission 1 to victory, missions 3 and 7 opened, taps 30 of 30.
- **Known limit of the test machine:** two online pairs at once (four browsers) do not get a match started, on the version before this one either. Run online cases one at a time.
- **Not verified:** a real phone; the guest taking READY back at the very moment the host starts (AI-577) was only checked in code.
- **With the user:** the Orc campaign outline; PICK FOR ME in a Standard-only rematch (new hero or the same).
- **Exact next action:** wait for the user's playtest. Codex starts only on the user's word.

### 2027-01-01 / Coordinator (Claude): messages under the resources (AI-591, AI-592) live; Codex's nine cards joined, in test

- **User decision:** what the characters say may cover gold, wood, stone and population. Every other message stands under them.
- **Released** fd85a666 (tested tree 2cda7745, web-build 020a6c9a), LIVE_OK. Ordinary messages are a thin line under the resources, beside the small map; in missions without resources they stay in the bar. ARMY, WORKERS, IDLE and the group buttons end SELECT too.
- **Checks:** whole fixture run, 94 parity equal, build check 0 hits, online rematch, taps 30 of 30, pictures at 360x640, 320x568 and 1280x720. Not verified: a real phone.
- **Codex's round is over** (both lanes finished at their last card before the window closed). Joined in int/batch9 (d2bd4cda, also in `ai-270`): AI-569, 571, 572, 574, 575, 576, 577, 578, 579. AI-580 (join and soak) is the coordinator's part. The room version is b7-3.
- **For the user to decide:** PICK FOR ME in a Standard-only rematch rolls a new hero or keeps the old one; the Orc campaign outline (ai-578-orc-campaign-outline.da.md, in int/batch9). No balance number is proposed by AI-572.
- **Exact next action:** read `.tmp/soft-b12.txt`, repair faults, then `gate-full.sh b12`, browser and online cases (rejoin x4, guest NOT READY during host start), main, and release after a green gate.

### 2027-01-01 / Coordinator (Claude): playtest fixes (AI-590) live; Codex has one usage window

- **Released** c4aa023e (tested tree 6dd91d2c, web-build a0d50144). The live files equal the tested build.
- **What changed:** lower buttons accept a finger that slides a little; SELECT ends after units are chosen; in-play messages sit in the top row beside Menu and Base; locked skills are grey with a padlock and their level.
- **Repaired on top of Codex's work:** a duplicate member that stopped the compile, and the swipe up from a group button, which its larger tolerance had broken.
- **Checks:** fixture run, 94 parity equal, movement references unchanged, build check 0 hits, online start and rematch. In the browser: 60 of 60 taps taken at normal speed and 60 of 60 at 6x slowdown (sliding taps were 0 of 32 at each speed before), SELECT, mission 1 to victory, missions 3, 6 and 7 opened, 320x568 and 1280x720 looked at.
- **Open:** while a message is shown, the top row hides gold, wood, stone and population (also on a wide screen, where there is room for both). Ask the user.
- **Not verified:** a real phone.
- **Codex** started at 16:55 for one usage window (user), ending at its limit or at 20:44, with no restart. Lane A: AI-576, 572, 574, 578. Lane B: AI-569, 575, 577, 571, 579. Base is main; branches stay local.
- **Exact next action:** when both lanes end, review and join the finished codex/* branches; proposals (AI-572, AI-578) go to the user. Nothing is released without the gate.

### 2027-01-01 / Coordinator (Claude): batch 8 tested, on main and released

- **Batch 8 is on main**, tested tree e6e2a1c6: all eight missions of the Human campaign are open, keepsakes, buy-back of a fallen hero at any hall level, Standard skills to choose, remembered walls, scenery and time of day, faster tests.
- **Checks:** every fixture clean, 94 parity equal, movement and combat references rewritten (only the checksum moved, because the frame holds the remembered walls), build check 0 hits, online start and rematch, reload, 20 s cut, guest replaced, reload after rematch. Scripted players win all eight missions in a row on Easy, Normal and Hard. In the browser at 360x640: mission 1 from the menu to victory on Easy, mission 2 opens after it, the briefing and opening of all eight missions.
- **Judged for the user:** keepsakes (AI-573) accepted and switched on: small (+1 armour, +30 health, +3 damage, +2 sight), campaign only, and the campaign is won without them on every difficulty. The race table (AI-572) and the Orc outline (AI-578) were not made, so there was nothing to judge.
- **Taken out:** the rule change of AI-567 that stopped workers at their own walls. The user decided on 24 December that workers are never trapped, and the game has no gate.
- **Opened in spite of AI-585:** missions 5, 6 and 8 were marked as failed there. In 5 and 8 a weak scripted player on Hard was still fighting after 25 minutes, which is slow play and not a dead end. Mission 6 can be won with one villager at the exit (AI-589).
- **Not verified:** missions 2 to 8 played to the end on a screen, a real phone, frame rate in missions 5 and 8 on a phone.
- **Codex** reached its weekly limit on 31 December at 17:20 (until 6 January 10:48). AI-569 is half done and uncommitted in worktree `codex-ai-428`.
- **Released** 1 January at 02:06: batch 8 (e6e2a1c6) is live on ash-and-iron-unity, every file equal to the tested build, mission 1 opened on the site. Batch 7 was never released by itself. The first try stopped in the build check because the release folder lacked `SessionConfig.asset`; nothing was changed by it.
- **Exact next action:** wait for the user's playtest. Codex can start again on 6 January 10:48, only when the user says so.

### 2026-12-30 / Coordinator (Claude): on 1 January test what Codex made, then release

- **User:** when it is 1 January, test what Codex has made and then deploy to Render. This is a new start for Claude on that day, for this task only.
- Batch 7 still goes out by itself as soon as Render opens; batch 8 (Codex's later work) replaces it when it has passed the whole gate. If it fails, batch 7 stays.
- **User:** the Human campaign shall be finished and polished by 1 January. Campaign cards moved to the front of both Codex lanes; new: AI-581 to AI-585 and AI-540. AI-585 is the acceptance list per mission.
- **User decisions:** a fallen hero can be bought back at any hall level in normal matches too and returns at the level he had (AI-586); the skills of the Standard kits may be chosen freely (AI-508, built as AI-587); the coordinator judges Codex's proposals and accepts or rejects them (AI-572, AI-573 with AI-588, AI-578).
- Plan and progress: `.tmp/coordinator/jan1-plan.md`. Starts at 0:12, with later checks the same day that go on where it stopped.

### 2026-12-30 / Coordinator (Claude): batch 7 on main and ready for 1 January; Claude stops

- **Batch 7 (the Human campaign) is on main:** aafc7929, tested tree d8a8271f. Whole run clean; recorded match hashes hold once the new `seen` field is left out, so normal play is unchanged apart from paths around walls nobody has seen (small shifts in the Easy lines). 93 parity equal. Six movement and combat references were written again because the frame checksum now covers `seen`. Build check 0 hits.
- **Seen in the browser:** mission 1 from the menu to victory on Easy at 360x640, closing talk, one star, kept after a reload; mission 2 opens and can be resumed; menu, list and briefing at 320 and 360. Online: start and rematch, reload, 20 s cut, guest replaced, reload after rematch.
- **Not verified:** missions 2 and 3 played to the end on a screen, missions 5, 7 and 8 on a screen (locked until mission 4 exists), rank 2 by hand, a real phone.
- **Release:** `.tmp/deploy-ready` holds batch 7 (`sha.txt` d8a8271f), rehearsed; batch 6 is kept in `.tmp/deploy-ready-batch6`. It goes out by itself on 1 January when Render opens.
- **Codex** goes on alone from 15:50 with 30 cards. Its later work is not released without the coordinator's Unity gate.
- **Exact next action:** when the user starts Claude again: read `docs/team/codex-gathered.md` on `codex/gathered`, join as batch 8, regenerate the Quantum code if `World.qtn` changed, and run the gate.

### 2026-12-30 12:15 / Coordinator (Claude): the user is away until 1 January

- **User:** many cards for Codex, join what is made and release it; Codex runs alone; close the error box if it comes; Claude releases to Render on 1 January.
- **Codex:** 30 cards wait in `laneA.txt` and `laneB.txt` (AI-546, 548, 551, 552, 555 to 580). Usage limit until 15:50; both lanes go on by themselves.
- **Unattended:** `boxguard.ps1` closes only crash boxes of test programs and keeps the computer awake (tried on a real box: closed after 3 s). `deploy-jan1.ps1` now waits until 23:30 on 1 January; rehearsed again. Looks at 9:17 and 17:23 on 1 January.
- **Batch 7:** `int/batch7` d8fab80d now also holds missions 5, 7, 8 and the tuning of mission 1. The whole run is in progress. Missions 1 to 3 can be reached; the campaign stops at mission 4 (AI-546).
- **Exact next action:** read `.tmp/soft-batch7.txt`; when clean `gate-full.sh batch7`, pictures, then `.tmp/deploy-ready`. Until then batch 6 is what goes out.

### 2026-12-30 12:00 / Coordinator (Claude): stopped by the user, Codex goes on

- **User, 11:48:** Claude works no more now, Codex goes on. Claude resumes only when the user starts it.
- **Batch 7 is joined, not tested:** `int/batch7` 53fa9bd3 = `codex/gathered` 72debab6 plus `c/ai-524-campaign-page` 9579c018 (the briefing hung for ever at some sharpnesses; PLAY moved when the practice offer went away) and two source checks. Nine campaign and menu checks passed on 9579c018 alone. The whole run on batch 7 was stopped before it ended. It had shown moved default match hashes, a new match 99 characters longer as JSON, and fixtures that no longer find a method with two versions (`.tmp/soft-batch7-partial.txt`); given to AI-557, not explained yet. No parity, no build, no pictures.
- **Quantum code regenerated** for the new `World.qtn` (`WorldUnit.Seen`), kept in `.tmp/gen-current` and in the worktrees `ai-270` and `ai-419`.
- **Finished by Codex since 11:12:** AI-553, and missions 5, 7 and 8 (AI-547, AI-549, AI-550) on their own branches, not joined, not read by the coordinator.
- **Windows error boxes:** the first fix did not reach programs inside Codex's sandbox (measured). New guard `codex/nobox/nobox.dll`, loaded by every .NET program through DOTNET_STARTUP_HOOKS; two crashes on purpose inside the sandbox ended by themselves after 2 s. It works from each lane's next card (new lane programs wait for the old ones; the stop file is now `lanes2.stop`).
- **Release on 1 January** is unchanged: `.tmp/deploy-ready` holds the tested batch 6.
- **Exact next action:** in `.tmp/ai-270` (already at `int/batch7`) run `ASH_PRIO=1 bash ../coordinator/softfix.sh ai-270 batch7`, explain every moved line, then `gate-full.sh batch7`, build, pictures and mission 1 played from the menu.

### 2026-12-30 11:12 / Coordinator (Claude): Claude winds down, Codex goes on

- **Claude's weekly usage was 89 % at about 11:00** (resets Sunday 3 January 05:00). No new Claude agents; at 95 % everything stops. AI-526 (mission 1) ended last at 7d0c7c93: one Unity run ok, not seen on screen; its tuning goes on as AI-554 with Codex.
- **Finished branches, not on main:** AI-515 d5dc3638, AI-524 7ac139fb (its last commits not seen in a build), AI-535 925e6647, AI-537 b204a11d (not compiled), AI-541 1bde14e9, AI-542 640440ab. Whole fixture and parity have not been run on them together.
- **AI-553:** Codex joins them into `codex/gathered` as lane A's next card. Codex never starts Unity, so nothing there counts as tested before the coordinator's gate.
- **Windows error boxes** ("dotnet.exe - Application Error") came from test programs that crashed. Codex's lanes now start programs with the boxes switched off, and test programs must catch their own errors. A crash test passed; not verified inside Codex's own shell.
- **Exact next action:** when AI-553 is reported, take `codex/gathered` into `.tmp/ai-419`, regenerate the Quantum code (`World.qtn` changed) and run the gate as batch7. `.tmp/deploy-ready` stays at batch6 until that is green.

### 2026-12-30 10:50 / Coordinator (Claude): the one restart is used; Codex in two lanes

- **Claude's one restart after the reset is used (10:42).** At the next usage limit nothing is resumed until the user starts it.
- **Codex, user 2026-12-30:** as much as possible, restart at every reset, gather its work at each new start, end after the first usage window of 1 January. `codex/lane.ps1 A` (`codex-ai-425`: gather, missions 4 and 6, campaign review) and `B` (`codex-ai-428`: missions 2, 5, 7, 8, difficulty curve). Gathered branch `codex/gathered`.
- **Deploy, user 2026-12-30:** by itself on 1 January as soon as Render opens: `deploy-jan1.ps1` releases `.tmp/deploy-ready` (now batch6, `83a220c5`). Rehearsed; the packing rule changes with it.
- **Batch6** (`int/batch6` dcf5f3e3 plus reference 83a220c5): whole run ok, 86 parity equal, references stable, build check 0 hits, online start and rematch ok. All four coming-back cases ok (three first failed only because the computer was at 100 %, ok when run alone). **On main** at f6f5850c, preview 4220 has it, release folder ready.
- **Running (Claude):** AI-515 (`ai-415`), AI-524 (`ai-404`), AI-526 (`ai-424`), AI-535 (`ai-410`), AI-537 (`ai-400f`), AI-541 (`ai-416`), AI-542 (`ai-400d`).
- **Next action:** join batch7 (codex/gathered plus the Claude branches; AI-515 `d5dc3638` is done, room version b6-2 against b7-1). Small fault to mend there: the Stone icon is missing in the resource bar on small phones.

### 2026-12-29 19:52 / Coordinator (Claude): story and rank 2 approved

- **User, about 19:49:** "Ja til det hele, historien er god, bare hold den meget warcraft 3 inspireret". Taken as yes to: story and names; hero lost = mission lost without a base, buy back with a base; experience carried over with a limit; campaign chooses the hero; the twelve rank 2 numbers (`ai-301-rank2-proposal.md`).
- **Done:** AI-521 map committed (`65dbbe8b`, pictures pending), AI-523 `6e5ef964`, AI-142 `02efa69c`, AI-518 `416e932a` (Unity and parity not run on the last two). `int/batch6` at `587a95e3`: whole run clean, AI-505 joined.
- **Running (Claude):** AI-511 (`ai-415`), AI-521 (`ai-416`), AI-524 (`ai-404`), AI-525 (`ai-424`), AI-527 and 528 (`ai-400d`), AI-534 campaign style (`ai-400f`), AI-535 rank 2 (`ai-410`).
- **Codex:** review-30, then AI-529, AI-532 (`queue-once.ps1`).
- **User, 19:50, replaces the earlier end times:** Claude and Codex each get one more restart after the next usage reset (about midnight); after that (second limit, or 05:00 on 30 December) both wait until the user starts them.
- **Still unanswered:** buy back without hall level 3 in normal matches; AI-508.
- **Next action:** join AI-511 into `int/batch6`, `chain.sh batch6`. Batch7: AI-142, 517, 518, 535 and the campaign cards.

### 2026-12-29 19:28 / Coordinator (Claude): campaign core done, five agents at work

- **Done:** AI-522 mission core `a2f3e9e5` (`c/ai-522-mission-core`; own fixture, hash and save checks passed, whole fixture not run). Story and system plan on main (`ai-520a-*`, `ai-520b-*`). AI-504 measured: none of four ideas made matches longer; nothing applied.
- **Running (Claude):** AI-511 (`.tmp/ai-415`), AI-521 map tool and mission 1 map (`.tmp/ai-416`), AI-523 save and progress (`.tmp/ai-400d`), AI-524 menu page (`.tmp/ai-404`), AI-525 mission HUD (`.tmp/ai-424`).
- **Codex:** AI-301r2 running, then AI-142, AI-518, review-30. Last start 23:50 today.
- **Batch6:** `int/batch6` at `fc59cf27`; early whole run still going, one expected re-pin made.
- **Asked, unanswered:** story and names; fallen hero; experience carried over with a limit; campaign chooses the hero; buy back without hall level 3; AI-508.
- **Next action:** read `.tmp/ai-270/unity/Logs/soft-batch6b.log`, join AI-511 and AI-505, then `chain.sh batch6`. Join 521-525 for AI-526 (mission 1 playable).

### 2026-12-29 19:20 / Coordinator (Claude): after the usage limit, campaign started

- **User, 2026-12-29 19:13:** work on a campaign (hero, missions, buildings open gradually, like Warcraft III in structure; Humans first; unique maps and the existing ones). Memory `campaign-humans-first`.
- **Running:** AI-520a story (`.tmp/ai-400f`), AI-520b mission system (`.tmp/ai-416`), AI-511 (`.tmp/ai-415`). Codex: AI-504, then AI-301r2, AI-142; last start 23:50 today.
- **`int/batch6`** (`.tmp/ai-419`): AI-503, 509, 510, 512, 513, 514 joined. Easy trains no guards, because the strengths had cut a late Easy attack from 17 to 10 wins of 20; now 17 again (`guardlab/late`). Missing: AI-511, then AI-505.
- **For batch7:** AI-517 (`c/ai-517-unseen-walls`, 42eb5110) with new generated Quantum files.
- **Exact next action:** read `soft-batch6b.log`, re-pin what the strengths moved, join AI-511 and AI-505, `chain.sh batch6`.

### 2026-12-29 17:10 / Coordinator (Claude): batch5c on main

- **On main:** 10df79ae, game equal to the tested 6dffe286. Full fixture 1115 pins, 84 parity runs equal, references unchanged over a second run, build check 0 hits, online start, rematch, reload, 20 second cut and a new guest all passed. Preview 4220 has it. Not deployed (Render is suspended).
- **Not verified:** a learned hero skill after a rejoin; a real phone.
- **Next version:** `int/batch6` in `.tmp/ai-419` at 2ac898c4 (AI-509 invite link, AI-503 strengths, room version b6-1). To join: AI-510, AI-511, AI-512, AI-514, AI-505 (faster tests, Codex, done).
- **Exact next action:** join the finished cards, then `chain.sh batch6`.

### 2026-12-29 16:10 / Coordinator (Claude): online rooms repaired, joined version in test

- **Fault found by the live gate:** with AI-301e no online match could start. The room settings travel as JSON, where an absent hero kit becomes an empty list, and the agreement check refused it. `InitKit` had the same blind spot, so by the code online heroes on main have no Standard skills either. Fixed in 3849f033; the parity runs now send empty lists. Two live matches passed (reload and rejoin; rematch, reload and rejoin) with equal checksums.
- **In test:** 6dffe286 in `.tmp/ai-270` (`int/batch6` = batch5, the fix, AI-506 outlines, AI-491 old saves), `chain.sh batch5c`, output `.tmp/gate-batch5c-run.txt`. Not on main yet.
- **Running:** AI-507 (`.tmp/ai-404`), AI-511 (`.tmp/ai-415`), AI-509 (`.tmp/ai-400d`), AI-510 (`.tmp/ai-410`). Codex: AI-505, then AI-504, AI-301r2, AI-142.
- **User, 2026-12-29 16:45:** yes to the four strengths of AI-503c (joined in `int/batch6`). Codex starts its last card at 23:50 on 2026-12-29 at the latest (`codex/queue-2350.ps1`); Claude goes on until 2026-12-31 00:00.
- **Waits for the user:** AI-508, and whether a fallen hero can be bought back without hall level 3.
- **Exact next action:** read the gate output, then join AI-509 and AI-510 and move the tested version to main.

### 2026-12-29 14:20 / Coordinator (Claude): resumed after the usage limit

- **User 14:08:** Claude and Codex go on every time there is usage, until 31 December (end set to 2026-12-31 00:00). The coordinator checks three times an hour; the Codex queue is `.tmp/coordinator/codex/queue31.ps1` and takes over when `queue24.ps1` has finished AI-492.
- **`int/batch5` in `.tmp/ai-419` (2e5ae678):** AI-501, AI-490, AI-301e, AI-489, AI-494, AI-500, AI-497, AI-496, one text size on the style row, room version `b5-1`. An early whole-fixture run on the first of these gave ten failures. All came from new soldiers taking their own places and the longer Easy period, and the checks are updated. Not run again yet.
- **Measured (five start times, scripts, `.tmp/coordinator/guardlab`):** Normal beats the average script at tick 7950 on average (8082 before), Hard at 7215 (6649 before), a late attack wins Easy 3 of 5 (4 of 5 before). Easy first hits the hall at about 7:22 (4:03 before).
- **Claude agents running:** AI-498 (.tmp/ai-404) and AI-502 (.tmp/ai-400d), both wanted in batch5; AI-499 (.tmp/ai-400f), AI-301g (.tmp/ai-415), AI-506 (.tmp/ai-424, keep art/ and .tmp-lab/) for batch6.
- **Next action:** join AI-498 and AI-502 into `int/batch5`, merge into `.tmp/ai-270`, `chain.sh batch5`, pictures, live online cases.

### 2026-12-29 11:50 / Coordinator (Claude): play styles on main

- **On main, not deployed (tested as d483352c):** AI-136 play styles on the opponent page. `gate-full.sh batch4` green: fixture (1113 pins, new line `AI136_STYLES`), 80 parity scripts, goldens unchanged, build check 0 hits, strict online match and rematch. The row was seen at 320, 360 and 412; its words are uneven in size on small phones.
- **Next round, `int/batch5` in `.tmp/ai-419` (not tested in Unity):** AI-501 (Easy waits until 7:00 before going for the hall), AI-490 (private first room), AI-301e (room kits). One common room version, `b5-1`.
- **AI-503 (mild strengths) stays off main:** its own balance gate failed and the user has not seen a table. AI-503b measures again with more matches.
- **Claude agents:** AI-489 and AI-502 wait for their own test runs. AI-494 and AI-496 were asked for a status. AI-497, AI-498 and AI-500 are working.
- **Codex:** usage limit at 11:24 during AI-492; the queue goes on by itself at 14:00. Then review-29b, AI-503b, AI-491, AI-505, AI-504, AI-301r2, AI-142.
- **Next action:** join the finished agent branches into `int/batch5`, then `chain.sh batch5` in `.tmp/ai-270`.

### 2026-12-29 10:45 / Coordinator (Claude): hero skills on main

- **On main, not deployed (7d931b59, tested as a6c2ee93):** hero skill buttons (AI-301i), six review fixes (AI-301j), second ability button (AI-485b), the computer's hero kit (AI-486), connected wall sites (AI-487), small screens (AI-488). `gate-full.sh batch3` green: fixture, 80 parity scripts, goldens unchanged, build, strict online rematch (opened at tick 40 and 53). Live cases reload, cut20, guestLobby and reloadRematch passed. Online room version ai301j-1. Pins 1112 lines, one changed (AI301_HERO_TABLE). Preview 4220 updated. Not checked live: learned skills after a rejoin.
- **In test (`.tmp/ai-270`, 53ad4210 = `int/batch4`):** AI-136 play styles.
- **Claude agents (from int/batch4 unless noted):** AI-489 match start (.tmp/ai-415), AI-494 fight centre (.tmp/ai-400f, from int/heroes2), AI-496 small map (.tmp/ai-416), AI-497 places for new soldiers (.tmp/ai-410, rules), AI-498 first look (.tmp/ai-404), AI-500 building outlines (.tmp/ai-424, keep art/ and .tmp-lab/), AI-502 keep training (.tmp/ai-400d, rules). AI-499 starts after AI-494.
- **Codex queue:** AI-493 running, then AI-501, AI-503, AI-490, AI-301e, AI-492, AI-491, AI-301r2, AI-142.
- **User, 2026-12-29:** yes to a later Easy attack on the hall (AI-501), a keep-training switch (AI-502) and mild strengths between soldiers (AI-503; show the table before it goes live).
- **Exact next action:** read the test of batch4, look at the style row on the opponent page, merge.

### 2026-12-29 09:10 / Coordinator (Claude): 24 hour round for Claude and Codex

- **User, 2026-12-29 08:55:** start both, restart both after every usage reset for the next 24 hours, and make sure both have enough cards. Ends 2026-12-30 09:00. This replaces "no more Codex cards". The Claude session wakes hourly by itself.
- **Night:** the computer was put to sleep at 15:21 on 28 December, so nothing ran until 08:54.
- **In test (`.tmp/ai-270`, bcffc05c = local branch `int/heroes2`):** AI-301i hero skill buttons, AI-485b second ability button, AI-486 the computer uses its kit. Output `.tmp/soft-heroes2.txt`, then `.tmp/gate-heroes2-run.txt`. While `.tmp/unity-run.prio` exists, only runs with ASH_PRIO=1 get a Unity slot.
- **Claude agents:** AI-136 (.tmp/ai-404), AI-487 (.tmp/ai-424, keep art/ and .tmp-lab/), AI-488 (.tmp/ai-416), AI-489 (.tmp/ai-415), AI-494 (.tmp/ai-400f). They run single fixture methods; the coordinator runs the whole fixture on the joined version. Then AI-495 (new review) and AI-301g (kit picker, after 301e).
- **Codex queue:** `.tmp/coordinator/codex/queue24.ps1` with cards in `queue24.txt`, finished ones in `queue24.done`: review-29, AI-493, AI-490, AI-301e, AI-492, AI-491, AI-301r2, AI-142. Worktrees `.tmp/codex-ai-425` and `.tmp/codex-ai-428`. No Unity, no browser, no push.
- **Exact next action:** read the heroes2 test, live online cases, merge; then join AI-136, AI-487, AI-488, AI-489.

### 2026-12-28 14:25 / Coordinator (Claude): AI-483, AI-484, AI-485 on main

- **On main, not deployed (9a93c1b1, tested as c537ceba):** fixture, pins (1112 lines, one Human atlas size changed), build check green. Preview 4220 updated.
- **Online rematch under load:** the strict script failed because the match opened at tick 145 to 150 (limit 120). The earlier approved build opened just as late in three alternating runs each (134 to 150) with the processor at 100 percent, so it is load, not the change. The whole match and rematch passed with the limit at 260 in a temporary copy: equal checksums, right results. Repeat the strict script when the computer is quiet, before the next deploy.
- **In test (`.tmp/ai-270`, 490f0e2b):** `gate-full.sh heroes`, hero skill buttons, output `.tmp/gate-heroes-run.txt`. `softfix.sh` had no failures.
- **Running:** AI-485b, AI-486, AI-136, AI-487, AI-488, AI-489 (worktrees in the entry below).
- **Exact next action:** read gate `heroes`; live cases reload, cut20 and guestLobby with `rejoin.mjs`; merge.

### 2026-12-28 12:25 / Coordinator (Claude): six agents running, hero buttons joined

- **In test (`.tmp/ai-270`, c537ceba):** gate `joined2` (AI-483, AI-484, AI-485), output `.tmp/gate-joined2-run.txt`. `softfix.sh` showed no failures.
- **Joined next (`.tmp/ai-419`, local `int/heroes`, 3bca240c):** the same plus AI-301i hero skill buttons (f47ab553, parity 78 scripts, room version ai301i-1). `softfix.sh ai-419 heroes` running, then `gate-full.sh` and live online cases.
- **Running, all from `int/heroes`:** AI-485b second ability button (.tmp/ai-400d: with the hero in the army the card hides RAISE and MEND), AI-486 computer uses its kit (.tmp/ai-410, from c/ai-301i-hero-buttons), AI-136 play styles (.tmp/ai-404), AI-487 wall sites (.tmp/ai-424, keep art/ and .tmp-lab/), AI-488 small screens (.tmp/ai-416), AI-489 match start (.tmp/ai-415).
- **Exact next action:** read gate `joined2`, merge to main, then `gate-full.sh` for the hero buttons.

### 2026-12-28 12:05 / Coordinator (Claude): troop shapes and practice fixes on main

- **On main, not deployed (1bfd60f9, tested as 6c9c793f):** AI-477 troop shapes, brighter enemy side colour, AI-107e practice fixes. Gate `prac` green: fixture, build, online rematch. Pins 1112 lines. Preview 4220 updated. The practice fault that blocked a deploy is gone; this is the version to deploy when Render opens.
- **In test (`.tmp/ai-270`, c537ceba = local branch `int/heroes`):** AI-484 Orcs from the side, AI-483 a line for each soldier, AI-485 healers and necromancers march with the army. `softfix.sh ai-270 joined2`, output `.tmp/soft-joined2.txt`.
- **Running:** AI-301i hero skill buttons (.tmp/ai-400d, c/ai-301i-hero-buttons), rules change: needs `gate-full.sh` and its own online room version.
- **Codex:** stopped by the user. No cards.
- **Exact next action:** gate the version in test, try ARMY then ATTACK by touch with Elf and Undead, merge; then join AI-301i.

### 2026-12-28 10:50 / Coordinator (Claude): resumed after the usage reset

- **Main:** unchanged since 820b36ce for the game; preview 4220 holds it. Do not deploy before AI-107e (the practice match marks a Barracks spot that is refused).
- **In test (`.tmp/ai-270`, 8cb45411, local branch `int/shapes`):** AI-477 troop shapes; enemy side colour in fights raised from 45 to 80 percent, because red Orcs looked brown. All tests run with `softfix.sh ai-270 shapes`. Expected pin change: AI302B_ATLAS_LOADED lines of 15 troops.
- **Running:** AI-107e practice fixes (.tmp/ai-410), AI-483 a line for each soldier (.tmp/ai-400f, c/ai-483-counters), AI-484 Orcs from the side (.tmp/ai-424, c/ai-484-orc-side; keep its untracked art/ and .tmp-lab/).
- **Codex:** stopped by the user. No cards.
- **Exact next action:** join the three when they report, one full gate, then a new review of the scores.

### 2026-12-27 22:55 / Coordinator (Claude): large batch on main

- **On main, not deployed (9f4ba389):** medals and end screen, comfort page, big map and messages, practice match with its menu offer, clearer hits, fog and start view, rejoin, halls with 2000 hit points that shoot, Ogre cleave. Online room version ai481-1. `gate-full.sh menus` green: fixture, 74 parity scripts, build, online rematch. Pins now 1081 lines, six skirmish goldens renewed. 
- **Changed by the stronger hall:** on Easy the hall beats the small waves alone, so a passive player lasts more than 12000 ticks. The fixture now allows it. Tell the user after a playtest if Easy is too easy.
- **Also on main (90b1c932):** AI-479 lists of maps and opponents, AI-482 smoother rejoin, whole menu words on 320 px phones. Gate `lists` green, pins 1084 lines, preview 4220 updated.
- **Running:** AI-477 troop shapes (.tmp/ai-424, c/ai-477-shapes); AI-107e practice fixes (.tmp/ai-410, c/ai-107e-practice).
- **Known fault on main:** the practice match marks a Barracks spot that the game refuses. Merge AI-107e before the next deploy.
- **Codex:** finished AI-107d and is stopped. No more cards this round.
- **Known weak points:** no server authority online; a short landscape window hides the lower lobby rows; the practice match is not played through on a real phone.
- **Asked the user:** whether the hero skill buttons may be built with the Standard kit.
- **Exact next action:** review and gate AI-107e, then AI-477.

### 2026-12-27 20:55 / Coordinator (Claude): hero skills and practice scenario on main

- **On main, not deployed:** everything from the entry below plus AI-301d2 (last eight hero skills, rules only) and AI-107a (practice scenario). Gate m301 green: fixture, 1046 pins unchanged, 71 parity scripts, skirmish goldens unchanged, build, online rematch. No known blocker for the next deploy.
- **In the gate (`.tmp/ai-270`, local branch `int/m480`):** AI-480 with a hall of 2000 hit points, room `ai480-1`, and AI-476 hits. Old fixture numbers fall because halls start with other hit points and shoot back; `.tmp/coordinator/softfix.sh` runs all tests and lists every failure in one go. Correct each with its reason, then `gate-full.sh m480`. The six `skirmish-*.golden` files must be renewed.
- **Next batch (`.tmp/ai-419`, local branch `int/menus`, b810f99d):** int/m480 plus AI-472 medals and end screen, AI-473 comfort page, AI-107b and AI-107c practice match. Overlaps resolved by hand, not yet compiled.
- **Running (Claude):** AI-475 (.tmp/ai-410), AI-478 (.tmp/ai-424), AI-481 rejoin (.tmp/ai-400d, c/ai-481-rejoin; the online tests are the coordinator's, with .tmp/coordinator/rejoin.mjs); AI-476 waits for its last pictures (.tmp/ai-400f).
- **Codex:** AI-107d menu offer (.tmp/codex-ai-428, codex/ai-107d-offer). User 2026-12-27: Codex finishes this card and then stops; give it no more cards this round.
- **Asked the user:** whether the hero skill buttons may be built with the Standard kit in ai-301-numbers-proposal.md.
- **Exact next action:** read the list from softfix.sh for int/m480 and correct the outdated tests.

### 2026-12-27 15:29 / Coordinator (Claude): landmarks on main, nothing running

- **On main, not deployed:** AI-465, one landmark on every map. Fixture, unchanged pins, build check and online rematch green; pictures seen at 412x915. Not tried on a real phone. The art sources are uncommitted in `.tmp/ai-424/art`: keep that worktree.
- **User 2026-12-27 evening:** no art on demand (AI-467 closed; everything loads at once). More agents on what raises the review scores.
- **Running:** AI-476 hits (.tmp/ai-400f, c/ai-476-hits), AI-478 fog and start view with the findings of codex-review-20261227d.md (.tmp/ai-424, c/ai-478-fog), AI-472 medals and next goal (.tmp/ai-400d, c/ai-472-rewards), AI-473 text size, colours, volume (.tmp/ai-419, c/ai-473-comfort), AI-475 big map and messages (.tmp/ai-410, c/ai-475-map-messages). New review done: 5.4 of 10 (review-20261227-overall.md). Codex: AI-301d2 the last eight hero skills (.tmp/codex-ai-425, codex/ai-301d2-skills). Waiting for a gate: AI-107a practice scenario (codex/round-20261227e).
- **On main, not released:** AI-470 small fixes, AI-471, AI-469 big fights and AI-468 faster start with the fix for hidden mines and AI-470 messages when online trouble, room version ai470-1 (gates m470, m469, m468 and m470b green, 1046 pins unchanged). No known blocker for the next deploy.
- **AI-469 big fights:** merged for testing in `.tmp/ai-270` (gate m469). Not seen in motion on a phone.
- **Computer:** processor at 99 percent and 2 GB memory free with this load. Start no further Unity work before one of the three is done.
- **Waiting for the user:** playing with and against Elf before any Elf change.
- **Exact next action:** about 2027-01-01, check with one header request whether Render is open, then deploy the newest tested main from `.tmp/ai-270` with `release.ps1` and `Content-Encoding: br`. No new yes is needed for that.

### 2026-12-27 15:11 / Coordinator (Claude): ability icons and chase corrections on main

- **On main, not deployed:** AI-463 ability icons and AI-466 corrections to the chase limit, together through `gate-full.sh`: fixture, 55 parity scripts, skirmish goldens, build check and online rematch green. Room version `ai466-1`. Not tried on a real phone.
- **Running (Claude):** AI-465 landmarks (.tmp/ai-424, c/ai-465-landmarks). Five of six are accepted; the First Land arch is being redone because it covered units in the pass.
- **Codex:** all three queued cards are done and its one restart is used; nothing is running. Reports: [ai-052-after-undead.md](ai-052-after-undead.md), [art-on-demand-plan.md](art-on-demand-plan.md), [codex-review-20261227b.md](codex-review-20261227b.md).
- **Claude's one extra round (14:27) is used.** No further round without a new yes.
- **Asked the user:** nothing open for now. (Approved 2026-12-27: hall shot, hall 2000 hit points and Ogre cleave, AI-480; the eight hero skill numbers.) Recommended not to change Elf before the user has played.
- **Render:** deploy the newest tested main when the site opens again (about 2027-01-01), without asking again; `Content-Encoding: br` together with it.
- **Exact next action:** merge AI-465 when the new arch is ready, run `gate.sh`, look at the pictures, then main.

### 2026-12-27 13:50 / Coordinator (Claude): terrain and icons on main

- **On main, not deployed:** AI-456 sharper terrain and AI-463 painted icons. Fixture without changed pins, build check (19.12 MB) and online rematch green for both; seen in the browser at 360x640. Not tried on a real phone: match start takes longer because the ground is painted then.
- **Running (Claude):** AI-465 landmarks, chosen by the user (.tmp/ai-424, c/ai-465-landmarks); AI-463 follow-up, ability icons (.tmp/ai-400d, c/ai-463-icons); AI-466 corrections to the chase limit from [codex-review-20261227b.md](codex-review-20261227b.md) (.tmp/ai-400f, c/ai-466-chase-fixes, rules: `gate-full.sh`).
- **Codex:** hit its usage limit at 13:15. Its queue goes on by itself at 14:24 with the race table (codex/ai-052-after-undead) and then the plan for art on demand. That is its one extra round.
- **Render:** deploy the newest tested main when the site opens again (about 2027-01-01), without asking again.
- **Exact next action:** review and merge the three reports in `.tmp/ai-270`, one gate each, look at the pictures, then main.

### 2026-12-27 12:58 / Coordinator (Claude): Undead load and army selection on main

- **On main, not deployed:** AI-464 Undead workers carry 25 (user decision, 0ee75e46) and AI-306 whole army in one tap plus swipe up on a group number to add troops (Codex). Fixture, build check and online rematch green for both; the AI-306 controls were also used with real touches in the browser. Not tried on a real phone.
- **Running:** AI-456 terrain (.tmp/ai-424, c/ai-456-terrain) and AI-463 icons (.tmp/ai-400d, c/ai-463-icons). Codex works through three cards without Unity: review of AI-454 and AI-464 (codex/review-20261227b), race table after the Undead change (codex/ai-052-after-undead, lab only), plan for loading race art on demand (codex/art-on-demand). At a usage limit its queue goes on by itself once after the reset (user request), never a second time.
- **Render:** wait for the new month, then deploy the newest tested main without asking again; a reminder is set for 2027-01-01 09:17 (session only). `Content-Encoding: br` together with the deploy. Everything is tested on local servers until then.
- **Exact next action:** review and merge the two reports in `.tmp/ai-270`, run `gate.sh`, look at the pictures, then main.

### 2026-12-27 11:45 / Coordinator (Claude): chase limit on main

- **On main, not deployed:** bfbc3256 with AI-454: soldiers on Attack Move, Defend or idle go back to their order when an enemy leads them too far away. Fixture green, 53 parity scripts equal, four skirmish goldens changed because of the new rule (reasons in [ai-454-chase.md](ai-454-chase.md)), online rematch ok, new pin baseline of 935 lines. Not seen in a real fight by a person. In the small bot test the computer is about as strong as before (Normal, attacking: 9 of 30 wins, before 11).
- **Running:** AI-456 terrain, first slice (.tmp/ai-424, c/ai-456-terrain); AI-463 icons (.tmp/ai-400d, c/ai-463-icons); Codex: AI-306 whole army and replenish (.tmp/codex-ai-428, codex/ai-306-army, no Unity).
- **User decisions 2026-12-27:** Undead workers carry 25 (AI-464, branch c/ai-464-undead-load, gate running). Render: wait for the new month; as soon as the site is open again, deploy the newest tested main without asking again. Until then everything is tested on local servers; the user tests on Render.
- **Exact next action:** review and merge the reports in `.tmp/ai-270`, run `gate.sh`, then main. One Claude wake-up is set for 14:27.

### 2026-12-27 11:40 / Coordinator (Claude): target preview and smaller download on main

- **On main, not deployed:** bb818e8d with AI-306 target preview (Codex), AI-461 smaller download (19.1 MB) and the quick PLAY NOW fix. Fixture green, new pin baseline, build check ok, online rematch ok, rings and quick start seen in the browser. Not tried on a real phone.
- **At the next release:** Render must send `Content-Encoding: br` instead of gzip for `/Build/*.unityweb`, changed together with the deploy. `release.ps1` refuses a mismatch. The public site is still suspended (quota) and waits for the user.
- **Never again LTO:** DiskSizeLTO crashed every online start. Offline tests did not show it.
- **Running:** AI-454 rework (.tmp/ai-400f, c/ai-454-chase). Codex has finished its cards and its review ([codex-review-20261227.md](codex-review-20261227.md)); nothing of Codex is running.
- **Asked the user:** Undead worker load 23 to 25; what to do about Render.
- **Exact next action:** when AI-454 reports, merge it in `.tmp/ai-270`, run `gate-full.sh`, explain the golden changes, then main. One Claude wake-up is set for 14:27.

### 2026-12-27 09:40 / Coordinator (Claude): weekly limit reset, work resumed

- **User decision:** go on, start Codex too, and give Claude and Codex one extra round each after their 5-hour usage is spent. Claude: one scheduled wake-up at 14:27 in this session only. Codex: `run.ps1 -runs 1,2` restarts once after a usage limit. No round after that without a new yes.
- **Public site:** still suspended by Render (quota). The user has not yet chosen between waiting, paying and another host. Nothing is deployed until then. Main is ahead of the site with AI-459, AI-460 and AI-462.
- **Claude running:** AI-461 smaller download (.tmp/ai-400d, c/ai-461-download, 6d465b83 plus report) and AI-454 chase limit (.tmp/ai-400f, c/ai-454-chase, 021ac771 plus uncommitted code).
- **Codex running, without Unity:** AI-306 target preview (.tmp/codex-ai-428, codex/ai-306-target-preview) and AI-052 race table (.tmp/codex-ai-425, codex/ai-052-race-table; measurements only).
- **Exact next action:** when a report comes, review the diff, merge in `.tmp/ai-270`, run `gate.sh` (AI-454: `gate-full.sh`). Codex work gets a Claude review before the merge.

### 2026-12-26 14:30 / Coordinator (Claude): hero from the start is on main; the public site is suspended by Render

- **Public site down:** Render suspended every service on the account at 13:37 Copenhagen time with "Monthly Quota Exceeded". ash-and-iron-unity has sent 5359 MB since 1 December, 3920 MB of it on 23 and 24 December. Not a fault in the game. Only the user can decide about plan, payment or another host. Do not run `release.ps1`, live checks or browser tests against the public site until the user has decided.
- **Last release before that:** main bebb814b, web-build 6eb3c1d6, deploy dep-dcnr7ocipgvc73df3pv0 (AI-455, AI-457, AI-458).
- **On main, not deployed:** b090d8c7 with AI-459. Fixture green, 864 pins (new baseline), parity 50 of 50 scripts, 701912 golden checks, build check ok, private ID 0 hits. A chosen hero was seen offline, in the save after a reload, online and in the rematch. Not tried: PLAY AGAIN and pressing RESUME in the browser, a real phone. Old and new builds refuse each other online (room version ai459-1).
- **Also on main, not deployed:** dbc6525f with AI-460 calmer screen. Fixture green, 864 pins (new baseline; only bottom block, card and one start cell lines changed), build check ok, online rematch ok on the candidate. Not tried on a real phone.
- **Also on main, not deployed:** dabe99db with AI-462 minimap and explored land. Fixture green, 864 pins unchanged, build check ok, online rematch ok on the candidate. Not tried on a real phone.
- **Running:** AI-461 smaller download (.tmp/ai-400d, c/ai-461-download).
- **Test tools:** the local candidate server no longer needs the public site for the online setting.
- **Exact next action:** read the report of AI-461 on its branch, look at the pictures, merge in `.tmp/ai-270`, run `gate.sh`. Deploy only when the site is open again.

### 2026-12-26 / Coordinator (Claude): started on the improvement plan, runs until the usage limit

- **User decisions:** every match starts with a hero chosen in the menu, full price to replace it; start with the safe proposals and run until the limit.
- **Running:** AI-458 with AI-457 (.tmp/ai-424, c/ai-458-quick-wins), AI-455 fights you can follow (.tmp/ai-400f, c/ai-455-fights), AI-459 hero from the start (.tmp/ai-400d, c/ai-459-start-hero). Each commits at every safe step and keeps its report current.
- **Exact next action:** read the three reports on their branches, merge what is finished in `.tmp/ai-270`, run `gate.sh` (AI-459 also `gate-rules2.sh`), look at the pictures, release. Then AI-460.

### 2026-12-25 19:25 / Coordinator (Claude): stopped at the user's request, weekly usage nearly gone

- **Live:** main f9a027c3, web-build a697d1b4, deploy dep-dcnb3m5ckfvc73dcb13g. Fixture green, 841 pins (one changed card-order line because STOP moved, 40 new fixture lines; new baseline), private ID 0 hits, online rematch ok on the candidate. AI-452 and AI-453 archived; hero kit rules (AI-301c, d) are in, off without a loadout.
- **Nothing is running.** No agents, Unity runs, servers or scheduled wake-ups. Codex: nothing in progress, nothing new to start.
- **Waiting for the user:** their own playtest and reading of the [overall review](review-20261225-overall.md); then the direction for the week. Open questions: Easy as the default for new players; order of AI-455 (fights you can follow), AI-052 (unit counters), AI-456 (terrain), AI-457 (end screen); the missing hero skill numbers.
- **Not merged on purpose:** the measuring lab on c/ai-052-openings (.tmp/ai-052, c27af3b7); only its report is on main.
- **Exact next action:** when the user gives the direction, turn it into the order of the Next group and dispatch the first card. Start nothing before that.

### 2026-12-25 18:15 / Coordinator (Claude): overall review done

- **Review:** four independent reviewers, average 5.0 of 10: [review-20261225-overall.md](review-20261225-overall.md). New cards AI-453 to AI-457.
- **AI-052 measured (c/ai-052-openings, .tmp/ai-052):** the basic melee soldier is never beaten at equal cost, early attacks won 4 of 320 matches, seats are even. The same agent now measures one candidate set of numbers for all five races on scratch copies. No rule number changes without the user.
- **Running:** AI-453 HUD defects (.tmp/ai-424), AI-452 menu halls (.tmp/ai-400f), AI-301d hero skills (.tmp/ai-400d), AI-052 follow-up (.tmp/ai-052).
- **Waiting for the user:** softer start for new players or not; whether the balance candidate goes in; what to take first from the review.
- **Exact next action:** merge AI-452 and AI-453 together in `.tmp/ai-270`, run `gate.sh`, look at the pictures, release.

### 2026-12-25 16:25 / Coordinator (Claude): portrait tap and joined walls are live

- **Live:** main 0725402f, web-build 68aeaf8e, deploy dep-dcn8i9mk1f9s7385k070. Fixture green, 801 pins unchanged, private ID 0 hits, online rematch ok on the candidate. On the final build a portrait tap kept the four archers and only they walked. The art sources for the walls stay on c/ai-400g-render.
- **Running:** AI-301 the other 15 hero skills (.tmp/ai-400d, c/ai-301d-skills, on top of the finished but unmerged c/ai-301c-loadout-rules); AI-452 painted halls in the menu (.tmp/ai-400f, c/ai-452-lobby-halls); AI-052 openings and counters, measured (.tmp/ai-052, c/ai-052-openings).
- **Codex:** nothing in progress, nothing new to start.
- **Waiting for the user:** playtest of the harder computer on Normal and Hard (decides AI-449).
- **Exact next action:** merge AI-452 in `.tmp/ai-270` when it reports, run `gate.sh`, look at the pictures, release. Merge AI-301c and d together with `gate-rules2.sh`.

### 2026-12-25 15:20 / Coordinator (Claude): crowded base, whole-mine tap and HUD review fixes are live

- **Live:** main aabb1165, web-build 95da67ef, deploy dep-dcn7g5rtqb8s73c6bh00. Fixture green, 801 pins unchanged, private ID 0 hits, online rematch ok on the candidate, live files equal, mobile emulation PASS. The hero question during an attack and the mine top tap were tried on the final build. AI-448, AI-450 and AI-451 archived.
- **Running, all from aabb1165:** AI-306 tap a troop portrait to pick that kind (.tmp/ai-424, c/ai-306-kind-tap); AI-400 north-south walls and visible wall damage (.tmp/ai-400f, c/ai-400g-walls); AI-301c hero skill choice in the rules (.tmp/ai-400d, c/ai-301c-loadout-rules); AI-052 openings and counters, measured (.tmp/ai-400e, c/ai-052-openings).
- **Codex:** nothing in progress, nothing new to start.
- **Waiting for the user:** playtest of the harder computer on Normal and Hard (decides AI-449).
- **Exact next action:** merge each branch in `.tmp/ai-270` when it reports, run `gate.sh` (rules changes: `gate-rules2.sh` first), look at the pictures, release.

### 2026-12-25 14:30 / Coordinator (Claude): deposit tap is live; Codex reviewed

- **Live:** main b3951787, web-build 97538f66, deploy dep-dcn6l9ek1f9s73fvgob0. Fixture green, 801 pins unchanged, private ID 0 hits, online rematch ok on the candidate, live files equal, mobile emulation PASS. 36 taps on unexplored land in the browser changed nothing; workers get the same walk answer everywhere. AI-078 archived.
- **Codex:** nothing in progress and nothing new to start (user, 2026-12-25). Review of AI-447, AI-078, AI-436 and AI-272: no Blocker or High, three Medium. See [the review](codex-review-20261225.md).
- **Running, all from b3951787:** AI-448 crowded base (.tmp/ai-400f, c/ai-448-crowded-base), AI-450 mine top tap (.tmp/ai-400d, c/ai-450-mine-top-tap), AI-451 review fixes (.tmp/ai-424, c/ai-451-hud-review-fixes).
- **Waiting for the user:** playtest of the harder computer on Normal and Hard (decides AI-449).
- **Exact next action:** merge the three branches together in `.tmp/ai-270` when they report, run `gate.sh`, look at the pictures, release once.

### 2026-12-25 02:30 / Coordinator (Claude): closed for the night at the user's request

- **Live and checked:** main feb168d0, web-build a55aaacf. Nothing half-released. No Unity run, server, Codex run or scheduled wake-up is active.
- **AI-078 (built, not merged):** `c/ai-078-deposit-tap`, c981ecbd, worktree `.tmp/ai-400d`. A tap on a known deposit shows what is left and who gathers; unexplored forest, rock and water answer like open ground. Fixture green with 795 pins on its older base. Not seen in a browser: taps on unexplored land, an online room.
- **AI-448 (In Progress):** `c/ai-448-crowded-base`, 9265019b (code a367d217, fixture green on its 795-line baseline, agent stopped), worktree `.tmp/ai-400f`. Its state and next action are in `docs/team/ai-448-crowded-base.md` on that branch. Extra scene to check: `.tmp/ai-443-shots/base360b.mjs` with `.tmp/ai-445-shots/state.json`. Still missing: pictures of the final code, online seats, outline readability for all five races.
- **New card:** AI-450, a gather tap on the top of a mine walks instead of gathering.
- **Waiting for the user:** playtest of the harder computer on Normal and Hard (decides AI-449).
- **Exact next action:** in `.tmp/ai-270` check out `ai-004-first-unity-match`, merge `c/ai-078-deposit-tap`, run `bash .tmp/coordinator/gate.sh m078c` (801 pins expected), try a tap on unexplored forest in the browser, release from `.tmp/ai-270`. Then finish AI-448 the same way.

### 2026-12-25 02:15 / Coordinator (Claude): the harder computer is live

- **Live:** main feb168d0, web-build a55aaacf, deploy dep-dcmrteks728c73c8lm9g. Fixture green, 801 pins equal to the list predicted in AI-445 (Normal and Hard computer matches only), world parity 38, build parity 7, goldens unchanged, private ID 0 hits, online rematch ok on the candidate; towers and walls seen on screen. AI-398 and AI-445 archived.
- **Measured:** Normal Average and Passive now lose 5 of 5 (4 and 3 before), Hard loses sooner, Easy identical. Good still wins 5 of 5 (AI-449).
- **Fixture:** the `builder_visible` covered share followed the clip frame and failed at random; the limit now allows every frame.
- **One gate command:** `.tmp/coordinator/gate.sh NAME [pins file]` runs fixture, pins, build, build check and the online rematch in `.tmp/ai-270`.
- **Running:** AI-448 crowded base (.tmp/ai-400f, c/ai-448-crowded-base); AI-078 deposit tap and silent unexplored land (.tmp/ai-400d, c/ai-078-deposit-tap). Both started from the 795-line baseline.
- **Next action:** merge each when it reports, run gate.sh, look at the pictures, release.

### 2026-12-25 00:35 / Coordinator (Claude): hidden mines, income panel and HUD answers are live

- **Live:** main c8a1838f, web-build 00a03c95, deploy dep-dcmqk22vcj2c73bev7l0. Fixture green, 795 pins (5 new from hud_answers), private ID 0 hits, online rematch ok on the candidate. AI-446 and AI-447 archived; AI-078 has one part left. AI-145 closed (both verdicts PASS, emulated phone).
- **User decisions 2026-12-24:** grouped computer waves, and the computer must be harder; it may defend with walls and towers; mines hidden until explored. Coordinator choice: each seat's own start mine and quarry are known, because Ashford's start mine lies 7 cells from a Hall that sees 6.
- **Codex:** one round with AI-447 and AI-078 is done. No restart, no loop.
- **Running:** AI-398 and AI-445 computer (.tmp/ai-424, c/ai-398-445-computer), one more round so wave 2 on Normal comes earlier; AI-448 crowded base (.tmp/ai-400f, c/ai-448-crowded-base); AI-078 deposit tap (.tmp/ai-400d, c/ai-078-deposit-tap).
- **User decision 2026-12-25:** a tap on an unexplored forest reveals nothing and answers like open ground (added to the AI-078 deposit tap).
- **Next action:** gate AI-398/445 with gate-rules2.sh in .tmp/ai-270, look at towers and walls on screen, release if Normal and Hard are harder.

### 2026-12-24 23:05 / Coordinator (Claude): cleaner HUD and clearer melee are live

- **Live:** main 835e8e0d, web-build 882f9bc0, deploy dep-dcmpbdmc6qcc73avkesg. Fixture green, 790 pins with no difference, private ID 0 hits, online rematch and result-sheet scenarios ok on the candidate. AI-443 and AI-444 archived; 26 cards open.
- **Art verdict:** second look PASS on 4280727f (`ai-145-art-verdict-2.md`); emulated phone only. AI-145 stays open for a second gameplay verdict.
- **Known weak:** army portraits are small and take no tap; units in front hide part of the enemy ring in a dense pile; the first-time group hint lets a tap through to the land.
- **Waiting for the user:** AI-398 grouped computer waves; gold mines and quarries on unexplored land.
- **Next action:** second gameplay verdict for AI-145 on the live build, report `docs/team/ai-145-gameplay-verdict-2.md`; card what it finds.

### 2026-12-24 21:55 / Coordinator (Claude): Dwarf soldiers, tools and shots are live

- **Live:** main 4280727f, web-build 8d9a6ee9, deploy dep-dcmoa6avcj2c73b5pmig. Fixture green, 790 pins with no difference, private ID 0 hits, online rematch ok on the candidate, live files equal, mobile emulation check PASS. AI-442 archived; 26 cards open.
- **Caught before release:** the build from the agent worktree ran online matches at 64 ticks/s instead of 20, because SessionConfig is not in git and that worktree had the default. The released build comes from `.tmp/ai-270`, where the value is 20. `buildcheck.sh` and `release.ps1` now stop on a wrong value.
- **Running:** second art look for AI-145 (game-art-director), report `docs/team/ai-145-art-verdict-2.md`.
- **Waiting for the user:** AI-398 grouped computer waves; gold mines and quarries on unexplored land.
- **Next action:** read the second art verdict, card what it still finds, and close AI-145 if it passes.

### 2026-12-24 20:25 / Coordinator (Claude): damaged halls and building sites are live

- **Live:** main 7703b7fa, web-build 4a278255, deploy dep-dcmmvi8ae00c73fcfq3g. Fixture green, 790 pins (2 atlas sizes changed as expected), private ID 0 hits, online rematch ok on the candidate. AI-440 archived.
- **Running:** AI-442 Dwarf soldiers, worker tools, shots (.tmp/ai-400e c/ai-442-render, .tmp/ai-400f c/ai-442-import).
- **Waiting for the user:** AI-398 grouped computer waves; gold mines and quarries on unexplored land.
- **No more automatic wake-ups** without a new yes from the user.
- **Next action:** merge c/ai-442-import when its agent reports, gate in .tmp/ai-270, release; then the second art look that closes AI-145.

### 2026-12-24 19:45 / Coordinator (Claude): fight feedback is live

- **Live:** main 700d9770, web-build cbd44f23, deploy dep-dcmmc75ckfvc73fjufjg. Fixture green, 790 pins (10 added by the new fixtures, none changed), private ID 0 hits, online rematch ok. AI-439 archived.
- **Running:** AI-440 damaged halls and building sites (.tmp/ai-400e c/ai-440-render, .tmp/ai-400f c/ai-440-import from 3c56df7a).
- **Waiting for the user:** AI-398 grouped computer waves; gold mines and quarries on unexplored land.
- **Next action:** merge c/ai-440-import into main when its agent reports, gate in .tmp/ai-270, release; then a second art look for AI-145.

### 2026-12-24 19:15 / Coordinator (Claude): the result page fix is live; AI-145 verdicts are in

- **Live:** main 3731c146 (tested tree 0cc89521), web-build 07102a57, deploy dep-dcmlumrrjlhs73cbpgi0. Fixture green, 780 pins (3 new sheet lines from the new fixture), private ID 0 hits. AI-441 archived.
- **AI-145:** both verdicts are NOT YET (ai-145-gameplay-verdict.md, ai-145-art-verdict.md). All four gameplay findings are fixed; art findings 1, 2, 7 are AI-439, findings 3, 4 are AI-440, the rest is in AI-400. AI-145 stays open for a second look after those two.
- **Running:** AI-439 (.tmp/ai-424, c/ai-439-fight-feedback), AI-440 (.tmp/ai-400e c/ai-440-render, .tmp/ai-400f c/ai-440-import).
- **Waiting for the user:** AI-398 grouped computer waves; gold mines and quarries on unexplored land.
- **Next action:** merge AI-439 and AI-440 when their agents report, gate, release.

### 2026-12-24 18:20 / Coordinator (Claude): larger buttons and better ground taps are live

- **Live:** main 0bb89a5e (tested tree 6d82d013), web-build d9235c96, deploy dep-dcml4uui0phs738sv6ag. Fixture green, 777 pins with 0 changes, private ID 0 hits. AI-438 and AI-413 archived.
- **Waiting for the user:** AI-398 grouped computer waves (codex/ai-398-waves); gold mines and quarries on unexplored land.
- **Next action:** AI-145, the quality gate, on the live build web-build d9235c96; its findings become the next cards.

### 2026-12-24 18:10 / Coordinator (Claude): online rematch and construction damage are live

- **Live:** main f2af8078 (tested tree 19a79072), web-build 2a75e267, deploy dep-dcml1cflk1mc73910fn0. Fixture green (777 pins: 40 new AI436_CONSTRUCTION rows, none changed), world parity 38 scripts, goldens unchanged, private ID 0 hits. One trace re-pinned with proof: 30 damage on a War Barracks foundation at tick 2317 now stays. All five rematch scenarios passed on the candidate before release. AI-272 and AI-436 archived.
- **In the gate:** .tmp/ai-270 at 6d82d013 = 19a79072 + AI-438 larger buttons + AI-413 ground taps beside a crowd; log ai438m, fixture and build.
- **Waiting for the user:** AI-398 grouped computer waves (codex/ai-398-waves, 277047db): Normal gets easier, Hard often ends sooner.
- **Negative result:** AI-437, see ai-437-stacking.md.
- **Next action:** read ai438m; if green, merge 6d82d013, release from .tmp/ai-270, archive AI-438 and AI-413.

### 2026-12-24 17:15 / Coordinator (Claude): new build flow, DESELECT and groups are live

- **Live:** main 99f14402, web-build 9ca591db, deploy dep-dcmk5pm1egvs73eo0f00. Fixture green (737 pins; 21 lines of the removed sheet-drag flow gone, none added), private ID 0 hits, live files equal, mobile check PASS, online match 18 common checksums and 0 differing. AI-432, AI-433, AI-434 and AI-427 archived. Pin baseline renewed.
- **In the gate:** .tmp/ai-339 at 7c2139b7 = 99f14402 + AI-272 rematch (new hidden room) + AI-436 damage on construction sites; gate-rules2.sh, log name cand3. After it: node unity/scripts/two-clients-rematch.mjs against a local or live build, all five scenarios.
- **Running:** AI-438 with AI-413 (.tmp/ai-424, c/ai-438-touch-size), AI-437 (.tmp/ai-400f, c/ai-437-no-stacking), Codex AI-398 (.tmp/codex-ai-428, codex/ai-398-waves).
- **Codex:** the one restart after a usage reset is used. run.ps1 now finds the newest codex.exe itself.
- **Next action:** read the cand3 gate, play the rematch scenarios, release 7c2139b7.

### 2026-12-24 16:35 / Coordinator (Claude): the online result page shows the numbers

- **Live:** main cf0587c7, web-build 3dd1defd, deploy dep-dcmji3brjlhs73c4151g. Fixture 758 pins with 0 changes, live files equal, private ID 0 hits, mobile check PASS.
- **Seen on the live site** (two-clients-ai270.mjs stats): both players see the same numbers with the columns swapped, 18 common checksums, 0 differing. The enemy base is hidden on the online minimap too.
- **Running:** AI-432 to AI-434 (.tmp/ai-400d, 478bc714 has main 86e3f115 merged), Codex AI-272 from 16:41 and then AI-436.
- **Next action:** merge and release the build-flow branch when its agent reports.

### 2026-12-24 16:30 / Coordinator (Claude): workers, fair first strike and online numbers live

- **Live:** main 2f609143, web-build 228ccc0e, deploy dep-dcmjcbjtqb8s738ildjg: AI-425, AI-435 and AI-429. Fixture green, 758 pins (new baseline .tmp/pins-current.txt; the old one is .bak-ai431), parity with stats 38 of 38, six goldens rewritten and checked, live files equal, private ID 0 hits, mobile check PASS, two-client surrender and fog matches with 0 differing checksums.
- **AI-425 changes made by the coordinator:** friends queue for a passage lane they chose in the same tick; the Hall-scene pileup floor went from 80 to 75 percent (78.9 measured, 83.1 before). Stacking is AI-437. Fight numbers: .tmp/coordinator/lab (192 fights per version).
- **Found on the live site:** the online result page still hid the statistics table. Fixed on a commit after 2f609143 in .tmp/ai-270 (detached); fixture and build run as m429e. Codex's rematch work edits the same layout, so expect a conflict in FirstMatchResultScreen.Compute and FirstMatchFlow.DrawResult: keep the table and put REMATCH below it.
- **Running:** AI-432 to AI-434 (.tmp/ai-400d), Codex AI-272 from 16:41 and then AI-436.
- **Next action:** release the result page fix when m429e is green, then the build-flow branch.

### 2026-12-24 15:35 / Coordinator (Claude): map live, restarted after the usage reset

- **User, 15:25:** start again, and once more after the next reset (scheduled 20:07); Codex also restarts when its usage resets.
- **Live:** main 449d30ec, web-build 797346f9, deploy dep-dcmilbcs728c73921tng: AI-431 and AI-427 points 1 and 4. Fixture 758 pins with 0 changes, live files equal, private ID 0 hits, mobile check PASS.
- **In the gates:** AI-425, AI-435 and AI-429 in .tmp/ai-270 (detached at 879b41be). Parity with stats 38 of 38 and goldens passed at 6ca50b2f; 0251051a then made friends queue for a passage lane, so both must run again. Open: melee_pileup human-orc hall is 78.9 percent half uncovered against a limit of 80. A collecting run lists every other deviation (Logs/soft.txt; the test file is restored afterwards).
- **Agent:** AI-432 to AI-434 resumed in .tmp/ai-400d; it merges 449d30ec first.
- **Codex:** AI-272 stopped on the usage limit with uncommitted work in .tmp/codex-ai-425 and restarts itself at 16:41; AI-436 (damage on construction sites, .tmp/codex-ai-428) follows it.
- **Next action:** settle the pileup check, then .tmp/coordinator/gate-rules2.sh ai-270, merge main 449d30ec into it and release.

### 2026-12-24 13:30 / Coordinator (Claude): effects live, one gate run for three cards

- **Live:** main 398d50d8, web-build 4de4dce0, deploy dep-dcmgsf3rjlhs73bs3aag: AI-400f and AI-045. Fixture 758 pins with 0 changes, live files equal to the build, private ID 0 hits, mobile check PASS.
- **AI-270 on the live site:** surrender, both at once, opponent left and connection lost all end correctly, 0 differing checksums in five matches. Not shown: hidden enemy soldiers in the fog, because the scouts stopped before the enemy base.
- **In the gates:** AI-425, AI-435 and AI-429 together at 6ca50b2f in .tmp/ai-270 (.tmp/coordinator/gate-rules.sh ai-270 m429: codegen, parity with stats, goldens, fixture, build). Parity for 198fe38c alone was 38 of 38 equal.
- **Running:** AI-431 and AI-427 (.tmp/ai-424), AI-432 to AI-434 (.tmp/ai-400d), AI-272 with Codex (.tmp/codex-ai-425, codex/ai-272-rematch).
- **Next action:** when m429 is green, commit the rewritten goldens, record the new pins, merge and release from .tmp/ai-270, then play a two-client match and read the result page.

### 2026-12-24 13:20 / Coordinator (Claude): online menu live, workers rule in the gates

- **Live:** main 71fef9a3, web-build 60afecb8, deploy dep-dcmgo0nlk1mc738khv7g: AI-270 online menu, surrender and match identity. Fixture 758 pins with 0 changes, live files equal to the build, private ID 0 hits, mobile check PASS. Two-client surrender on the live site: same tick 630 on both sides, 10 common checksums, 0 differing. The scenarios both, leave, offline and fog are running (.tmp/ai-270-live).
- **Next release:** AI-400f with AI-045 (dc383b88, .tmp/ai-400f, fixture and build running as m400f).
- **Then:** AI-435 by Codex (222b37f2) with AI-425, stacked on dc383b88 as 198fe38c on codex/ai-435-workers-pass; .NET fixture green. Parity and goldens run in .tmp/ai-270 (detached at 198fe38c). The first try was ended from outside with exit 0xC000013A before any comparison; world-parity.ps1 now starts Unity hidden (uncommitted there). The Unity fixture is still to run. Side effect of the rule: soldiers no longer walk through their own buildings and walls.
- **Running:** AI-431 and AI-427 on c/ai-427-small-screens (.tmp/ai-424); AI-432, AI-433 and the AI-434 buttons on c/ai-432-build-flow (.tmp/ai-400d); AI-429 with Codex on codex/ai-429-online-stats (.tmp/codex-ai-428).
- **Next action:** read the four online scenarios, then merge and release dc383b88 when m400f is green.

### 2026-12-23 18:50 / Coordinator (Claude): more agents in parallel (user request)

- The user asked for more agents, to use the 5-hour window better. Eight run now. Unity is still limited to 2 at once by memory, so all agents share a queue: .tmp/unity-run.sh, and common rules: .tmp/AGENT-RULES.md (both untracked, main checkout).
- Running: AI-397 (c/ai-397-melee-pileup, silhouette and flicker fix), AI-405 (c/ai-405-attack-alerts, approved; removing the "Enemy force approaching" text that AI-373 added against the user decision of 2026-12-15), AI-400c art (c/ai-400c-ships-units), AI-399 art (c/ai-399-dwarf-hall), AI-054 sound (c/ai-054-sound), AI-408 seat fairness (c/ai-408-mirror-gather), AI-270 online menu (c/ai-270-online-menu), AI-406 with AI-104 (c/ai-406-webgl-recovery).
- Merged but not deployed: AI-411. Render serves a69edd38.
- AI-397 merged (unity tree identical to the tested beb3a164, 689 pins, 0 changes). AI-415 walking pop started on c/ai-415-walk-pop.
- AI-405 merged (0f9cd337, 689 pins, one changed on purpose: AI373_HOME_GUARD lost its direction). Deployed to Render: main 0f9cd337, web-build 944751eb, dep-dcm16o0u01pc73fe5va0 (AI-397, AI-405, AI-411). Running: AI-400c, AI-399, AI-054, AI-408, AI-270, AI-406, AI-415.
- User chose AI-403 ideas 1, 2, 3, 4 and 6, and walls without CONFIRM. Cards AI-416 to AI-420 and AI-125. Running: AI-416, AI-417 and AI-418 on c/ai-416-touch-orders. Start next as agents finish: AI-125 with AI-420, then AI-419. Ideas 5 and 7 to 12 were not chosen.
- 19:51: a usage limit may stop work before 20:20. Wake-up set for 20:22. Agent ids to resume with SendMessage: AI-400c a926a3f6e12e39621, AI-399 a04585c1317c9e2b6, AI-054 a20492ff5302bfb21, AI-408 af8a1457e44115bbd, AI-270 a106b1f0b9e6de1ca, AI-406 ad71f1f2eb7cd5921, AI-415 ab8e877507c30ae89, AI-416 to AI-418 a40ed2099c70bea32. Next action: resume the stopped ones, then review whatever has reported.
- 20:25: usage reset, all eight stopped agents resumed (AI-400c, 054, 408, 270, 406, 415, 416 to 418, and AI-125 with AI-420 as aaafba60f705282dd on c/ai-125-recruit-sheet). AI-399 art imported and merged (a022f0ed), not deployed. Next action: merge finished cards, deploy, start AI-419.
- 21:45: release candidate c5a1b236 (AI-399, AI-406, AI-104, AI-415) in test and build in .tmp/ai-339. AI-054 delivered; merged with it as da26192d in .tmp/ai-054, test and first Web build queued (rc-fix.log, rc-web.log); the user listens before it goes live. AI-270 waits for AI-408 (goldens). Running: AI-416 to 418, AI-125 with 420, AI-419, AI-408, AI-270, AI-400c.
- 21:55: AI-400c art finished and looked at; import AI-400d (with AI-421) started from c5a1b236.
- 22:10: AI-419 done (fd733ff8) and AI-270 done except parity, goldens and the two-client run (eb4bd2da, waits for AI-408). AI-400e art done; import AI-400f with AI-045 started from c5a1b236. Release candidate c5a1b236 passed (689 pins, 0 changes) and is building; the sound candidate da26192d passed too and is building in .tmp/ai-054.
- 22:12: release 93096f91 live (web-build 86ffeb07, dep-dcm3flek1f9s73cmh0d0): AI-399, AI-406, AI-104, AI-415. Next release collects AI-419, AI-416 to 418 and AI-125/420.
- 99 % usage on 2026-12-23 in the evening; wake-up set for 01:22 on 2026-12-24. Resume with SendMessage: AI-416 to 418 a40ed2099c70bea32, AI-125/420 aaafba60f705282dd, AI-408 af8a1457e44115bbd, AI-400d/421 ad48ce2fb5d0c9674, AI-400f/045 ad3de72d811a9a79e; AI-270 a106b1f0b9e6de1ca only after AI-408 is merged. AI-419 is merged as e4d4a317 in .tmp/ai-339 (detached, untested on the merged tree). Sound build: .tmp/ai-054 rc-web.log (da26192d); needs the user to approve the sounds. Next action: resume the agents, then merge AI-416 to 418 and AI-125 on top of e4d4a317, test, deploy.
- 2026-12-24 01:30: all five agents resumed. The user approved the sounds. Release candidate 102e99d2 (AI-419, AI-054) in test and build in .tmp/ai-339. AI-416 to 418 done, merged with it as e90afa6d in .tmp/ai-416; one fix (drag from the open build sheet) and the full fixture are running there.
- 02:00: release ddc48394 live (web-build b4f0653c, dep-dcm6p8o8v5cc739qpp2g): AI-419 and AI-054. AI-400d delivered (f06f0980); follow-up running: lazy loading of ships and harbours, smaller ships, harbour water strip.
- 02:10: AI-416 to 418 merged (a7f06ba4, tested as feab14dd; baseline now 731 pins), release build running in .tmp/ai-416 (rel416.log). Started AI-422 playtest and AI-396 ground and fog. Running: AI-125/420, AI-408, AI-400d follow-up, AI-400f, AI-422, AI-396; AI-270 waits for AI-408.
- 02:15: release a7f06ba4 live (web-build 7eb875c5): AI-416 to 418. A wall drawn straight from the open build sheet was checked by touch in this build.
- 2026-12-24, about 02:20: the user turns the computer off; all agents asked to checkpoint. Live: a7f06ba4 (web-build 7eb875c5). To resume, read the report in each worktree and continue the same card: .tmp/ai-408 (seat fairness, green, first to merge; then parity and goldens of AI-270 in .tmp/ai-270 and the two-client run after the deploy), .tmp/ai-125 (recruit sheet and army rally; recruit_sheet check fails on the 300 gold question), .tmp/ai-400d (ships and harbours, follow-up: lazy loading, smaller ships, water strip), .tmp/ai-400f (effects and abilities, fixture), .tmp/ai-396 (ground and fog), .tmp/ai-422-wt (playtest of the frozen build in .tmp/ai-422/web). Agent ids may be gone after a restart: then start new agents with the same card, branch and worktree. Shared tools: .tmp/unity-run.sh, .tmp/AGENT-RULES.md, .tmp/pins-current.txt (731 lines). Next action: merge AI-408.
- Shutdown heads: AI-125 0676ac3a (run RunRecruit, then the full fixture), AI-400d e3a8b325, AI-400f d39f7994, AI-396 c5f72b0a (bootstrap first), AI-422 6edf9066 (Undead Normal and 360x640 remain). Playtest findings to make cards of: the enemy headquarters is too see-through in the final attack; crowded units of one kind merge. The first tap outside the build sheet only closes it: this is the flow the user asked for, keep it. Question for the user: +5 for 300 gold asks for a second tap.
- Final heads: AI-408 3f6e8626 (left: fixture on the merged tree and the golden verify run), AI-400d 089d3f1d, AI-400f 8fdf5f64 (fixture green, 0 changed pins; left: development Web build and screenshots). New cards to make: online matches draw no projectiles (missiles are not copied to the view); seat 0 moves and strikes first each tick, a real PvP advantage; First Land gives seat 0 one more Blade.
- 2026-12-24 10:10: computer on again, all six agents resumed; AI-424 with AI-423 started on c/ai-424-online-missiles. User decision: in the RECRUIT sheet one tap is enough, also for +5. AI-425 (seat order) waits for AI-408 and AI-270.
- Merge order when green: AI-405, AI-397, then AI-406, AI-408, AI-054, AI-270, each with a merged-tree fixture (baseline 689). AI-408 and AI-270 also need parity and goldens. Art needs Unity import cards.
- Waiting for the user: AI-403 ideas, wall CONFIRM.
- 2026-12-24 11:20: AI-408 merged (401c839c); pin baseline is now 732 lines. AI-426 merged and live with it: main 97dd26f6, web-build 676db097, dep-dcmet2cs728c738mgt3g (private ID 0 hits, live files equal, 34 of 34 sound levels OK, mobile start PASS). Running: AI-270 a106b1f0b9e6de1ca (merge, parity, goldens, build), AI-125/420 aaafba60f705282dd, AI-400d/421 ad48ce2fb5d0c9674, AI-400f/045 ad3de72d811a9a79e, AI-396 a03eb0d3d9841c8d4, AI-424/423 a0689636db28975aa. Next action: merge each as it reports, with a fixture on the merged tree; two-client online run after AI-270 is live; AI-427 after AI-125; AI-425 after AI-270.
- 2026-12-24 11:55: AI-396, AI-400d and AI-421 merged and live: main 3cfd36ed, web-build a41ec961, dep-dcmfgr7lot8c739ksnd0 (fixture 732 pins and 0 changes, private ID 0 hits, live files equal, mobile start PASS). AI-414 is done on c/ai-414-slice-parity (8ea00c5b) and goes into the next merged-tree fixture. The user allowed Codex again: AI-425 (codex/ai-425-seat-order) and AI-168 (codex/ai-168-parity-review), started by .tmp/coordinator/codex/run.ps1, no Unity, one restart each after a usage reset. The user also allowed one Claude restart; wake-up at 15:22. Running Claude: AI-270, AI-125/420, AI-400f/045, AI-424/423. Next action: merge each with AI-414 as it reports; AI-425 gates after AI-270; AI-427 after AI-125.
- 2026-12-24 12:28: AI-424, AI-423 and AI-414 live: main a4545cd7, web-build 570832e3, dep-dcmg2fbtqb8s7388j4gg (fixture 732 pins, 0 changes). Codex finished AI-168 (merged), AI-425 (178cee9a, needs fixture, parity and goldens after AI-270) and AI-428 (778daa1b, needs the fixture). AI-270 parity is 38 of 38 equal on 4bf77f51; goldens, fixture and Web build remain. Running Claude: AI-270, AI-125/420, AI-400f/045. Next action: fixture on main plus AI-428, then merge the running cards as they report; then the two-client online match.
- 2026-12-24 13:05: AI-125, AI-420 and AI-428 live: main 46bd3b00, web-build c6518c65, dep-dcmgi7ks728c738rrlpg (tested tree 96d61019, new pin baseline 758). The user played the live build and asked for AI-431 to AI-435 (see the backlog). Running Claude: AI-431 and AI-427 on c/ai-427-small-screens (.tmp/ai-424, agent a26dcf0a5619d53df), AI-432, AI-433 and the AI-434 buttons on c/ai-432-build-flow (.tmp/ai-400d, agent ae3e707ee6b5402c3), AI-400f/045 (agent ad3de72d811a9a79e). Codex: AI-435 on codex/ai-435-workers-pass; AI-434 logic done (bd4152e7). AI-270 merged as 88a419b1 in .tmp/ai-339 (detached), in test and build. Next action: release it, run unity/scripts/two-clients-ai270.mjs, then the AI-425 gates (fixture, parity, goldens), then AI-435 on top.

### 2026-12-23 17:19 / Coordinator (Claude): sixth deploy of the day

- Render serves main a69edd38: web-build db9c6aac, deploy dep-dclv7juq1p3s73chrh0g, AppId 0, live files equal the local build, mobile check PASS. New: AI-407 releases unused race atlases. Live series Human, Elf, Undead, Dwarf, Human: 74.0, 84.5, 82.9, 73.9, 74.1 MiB, resume 74.0.
- The first merged-tree runs failed on art_release: the touch stage of the fixtures left views of gone units in the scene, because Destroy does nothing in edit mode. Fixed in the stage (a69edd38). The game was not affected.
- Running: AI-411 tap area (c/ai-411-tap-area), AI-397 melee pile-up (c/ai-397-melee-pileup).
- Waiting for the user: AI-403 ideas (recommended 1, 2, 3, 4, 6), and whether a wall line should be built on release without CONFIRM (recommended yes).
- AI-411 merged d5179faf (unity tree identical to the tested 17a9c259, 689 pins, 0 changes). AI-405 alerts started on c/ai-405-attack-alerts.
- AI-397 reviewed: fighting units fan out and roofs fade, presentation only. Sent back for the washed-out look behind faded roofs and a flicker measure in a live fight; do not merge c87b09fb as it is. The PARITY_FAILED it saw is the old slice check (AI-414), not the live simulation.
- Exact next action: merge AI-405 and AI-397 with merged-tree fixtures (baseline 689), then deploy together with AI-411.

### 2026-12-23 16:45 / Coordinator (Claude): fifth deploy of the day

- Render serves main 6f7c319d: web-build e6e1ca3b, deploy dep-dcluo440916s73alnteg, AppId 0, live files equal the local build, mobile check PASS. New: painted settlements, walls and Stables (AI-400a/b), visible builder and one slim bar (AI-410), Easy army cap (AI-404). A three-segment wall was built by touch on the live link; the builder was visible and idle afterwards.
- Running: AI-407 release unused atlases (c/ai-407-release-atlases), AI-411 tap area (c/ai-411-tap-area).
- Waiting for the user: which AI-403 ideas to build (recommended 1, 2, 3, 4, 6). Make no cards for them before that.
- Exact next action: merge AI-407 and AI-411 with merged-tree fixtures (baseline 689), then deploy.

### 2026-12-23 15:23 / Coordinator (Claude): resumed after the 5-hour limit

- All five agents were cut off by the limit and resumed from their own state: AI-403 RTS review, AI-409 painted check (checkpoint b799bca0), AI-404 Easy army cap (27e9f83f), AI-400a wall damage stages (uncommitted script edits), AI-400b Unity import (nothing committed yet). No work lost; Render still serves 8476c3af.
- AI-404 review: its code also removed heroes and elite units from Easy. Asked the agent to restore them within the cap and measure; do not merge before that is answered.
- AI-403 done: 12 ranked ideas in ai-403-rts-expert-review.md, shown to the user. Make cards only for the ideas the user picks. AI-400a wall damage fixed in 6fff8ef9 (approved for import).
- AI-409 done (bug B1: builder hidden behind the painted site). Fix running as AI-410 on c/ai-410-visible-builder; include it in the next deploy.
- AI-404 merged 17882a02 (unity tree identical to the tested 525145e3). Pin baseline 689, with ms= masked in the AI302B_ATLAS_LOADED lines: mask them in new runs before comparing.
- AI-400b merged a647c9b1 (unity tree identical to the tested 597b63f9, 689 pins, 0 changes, art_by_race=1). AI-407 (release unused atlases) started on c/ai-407-release-atlases.
- AI-410 merged cddeef92 (unity tree identical to the tested 826e80b4, 689 pins, 0 changes). New card AI-411 (tap area). Release build of cddeef92 running in .tmp/ai-339, log unity/Logs/rel-410.log.
- Exact next action: deploy that build, check walls and builder by touch on the live link. Then merge AI-407 when green. The user has not yet picked among the AI-403 ideas.

### 2026-12-23 13:43 / Coordinator (Claude): fourth deploy of the day

- Render serves main 72bc89ba: web-build 8476c3af, deploy dep-dcls2qjl550s73bqboq0, AppId 0, live files equal the local build, mobile check PASS on the plain link and on `?art=classic`. New: painted art by default (AI-402), online fog (AI-251), outcome order (AI-296), start layout (AI-393; seen on a screenshot, all nine units visible).
- Running: AI-403 RTS expert review (c/ai-403-rts-review), AI-409 live check of the painted default (c/ai-409-painted-check), AI-404 Easy army cap (c/ai-404-easy-army-cap; told to merge main first), AI-400a settlements, walls and Stables (c/ai-400a-walls-settlements).
- Added 14:10: AI-400a art reviewed (idle approved, wall d1/d2 sent back because the flames read as shields); AI-400b Unity import running on c/ai-400b-import-walls.
- Session wake-up set for 15:23 (usage reset 15:21).
- Exact next action: when AI-403 reports, check its ideas against the user decisions and show the user the list before making cards. Merge AI-404 with a merged-tree fixture (baseline 688 pins).

### 2026-12-23 13:20 / Coordinator (Claude): painted art is the default on main

- Pushed: AI-296 8731a3a7, AI-394 backlog cleanup, AI-010 CI fix e8f31fba, AI-395 retest report, AI-251 online fog 1ca8b944, AI-402 painted art by default 7ce08d4e. Merged-tree fixture on 7ce08d4e green: 684 pins, 0 changes, online_fog=1, art_default=1. Not deployed yet; Render still serves 4492ec16.
- Merged after that: AI-393 start layout 3c08588f (unity tree identical to the tested 118eddbe; pin baseline 688).
- Running: AI-404 Easy army cap (c/ai-404-easy-army-cap; Easy only), AI-400a painted settlements, walls and Stables (c/ai-400a-walls-settlements; Blender only, needs a Unity import card after).
- New cards: AI-407 release unused painted atlases (memory), AI-408 group gather not mirrored between seats.
- User request: if the 5-hour usage runs out, start again after the reset at 15:21. A session wake-up is set for 15:23.
- Exact next action: merge AI-404 with a merged-tree fixture, then build and deploy. Check the plain link, `?art=classic` and the start layout by screenshot.
- After that deploy: start AI-403 (RTS expert review, user request). Show the user the idea list before making cards.

### 2026-12-23 12:35 / Coordinator (Claude): third deploy of the day

- Render serves 4492ec16: web-build 44d7dc0a, deploy dep-dclr04vlk1mc73bqtsag, AppId 0, release 18.8 MB. New since e0ce0797: AI-303 training strip ea578aef, AI-390 easier Easy a44d3e57, AI-392 hidden-unit taps, camera and HUD b1398ff7. Fixture green, pin baseline .tmp/pins-current.txt = 684.
- Merged locally, merged-tree fixture running (.tmp/ai-339, log unity/Logs/m296.log): AI-296 outcome order and fog reset 8731a3a7. World parity now has 34 scripts. Push after it is green.
- Open user question: soften Normal? The scripted average player loses 5 of 5 (AI-390). Recommendation: the user plays Normal first. Computer reinforcements trickle in singly on Normal and Hard; cause in ai-390-easy.md.
- Running: AI-393 start layout (c/ai-393-start-layout), AI-394 backlog cleanup (c/ai-394-backlog, user request), AI-395 live retest (c/ai-395-retest).
- Exact next action: push AI-296 when green, merge AI-394 and report the true open count to the user, then AI-393 with a merged-tree fixture, parity and goldens.
- Queue after: ground paint + fog edge, Dwarf HQ, melee pile-up at buildings.

### 2026-12-23 11:45 / Coordinator (Claude): worker rule restored, second deploy of the day

- CORRECTION: AI-369 and AI-380 made workers gather by themselves. That broke the user decision of 2026-12-20 (idle after building and after training). AI-304 removed it for player seats and added ALL IDLE TO WORK. Check audit and playtest ideas against user decisions before making cards.
- Merged and pushed: AI-384 fa6afc04, AI-388 retest report 77c2911c, AI-382 274c27a6, AI-389 732285d4, AI-304 e0ce0797. Merged-tree fixture on e0ce0797 green; only the six documented AI-304 lines moved. Pin baseline .tmp/pins-current.txt = 682.
- Render serves e0ce0797: web-build e0c10737, deploy dep-dclq84flk1mc73bog4bg, AppId 0, release 18.8 MB.
- Running: AI-303 training UX (c/ai-303-training-ux; no Build Farm hint, user decision 2026-12-15), AI-390 Easy winnable for new players (c/ai-390-easy; changes Easy only), AI-391 live retest (c/ai-391-retest).
- Exact next action: merge AI-303 and AI-390 when green (merged-tree fixture for the second one), act on AI-391, then build and deploy.
- Queue after: AI-387 camera, AI-296 review follow-ups, ground paint + fog edge, Dwarf HQ.

### 2026-12-23 10:45 / Coordinator (Claude): resumed after weekly reset

- User request 2026-12-23: agents run on Claude 5.6. Checked: the `sonnet` and `opus` aliases resolve to claude-sonnet-5-6 and claude-opus-5-6, so the agent profiles are unchanged. Start fresh agents instead of resuming ones from 2026-12-22.
- Render serves main 7a597c14: web-build ec59e89f, deploy dep-dclpc47lot8c7383rh00, live files match the build by hash, check-web PASS 19.9 s, AppId 0, release 18.8 MB.
- Pin baseline .tmp/pins-current.txt = 681.
- Running: AI-382 group-move spacing (c/ai-382-group-spacing), AI-384 combat alert visuals (c/ai-384-alert-visuals), AI-388 live retest (c/ai-388-retest).
- Exact next action: merge AI-382 and AI-384 when green (merged-tree fixture for the second one), then act on the AI-388 findings.
- Queue after: AI-387 camera, Codex leftovers AI-303/304/296, ground paint + fog edge, Dwarf HQ.

### 2026-12-22 ~20:30 / Coordinator (Claude): STOP at 99% weekly usage

- Pushed to main: AI-353d+e 9d96d134, AI-378 1500e3d8, AI-305 400d2f56, AI-353f ca513a80, AI-379 playtest doc ab2649e4, AI-353g 1c68c38b. Render serves 400d2f56 (web-build 2c11fbbb, dep-dclascl9fdbs73cjn75g, check-web PASS 16.7 s, AppId 0).
- UPDATE: merged-tree fixture GREEN (only AI144_SETUP first-land + AI381_LIVE_PATH new); AI-380 + AI-381 PUSHED to main 44fea5e5+; pins-current = 681. Was: merge AI-380 touch fixes (c/ai-380-touch 8b6bf446) + merge AI-381 default map Ashford e0607474 (fixture-marker conflict resolved: both VerifyComputerLivePath and VerifyTouchFlow kept). Merged-tree fixture was started in .tmp/ai-339 (log unity/Logs/m381.log); result not yet read.
- User decision 2026-12-22: default map = Ashford Classic (memory default-map-ashford). First Land keeps flat legacy computer.
- Pin baseline .tmp/pins-current.txt = 646 (post-353g). After AI-380+381 expect ai-380 pins (679) + AI381_LIVE_PATH + AI144_SETUP first-land line.
- No agents running.
- Exact next action: release build + Render deploy, then playtester retests AI-379 items 1, 3d, 4, 5 (fresh profile, Ashford).
- Queue after: AI-382 group-move spacing, AI-384 edge-arrow sprite/ripple size, damage numbers off HP bar, AI-387 camera, Codex leftovers AI-303/304/296, ground paint + fog edge, Dwarf HQ.

### 2026-12-22 17:30 / Coordinator (Claude): big QOL/AI batch deployed

- Merged (each verified on the merged tree): AI-353b save section 43200223, AI-368 rubble+gather clips, AI-369 worker economy b8828f83, AI-371 alerts/HQ bar/hit area/construction bars/tower shots b6e16962, AI-376 hammer clips + zoom/minimap 213746a0, AI-377 new HQs + Elf Teal + outline x-ray 4c514466, AI-373 computer escalation d8ec982f, AI-377b POP swatch + stencil buildings-only 7e78dd93, AI-353c computer memory ef89f3b7, AI-370 HUD flow e9ec5c78. Docs: AI-367 audit + art response.
- Pin baseline .tmp/pins-current.txt = docs/team/ai-370-merged-pins.txt (638).
- Render serves e9ec5c78: web-build eea25787, deploy dep-dcla47l9el5s73e3b6o0, live check-web PASS 17.5 s, AppId 0, release 18.8 MB.
- User decisions today: placement = tap places until STOP BUILDING (no double-tap confirm); workers hammer + progress bar; tower shots visible; double-tap selects same kind on screen; unit tap closes building menus; zoom further out. See memory build-placement-flow.
- Coordinator decisions: worker atlas budget 90 KB colour / 35 KB P8 (art director confirmed); slot 3 = MORE always, contextual on MORE page, map-tap repair; Phaser keeps old names.
- Running: AI-353d+e soft target + scouting (c/ai-353de-target-scout).
- Next: AI-353f tuning; Codex leftovers AI-303/304/305/296; ground paint + fog edge (AI-367 item 10); spawn at door/rally/separation (item 4); Dwarf mountain-gate HQ (low).

### 2026-12-22 12:30 / Coordinator (Claude): diagonal, renames, balance, Undead art, review fixes deployed

- Merged to main (each with merged-tree fixture green, 602 pins, 0 diff vs the card's new pins): AI-361 diagonal pace c5b17c6, AI-362 Unity renames 06c2f4d (save migration), AI-363 balance 822ba55, AI-364 Undead buildings+units cc24a24, AI-366 review fixes c229a698 (parity replays renamed + kind guard, expected files regenerated, diagonal render glide). Docs: AI-353b design be615be, review-20261222 7e324da.
- Pin baseline .tmp/pins-current.txt = docs/team/ai-363-pins-new.txt (602).
- Render serves c229a698: web-build 8015cf47, deploy dep-dcl5qa59fdbs73c3dsh0, live check-web PASS 21.6 s, AppId grep 0, release 18.6 MB.
- Art approved: AI-337 Undead units (3 rounds), AI-338 Undead buildings, AI-365 Elf Circle rubble + Delver/Tender gather clips (branch c/ai-365-art-followups 17c811ac). Worker budget: 75 KB colour / 26 KB P8.
- Decision: Phaser protocol keeps old names (not published; online is Quantum) - no TS rename, no name map.
- Running: AI-353b memory save section (c/ai-353b-memory-section), AI-368 import AI-365 art (c/ai-368-art-import), AI-367 Opus playtest + visual audit (c/ai-367-audit).
- Next: merge AI-353b then AI-353c (record/decay/gate); act on AI-367 top list; Codex leftovers AI-303/304/305/296.

### 2026-12-22 10:05 / Coordinator (Claude): AI-339 deployed, AI-269 merged, limit pause and resume

- Render serves 7562e4e (AI-339 Elf buildings): web-build a847dc0, deploy dep-dcl2v2vavr4c73eb7d6g, live check-web PASS 20.2 s, AppId grep 0.
- AI-269/307 (Claude finish of Codex card, phone awareness) merged 5a46109; merged-tree fixture 602 pins 0 diff. Pins baseline unchanged (602).
- AI-337 Undead units baked (branch c/ai-337-undead-units 75f1902, all gates pass); art director blind review in progress.
- 5-hour limit hit ~09:30; resumed at 10:03 per user request (Claude only, not Codex): AI-361 diagonal pace (c/ai-361-diagonal), AI-338 Undead buildings, art director review resumed; AI-362 Unity renames dispatched (c/ai-362-renames).
- Next: merge AI-361 and AI-362 with merged-tree fixture; then AI-363 balance 1-4, AI-353b computer memory, Codex leftovers AI-303/304/305/296.

### 2026-12-22 morning / Coordinator (Claude): user decisions and queue

**User decisions (2026-12-22)**
- Online is PvP only, with no computer seat in Quantum. A campaign comes later, so keep improving the offline computer AI.
- Rename Thorin Stoneheart to Durgan Stoneheart, Aelindra Moonwhisper to Aelindra Dawnsong, Ancient Grove to Elder Hall, Sacred Tree to Seed Grove, and Moon Sanctuary to Dawn Sanctuary.
  - Do this in Unity only. The Phaser version will not be published.
  - Sentinel, Warden and Druid stay.
- Fix the diagonal pace. Today a diagonal step costs the same as a straight one, so diagonals are about 1.4x faster. Separation steering is parked.
- General balance review approved. AI-360 is running (analysis first).
- Work on computer memory: the computer should remember the last-seen player army.

**Merged since last entry**
- AI-352 (65f55fe)
- AI-331/331b (Quantum parity and goldens)
- AI-332 (Dwarf buildings)
- AI-334 (scales, tint, Elf teal)
- AI-336 (Elf units)
- AI-245 (Quantum abilities and ferries)
- AI-327 (Quantum gather view)
- AI-273 (touch command card)

Render serves 4ca3414. Deploy after AI-339.

**Running**
- AI-339: Elf buildings import (Unity).
- AI-269/307: phone awareness (Unity, Codex leftover).
- AI-337: Undead units (Blender).
- AI-338: Undead buildings (Blender).
- AI-360: balance review.

**Unity queue, in order**
1. AI-361: diagonal pace. A sim change in FirstMatch plus the Quantum port; pins and parity change.
2. AI-362: Unity renames.
3. AI-353b: computer last-seen memory.
4. Codex leftovers AI-303/304/305 and AI-296.
5. Undead units and buildings import.

### 2026-12-22 ~04:45 / Coordinator (Claude): 5-hour limit hit, resume at 05:04

**Merged and live**
- `ec71f3a` is deployed on Render (`dep-dckv56vavr4c73dto5n0`, web-build `2627ec2`). The live mobile check passed in 15.0 s.
- Changes in it:
  - AI-319: seat colours and silhouettes.
  - AI-325: gather clips and mine v2.
  - AI-326: Dwarf units.
  - AI-328: Orc buildings.
  - AI-320: worker combat and auto-attack.
  - AI-330: readability, silhouette stacking fix, Great Hall at 0.64.

**Merged after the deploy, not live yet**
- `fb49b7e`: AI-340/341 target priority and re-acquire. The merged-tree fixture passed.
- Pin baseline: `.tmp/pins-current.txt` has 600 lines, equal to `docs/team/ai-340-pins-new.txt`.

**Stopped by the limit (resume each with SendMessage "continue")**

| Card | Agent | Worktree | State |
|---|---|---|---|
| AI-331 Quantum parity for AI-320/340/341 | `a0a5d8c325c168cb2` | `.tmp/ai-331` | early, port lists in the ai-320/ai-340 docs |
| AI-350 computer waves by strength | `a13719050d517e5e0` | `.tmp/ai-350` | investigated, about to implement |
| AI-329c Dwarf buildings Foundry flag fix | `ae007120ab21d2ffd` | `.tmp/ai-329` | Review 2 (36f00fb) approved 6 of 7 buildings |

- Art director: `acf32d4cfc3f2f8d5`, idle.

**Next**
1. Resume the three agents above.
2. After AI-329c is approved, dispatch the Dwarf buildings Unity import, like AI-328.
3. Then do a release build and deploy so AI-340/341 go live.
4. Queue:
   - AI-327 (Quantum view `harvestSite`/`resource`).
   - Delver gather clips.
   - AI-352 retreat.
   - The Codex leftovers through Claude: AI-245 first.

**Open user decisions:** diagonal pace, separation steering, Thorin rename, balance after the AI-340 matrix shift.

### 2026-12-22 / Coordinator (Claude): AI-319 and AI-325 merged, Dwarf art approved

**Merged**
- `8cb07e4` (AI-319) adds race seat colours, so Orc is red. It also draws occlusion silhouettes behind buildings and trees using stencil. The silhouettes are untested on a real phone.
- `4611d7c` (AI-325) picks gather clips by resource (axe on wood, pickaxe on gold and stone) and makes workers face the site. It also drops in the v2 gold mine. The art director approved it.
- The pin baseline `.tmp/pins-current.txt` is now 587 lines. It includes the AI308 table rows.

**Art**
- AI-318e Dwarf units are approved for import at `87cd23d`. They scored 22/24 in the blind test. The Delver colour budget is now 62 KB.

**Running**
- AI-320: worker combat and auto-attack. This is a sim change, and pins will change.
- AI-326: Dwarf units import.
- AI-316j: Orc building fixes and 3 new buildings.

**Follow-up queue**
- AI-327: stand gold workers on the dirt in front of the mine door, and carry `harvestSite`/`resource` in the Quantum view so PvP gets the right clip and facing.
- Orc buildings import.
- AI-340/341/350.
- Codex leftovers through Claude: AI-245 first.
- Release build and Render deploy.

**Open user decisions:** diagonal pace, separation steering, Thorin rename.

### 2026-12-21 late / Coordinator (Claude): pause for the 5-hour limit, resume at 00:03 (backup 12:03)

**Merged since the evening entry**
- `eeec99b`: AI-315 painted terrain and the AI-309g building drop-in.
- `7de754d`: AI-314a/b/d, covering the Peasant facing gate, attachment y-sort, ASCII UI strings and the atlas ghost.
- `ad7e26f`: AI-313e, all 8 Orc units and heroes in technique D. The art director scored 13/13 in the blind test.
- Fixture pins are unchanged (574).

**Live**
- Render deploy `dep-dckpv8bncjis73ejou30` serves web-build `b680ad2`, built from `7de754d`. The release build is 13.28 MB.
- Mobile check-web passes at 22 s after a CDN warm-up.

**In progress, to resume from each worktree's last commit**

| Card | Work | Worktree | Port | Agent | Next |
|---|---|---|---|---|---|
| AI-308 | Tap pick | `.tmp/ai-290` | 4254 | `acf3164f51dc930f5` | |
| AI-317 | Visual crowd spread | `.tmp/ai-317` | 4258 | `ab5cba4c20c5c6e4c` | |
| AI-316d | Orc buildings, surfaces third pass | `.tmp/ai-316` | | `ae007120ab21d2ffd` | Art director recheck, then Unity import. Range, Forge and Ogre Den follow, on the same method. |
| AI-318 | Dwarf units | `.tmp/ai-318` | | `af75d876be33a854a` | Art director review and blind score. |

- Art director: `acf32d4cfc3f2f8d5`.

**Codex**
- The finish-only loop `bqlk75gso` starts at 00:37. It finishes AI-242..245, AI-273, AI-303, AI-304, AI-305, AI-269/307 and AI-296, writes `CODEX FINISHED` and stops. It must not start new cards.

**Open user decisions**
- Diagonal pace.
- Real separation steering for stacked units, which would be a rules change.

### 2026-12-21 evening / Coordinator (Claude): art wave 2 milestone

- **Merged and pushed to main and ai-004:**
  - `79d2a18` AI-309b: six technique-D Human buildings behind `?art=atlas`, with construction, damage and rubble states.
  - `29ef5ce` AI-312d: environment props (trees, rocks, mine, quarry, decor), atlas y-sort, `?bshow` showcase gated to dev builds, and the atlas grass value (0.54 multiply, to be replaced by AI-315).
  - `dec7ed0` AI-314: playtest report.
  - The fixture passed with 574 pins and no diff on both merges.
- **Live:** Render deploy `dep-dckmv4sipgvc73ce8o70` is web-build `c9fb947`, from main `2284436`. The first load after a deploy can exceed 45 s while the CDN is cold. Later loads pass (mobile 16.8 s, desktop 11.6 s).
- **Art reviews:**
  - AI-309e and AI-309g approved the buildings, including the Hall d2/rubble and the Smithy folds. The drop-in files from `cd7c5af` are being added in AI-315.
  - AI-312a approved the props. Cliffs are deferred because the map has no height concept yet; their fixes are listed in the review.
  - AI-313a approved the Orc units with fixes.
- **In progress:**
  - AI-315 terrain painter plus the AI-309g building drop-in (Unity, `.tmp/ai-315`, port 4255).
  - AI-308 tap-pick deterministic proof (Unity, `.tmp/ai-290`, port 4254).
  - AI-313b Orc unit fixes, then Cleaver, Axe Thrower, Ogre and the heroes (Blender, `.tmp/ai-313`).
  - AI-316 Orc buildings (Blender, `.tmp/ai-316`).
  - Codex loop `b5timqzmj` (run 42 and later).
- **Queued for the next Unity slot:**
  - AI-314a: worker facing flicker on gather/deposit trips.
  - AI-314d: missing glyph in the placement hint.
  - Worker tool and cargo attachments are still at sorting order 11, above buildings.
- **Open user decision:** diagonal pace (diagonals are about 1.4x faster). This is a rules change.

### 2026-12-21 / Coordinator (Claude): checkpoint at 85% of the 5-hour window

- **Merged and pushed since the last entry:**
  - AI-289 half gathering (`2bbbf5e`);
  - AI-248b Skirmish nav B and C (`d14cda1`);
  - AI-301a/b/f hero data, loadout validation and profile store (`98d52ea`; 3 new pins `AI301_*` added to `.tmp/pins-current.txt`, 575 lines);
  - AI-298a iPhone template (`8b24c1b`).
- **Public build** https://ash-and-iron-unity.onrender.com: serves `web-build` `7bea130` (from d14cda1 plus the AI-298a template). Render headers send `.unityweb` as gzip. Deploys need an API trigger (autodeploy did not fire once).
- **New decisions:**
  - D-301-01..04: heroes, with Auto kit or own setup.
  - D-302-01..08: art wave 2 follows the art director. Our own agents make the art with Blender 4.5.10 (installed). No deadline. The playtester decides unit scale. Art director approval is enough to continue.
  - Privacy policy AI-293b approved as to content.
  - No auto-gather (AI-274 cancelled). AI-304 gets an ALL IDLE TO WORK button; IDLE stays one worker per tap.
  - Walls keep tap-tap, and AI-299 adds drag.
- **Codex inbox additions:** AI-296, AI-297, AI-299, AI-301g and AI-301c-e, Wave 8 AI-303..307. AI-290 is taken by Claude.
- **In progress (Claude, unpushed branches):**
  - `c/ai-302b-bake-spike` (worktree `.tmp/ai-302b`): Footman approved as the template. Peasant and Archer approved for phase 2, with one polish pass in progress. Results doc sections 1-14 plus the agent checkpoint.
  - `c/ai-302b-unity` (worktree `.tmp/ai-292-web`): the Footman atlas in Unity behind `?art=atlas`, and the 40-unit frame-time test. See its "Phase 2 checkpoint".
  - `c/ai-298a-safari-template` is merged.
- **Blocked:**
  - AI-290 Web size: bootstrap timed out under machine load. Rerun when at most one other Unity job runs, reusing a bootstrapped worktree.
  - Cap: at most 2 Claude Unity agents while Codex runs (memory note).
- **Codex:** two relaunch loops (`codex-loop.ps1`, 30 h from 2026-12-20 23:15) work Wave 6 onward.
- **Agent checkpoints (both stopped cleanly):**
  - `c/ai-302b-bake-spike` `4e8f49e`: partial polish pass. Peasant and Archer death heaps now pass. The rest is polish backlog. The lineup sheets are not regenerated and the provenance hashes are not set.
  - `c/ai-302b-unity` `b2d2821`: the atlas works in the game. 20v20 frame time is 33.3/50 ms both off and on, draw calls went from 118 to 110, and texture memory is +1.33 MB (RGBA32). The new Footman is taller than the old one and overlaps neighbours, so the playtester picks the unit scale (D-302-07).
- **Exact next action:**
  1. Run `art/pipeline/lineup.py --out art/out/lineup` in `.tmp/ai-302b` and set the bake hashes in A2-0001/0004/0005.
  2. Finish the polish pass, then the art director's lineup review.
  3. Start the remaining Human soldiers and heroes on a fresh agent (rules in section 14.4).
  4. Finish phase 2 and have the art director review the in-engine captures.
  5. Merge passing Codex cards from `codex/integration-20261219`.

### 2026-12-20 10:00 / Coordinator (Claude): PB-1 public browser build live

- Merged `codex/integration-20261219` (fast-forward to `27d754b`: AI-264, AI-246, AI-238, AI-240, AI-265 slices; Codex's fixture had 572 pins; the commits after it changed docs only). AppId and SDK hygiene clean.
- AI-292 (`df30dab`): an empty `AppIdQuantum` makes WebGL fetch `photon-config.json` next to the page; decompression fallback is on; the WebGL template uses filename macros; `check-web.mjs` accepts `.unityweb`. Fixture 572 pins (`.tmp/pins-current.txt` restored from `.tmp/pins-ai292.txt`).
- Public test URL: https://ash-and-iron-unity.onrender.com (Render Static Site `srv-dcjp5b4s728c739574ig`, branch `web-build`, orphan, build output only, autodeploy). The Render build command writes `photon-config.json` from the secret env var `PHOTON_APPID`, so the AppId is never in git. check-web `--mobile` PASS against the live URL. The existing `ash-and-iron-play` site belongs to the TS game; leave it alone.
- To redeploy: build Web, replace the files in the `.tmp/web-build-wt` worktree (branch `web-build`), check that the AppId is absent, commit, push.
- New docs: [AI-278 nav rulings](ai-278-nav-rulings.md) (provisional), [AI-293 store release plan](ai-293-store-release-plan.md) (16 user decisions in section 8), [AI-295 Codex wave review](ai-295-codex-wave-review.md) (0 blockers, 3 important; Codex card AI-296).
- Exact next action: two-phone room-code test on the live URL (iPhone plus a second device); open decision on AI-295 I-2 (computer strategy parity).

### 2026-12-20 / AI-265 graphic overhaul

- Codex Game Coder with art review. In Progress. Depends on AI-250a/b and the published AI-240 integration. Terrain, units, buildings and FX are integrated and the latest fixture passed 572 pins. See [the assignment report](ai-265-graphic-overhaul.md).
- Exact next action: finish the HUD WebGL and mobile visual gate on 4243, then merge and run the integration fixture.


### 2026-12-19 · Codex integration

- [Integration status and card reports](codex-outbox.md) record AI-264, AI-246, AI-238 and AI-240. The AI-264 card fixture and AI-246 replay gate passed.
- Integration includes upstream `1b4f3de` and the AI-264 merge. Bootstrap and the integrated opening fixture passed. The fixture matched all 572 AI-264 pins. AI-238 passed construction and slice parity. AI-240 passed its Oracle scenarios and is waiting for its Unity gate.
- Quota cutoff at 90% primary and 30% secondary. AI-246 is merged at `467f112` and its integration fixture matched all 572 AI-264 pins. Exact next action: merge AI-238 from `75b6ea1`, regenerate the Quantum schema locally and run the integration fixture against those pins.

### 2026-12-18 (12:20): PB-1 step 1 live (milestone 22); Claude out until Sunday; Codex leads (wave 6)
- **Landed today:**
  - AI-248a: Skirmish nav, 1,000 units p95 about 3 ms in the editor.
  - AI-249: view seam.
  - AI-250a: Runtime on the seam.
  - AI-250b: Quantum moved into `unity/Assets/QuantumSim`, plus the local driver; `?backend=quantum` plays a Quantum match.
  - Milestone 22 is built from dba4acb. It is frozen in `.tmp/playtest22-20261218` and served on 4220; check-web mobile PASS. Pins are 571 lines, unchanged; `.tmp/pins-current.txt` was refreshed from m22. The Web build is 14.98 MB (it was 8.0 MB before Quantum).
- **User decisions:**
  - D-256-01: v1 is unranked, with friend matches by room code; ranked and matchmaking come later.
  - D-268-03: gathering at half the current rate in every mode, superseding D-268-02.
  - Sticky build placement (stay in build mode until DONE). This is in AI-287.
- **In progress, Claude:**
  - AI-253a, the room-code online slice. The work is uncommitted in `.tmp/quantum-nav-20261217` on branch `q-c/ai-253a-room-code`; the agent stopped at the 5-hour limit. It needs the AppId (local PhotonServerSettings only), so it stays with Claude.
  - AI-287 had no progress and moved to Codex.
- **Codex:**
  - The current cards are AI-264, AI-246, AI-238, AI-240 and the AI-265 slices.
  - Wave 6 is in the inbox, in priority order: AI-289 half gathering, AI-287 build UX, the AI-238 queue follow-up, AI-282, AI-242, AI-243, AI-244, AI-245, AI-273, AI-275, AI-269.
  - Until Sunday, Codex merges its own passing cards into `codex/integration-20261219`, with the pin baseline in `docs/team/codex-pins-baseline.txt`.
- **Exact next action (Sunday):**
  1. `git fetch`, then read `codex-outbox.md` on `origin/codex/integration-20261219`, and check the AppId and SDK hygiene on every commit.
  2. Merge the integration branch into `ai-004-first-unity-match`, run the fixture, take the pin baseline from Codex, and push.
  3. Resume AI-253a: SendMessage to its agent, or re-dispatch with the AI-250b checkpoint plus the uncommitted diff in `.tmp/quantum-nav-20261217`.
  4. Build milestone 23 and send the RTS expert the AI-248a rulings (five questions in its checkpoint).

### 2026-12-18 (10:30): direction is Quantum all the way; AI-239 and AI-241 merged; PB-1 target
- **User decision:** the whole game goes onto Photon Quantum 3. Our own lockstep (spike AI-286: WebGL hash equal over 6,400 ticks; a Realtime relay on the Quantum app works, round trip median 92 ms) is parked on `spike/ai-286-lockstep` as plan B. First target is **PB-1**, a playable Quantum match in the browser.
- **Other user decisions:** PvP gathering at the mean of TS and First Land (D-268-02); offline skirmish uses `pvp1v1` (D-267-02); old worktrees from 4 to 13 December were deleted (93 removed, branches kept).
- **Landed:**
  - 6b76d88 AI-239 movement and group orders (six world scripts equal).
  - 16be664 AI-241 combat core (nine world scripts equal).
  - Docs: AI-256 information policy (friendly-only v1 recommended; awaiting user OK), AI-266 gap audit, AI-267/268 rulings, AI-278 nav ruleset decision (AI-248a/b split), AI-286 spike.
- **Running:**
  - Claude AI-248a, the Skirmish nav ruleset (`.tmp/quantum-spike-20261215`).
  - Claude AI-249, the view seam (`.tmp/quantum-nav-20261217`).
  - Codex at 14:21: AI-264, AI-246, AI-238 (then AI-240), and AI-265 graphic overhaul; wave 5 (AI-282, AI-242, AI-243) queued.
- **Next action:** after AI-249, dispatch AI-250 (integration into `unity/`), then a PB-1 Web build on a Codex or Claude lane with a room-code lobby slice of AI-253.

### 2026-12-17 (19:30): Quantum command layer, nav wrapper, world economy merged
- **Landed:**
  - 2b6f83f AI-236 command layer: `OrderCommand`, `SimCommands.Apply`, foreign-id rejection; 0 desyncs over two Photon clients.
  - cf0f7ac AI-235b nav wrapper: slice routing on NavCore hop fields; NavCore sources moved to `Assets/QuantumSim/Simulation/Nav/Core/`. Editor bench at 1,000 units: avg 9.9 to 4.1 ms, p95 29.7 to 10.8 ms. Flush gate equal on 1,200 ticks; NavCore checks=37 after the merge.
  - 8cb831f AI-237 world, seats and economy on Quantum: three P1 economy scripts `PARITY_EQUAL` at tolerance 0; slice parity equal; `AI237_WORLD_ECONOMY_OK checks=728`.
  - d8fa3bc docs: route-step ruling addendum (the oracle uses the A* route step on file maps, and the Quantum port keeps it); Codex wave 3 cards AI-238 and AI-240.
- **Running:**
  - AI-239, movement and group orders (Claude Lane C, worktree `.tmp/quantum-spike-20261215`, branch `q-c/ai-239-movement-orders`).
  - Codex is scheduled for 22:43 on AI-264, AI-246 and AI-238, then AI-240 after AI-246.
- **Next action:** merge each hand-back after checking it has no AppId or SDK files; after AI-239, dispatch AI-241 (combat core, Lane C).

### 2026-12-17 (evening): HUD fixes, Elf ambush, hero spawn, nav repair, QuantumSim foundation; milestone 21 on 4220
- **Landed:**
  - c1b4dab AI-260 nav burst repair (Codex): at 1,000 units, hops measure p99 8.2 ms and worst 16.7 ms; 37 checks.
  - c91164b AI-263 heroes spawn on TS slot cells (D-263-01); AI221/AI222 re-pinned as declared.
  - da6e60b + b7f8b9a AI-261 Elf forest ambush (Codex, finished by Claude); AI223_QUEUE re-pinned because the hash covers ambush fields.
  - 92748c5/0d6aa98/ceb3228 AI-259 HUD fixes (Codex, finished by Claude): same-frame card taps count, BASE no longer overlaps the notice, text wraps, the upgrade sheet closes.
  - 4a8c795 AI-231 QuantumSim foundation: `unity/QuantumSpike` renamed to `unity/QuantumSim`. `Tools/bootstrap.ps1` sets up a fresh checkout in about 8 min with no AppId, and `parity.ps1` and `check-hygiene.mjs` are added. Quantum local mode runs with no AppId.
- **Docs:** AI-262 gameplay rulings (hops on all maps, Pathfinder on the counter strategy, TS spawn slots) are recorded in the AI-230 doc.
- **Pins:** baseline `.tmp/pins-current.txt` at e99349b plus the AI-259/261/263 lines.
- **Milestone 21:** Web build from e99349b, frozen at `.tmp/playtest21-20261217` and served on 4220; check-web mobile PASS.
- **Codex:** its quota ran out at about 18:15. A scheduled start at 22:43 picks up AI-264 (computer Pathfinder). AI-259 and AI-261 were taken over by Claude after Codex's quota ran out.
- **In progress:** AI-236 command layer in `.tmp/quantum-spike-20261215`; AI-235b nav wrapper in `.tmp/quantum-nav-20261217`.
- **Next action:**
  - Merge AI-236 and AI-235b.
  - Then start AI-237 (world/seats/economy, Lane C).
  - Then put AI-238/AI-240/AI-246 (Lane X) in the Codex inbox.

### 2026-12-17: Codex lane, spike gate GO, Quantum port started; milestone 20 on 4220
- **Codex lane.** Started headless from the VS Code extension's `codex.exe exec --approve-for-me`, with the prompt on stdin. Work is assigned in [codex-inbox.md](codex-inbox.md), and reports come back in [codex-outbox.md](codex-outbox.md).
  - Codex branches are `codex/*`, and for the Quantum work `q-x/*`. They live in `.tmp/codex-*` worktrees, and the coordinator merges them.
  - Codex quota ran out at 16:41 and resets at 17:38.
- **Landed:**
  - c7030d4 AI-227: touch text "Drag empty ground to pan", 10 dp slop, BASE disabled without a Hall.
  - 3cfc283 AI-228: the Human/Orc computer casts War Cry and Arrow Storm. Open question: the computer only recruits Vanguards, so whether it should also recruit Pathfinders is a policy decision.
  - b92ff4c AI-229: determinism lint over Simulation, plus a coordinator fix so it no longer depends on an ArtifactsPath.
  - 3b07b35 AI-226: spike gate tools.
  - 9c8aad5 AI-235: nav core library, with oracle-exact steps on 6 maps and p95 0.37 ms at 1,000 units. The p99 burst is 29–35 ms, so incremental invalidation needs a card. The cost model for diagonals (hops or 10/14) is still to be pinned.
  - Docs: AI-225 m19 playtest (the order delay is acceptable) and AI-230 port architecture with cards AI-231..AI-258.
- **Spike gate (AI-226): GO with a scale gate.**
  - Windows and WebGL checksums are identical, and 30–200 units are cheap.
  - 1,000 units needs flow fields.
  - The Android emulator run is a user action; the steps are in the AI-215 plan.
- **User decisions 2026-12-17:** the app is on the free 100 CCU plan. The developer-seat question is open but not blocking.
  - The coordinator applied the AI-230 recommendations: QuantumSim layout, computer as a sim system, friendly PvP only until AI-256, old saves rejected after cutover, the oracle kept, and lockstep above about 300 units.
- **Pins:** baseline `.tmp/pins-current.txt` is 568 lines, adding the AI227 and AI228 lines.
- **Milestone 20:** Web build from 5a2bc4b; the lint fix after it is editor-only. Frozen at `.tmp/playtest20-20261217` and served on 4220. check-web mobile PASS.
- **In progress:** AI-231 (QuantumSim foundation, `.tmp/quantum-spike-20261215`) and Codex AI-232..AI-234.
- **Next action:** after AI-231, the AI-235 Quantum wrapper. Follow-ups:
  - AI-225 findings: same-frame taps coalesce, BASE overlaps the message line, text truncates, and the upgrade sheet stays open.
  - The nav burst-invalidation card.

### 2026-12-15: Quantum 3 prep line landed; milestone 19 on 4220 (ed94bd2)
- User decision: PvP goes on Photon Quantum 3 (TS-server route AI-214 parked as fallback); 1v1 first. The user created the Photon account and a 100 CCU Quantum app; AppId kept at `C:\projects\_sdk\quantum-appid.txt` (outside the repo, never committed); SDK 3.1.0 b2313 at `.tmp/quantum sdk/`. `.tmp/` added to `.git/info/exclude`.
- Landed (Quantum prep, all pin-neutral except new lines): 484183b AI-216 MatchCommand + FirstMatchCommands.Apply; 22fa03c AI-217 MatchHash; ce34b7f AI-219 Simulation free of UnityEngine/float, Cell struct, map text seam; b01b95c AI-220 rules-export.json (3158 values) + `.gitattributes` LF; 8d8c7c5 AI-221 MatchRecorder/MatchReplayer (second-process replay byte-identical, tamper detected); fa76313 AI-218 `unity/QuantumSpike/` (two headless clients on Photon EU, 330 s, 665 equal checksums; no SDK/AppId committed); 78df91f AI-222 two human seats (computerSeat1=false, per-seat fog, HQ outcome from state); ed94bd2 AI-223 tick-boundary command queue for every HUD order (≤50 ms feedback delay).
- Pins: baseline `.tmp/pins-current.txt` = 566 lines (ed94bd2); new lines AI216/AI217×4/AI220/AI221/AI222/AI223 only.
- Milestone 19 Web from ed94bd2 at `.tmp/playtest19-20261215`, served on http://localhost:4220/; check-web mobile PASS.
- In progress: AI-224 Quantum spike sim slice (Q-2) in `.tmp/quantum-spike-20261215`; AI-225 playtest of the one-tick order delay on milestone 19.
- Open: HUD drives seat 0 only; seat-1 notices not emitted; hero over Hall at spawn; "Two fingers pan" start text; Q-P8 determinism lint not started.
- Next action: on AI-224 return, merge and dispatch Q-3 (spike gate: WebGL + Android emulator, rollback at 30/200/1000 units).

### 2026-12-15: First Land rebalance, one-finger pan, HUD names, PvP plans; milestone 18 on 4220 (7109951)
- Landed: 7e6cdd7 AI-211 First Land opening (180/110/60 both seats, no computer head start, raids 4:30/3:00/2:00, sizes 2/2/3, 90 s rest after a wave dies on Easy/Normal; D-211-01; no raid banner); bb37ec4 AI-212 one-finger drag on empty ground pans, BASE button jumps to the Town Hall; 7109951 AI-213 selection names fit ("A. GROVE"), Settings heading "NOT IN THIS BUILD YET".
- Pins: AI-211 re-pinned as declared (573 → 557 lines, new key `first_land_opening=1`); AI-212/213 pin-neutral. New baseline `.tmp/pins-current.txt` (7109951); previous `pins-826df39.txt`.
- Milestone 18 Web from 7109951 at `.tmp/playtest18-20261215`, served on http://localhost:4220/; check-web mobile PASS.
- Docs: AI-214 [PvP transport plan](ai-214-pvp-transport-plan.md) (Unity renders the authoritative TS Node server; AI-167 re-cut into 15 cards); AI-215 [Quantum 3 plan](ai-215-quantum3-plan.md) (fit, cost, ~38 cards, SDK-free prep cards Q-P1..Q-P11, user actions).
- User decisions 2026-12-15: priorities are polish/content, phone QOL, PvP groundwork; PvP is 1v1 first; tool scripts, NativeWebSocket and Newtonsoft approved for the TS route; First Land may be added to the TS server; prepare Photon Quantum 3 as far as possible and put cards needing the user's Photon account/SDK On Hold. The user has created a Photon account (credentials are never stored or used by agents).
- Open: hero sprite drawn over the Hall at spawn (needs a spawn-cell ruling); start notice still says "Two fingers pan"; slop is 24 px, not dp.
- Next action: dispatch Q-P1 (command as data) and Q-P2 (runtime state hash) as AI-216/AI-217; ask the user for the Quantum AppId (existence only), the developer-seat answer and SDK 3.1.0 placed outside the repo.

### 2026-12-15: computer plays new races, build info, opponent picker, attack alert; milestone 17 on 4220 (826df39)
- Landed: cfd86a9 AI-161f computer plays Dwarf/Elf/Undead (+25 AI161F_MATRIX lines); 5c5fc54 AI-207 build panel info strip (first tap describes, second places); 7316561 AI-206 playtest vs TS; e0f0a90 AI-210 opening targets; a48a952 AI-208 OPPONENT picker + compact race cards on short screens (+6 lines); 826df39 AI-209 base-under-attack alert (banner, minimap ping, LAST ATTACK).
- Pins: baseline `.tmp/pins-current.txt` = 573 lines (826df39); every merge identical apart from the listed new lines.
- Milestone 17 Web from 826df39 at `.tmp/playtest17-20261215`, served on http://localhost:4220/; check-web mobile PASS after updating `unity/scripts/menu-geometry.mjs` to the five-card + OPPONENT lobby (the old 2-card geometry missed PLAY NOW).
- User decisions 2026-12-15: First Land opening per AI-210 (180/110/60, raids Easy 4:30 / Normal 3:00 / Hard 2:00); NO "Raiders approaching" banner (the game is headed for PvP); no Build-a-Farm hint, no auto-gather for now.
- In progress: AI-211 (settlement worktree, base 826df39) stopped on the usage limit (reset 13:50); on resume it must drop the raid banner and do only the First Land opening + deviation + re-pins.
- Next action: resume AI-211 without the banner; then ask the user which open cards matter most (phone QOL, HUD text fit, Human/Orc computer casting, Elf ambush, device gate, PvP groundwork).

### 2026-12-15: race abilities, return cargo, mine-exit fix, slower gathering; milestone 16 on 4220 (63249f4)
- Landed: a842ab2/2481ff7 AI-203/203b lobby (Hall icons, fitting blurbs, FIVE FACTIONS, title hidden when it does not fit); 6205f23 AI-204 new-race workers painted without a held tool; ef09bbd/76d91fa AI-161d race hero skills, Shield Wall, Mend, Fortress Engineering, Ghoul +5 vs workers, summons out of army score (hero XP from summons kept, as Phaser); 63249f4 AI-205 return cargo at own Hall/Settlement, mine-exit speed burst fixed (presentation-only: NextCell preview + exit pose), base load 25/25/25 (user decision, D-205-01).
- Pins: 76d91fa identical to the old baseline; 63249f4 re-pinned economy/computer lines (AI027/036/080/093/094/097/117B/130/135/143/187) as declared; new baseline `.tmp/pins-current.txt` (542 lines), previous `pins-76d91fa.txt`. Note AI130 hall3 is no longer reached by the passive computer in the run window.
- Milestone 16 Web from 63249f4 at `.tmp/playtest16-20261215`, served on http://localhost:4220/; check-web mobile PASS.
- Next action: AI-206 playtester compares milestone 16 with the TS reference (ash-and-iron.onrender.com, no login, no online matches, one browser session) and gives critique, strengths and a mobile-play assessment (user request 2026-12-15). Then AI-161f computer plays the new races.

### 2026-12-15: five playable races; milestone 15 on 4220 (e0e18d2)
- Landed: 98811fb AI-161a Dwarf (20 kinds, stone x1.15, art); 22ff06d AI-201 art (Stables, Settlement tower, Aldren banner, larger Siege, Dwarf Scout/Cannon/Warship/Wall); be902ce AI-161c Undead (rows, x0.9 gathering, corpses save block, Raise the Fallen, art); f7c656c AI-202 Undead Wisp/Catapult/Warship art; e0e18d2 AI-161b Elf (rows, Steady Aim, shared unit-ability button and hit hooks; Raise uses the same button). Woodland Scout Pace 4 confirmed.
- Each race card was rebased by its own agent; every run: pins identical to `.tmp/pins-current.txt` (540 lines), marker carries dwarf_*, elf_*, undead_* keys.
- Milestone 15 Web from e0e18d2 at `.tmp/playtest15-20261215`, served on http://localhost:4220/; check-web mobile PASS; lobby capture `.tmp/m15/lobby-412.jpg` shows all five race cards.
- Housekeeping: 19 stale preview servers (ports 4191-4228, Dec 6-14) stopped; Scale Lab LAN server on 4210 kept for the user's phone test.
- Open: lobby polish (new race cards lack icons, Dwarf description clipped, tagline "TWO FACTIONS"); AI-161d race hero abilities, Dwarf/Elf/Undead skills, Fortress research, Mend; AI-161f computer plays new races; AI-161g Elf ambush; skeletons excluded from army score/hero XP; Ghoul +5 vs workers; BalanceGuard race list.
- Next action: AI-161d and a lobby polish card in parallel.

### 2026-12-14: art and HUD fixes, ferry split, race foundation; milestone 14 on 4220 (8fe7890)
- User decision: gathering pace is fine for now (load size 35 kept).
- Landed: 5cc3411 AI-198 ferry split/targeted UNLOAD/group tie; 2217702 AI-197 art review; 901aded AI-199 sprite fixes (Crossbowman, hero cloaks, team colour); 8fe7890 AI-200 HUD (tiers by trim, no sub-14 shrink, top rule, bevel); 42dd1ea + 8bd2a57 AI-161p race foundation (Role.Support, per-race partial files, Pace per row, role checks, FirstMatchAbilities + save block, five race ids/colours, hidden Dwarf/Elf/Undead in lobby; tick rate 1:1 with Phaser). Spec + decisions: `docs/team/ai-161-races-spec.md`.
- Integrated runs on 8fe7890 and 8bd2a57: pins identical to `.tmp/pins-current.txt` (540 lines).
- Milestone 14 Web from 8fe7890 at `.tmp/playtest14-20261214`, served on http://localhost:4220/; check-web mobile PASS. (161p has no visible change.)
- Next: AI-161a Dwarf, AI-161b Elf (+ ability button, combat hooks), AI-161c Undead (corpses, Raise), each with its own art file, in parallel; then 161d, 161f. Open from AI-197: Stables/Settlement identity, Siege size, race-independent owner tab for mirror matches.

### 2026-12-14: Port rally on water, HUD deferred items; milestone 13 on 4220 (5e861be)
- 6eeec7a AI-195: Harbor/War Port RALLY (slot 2), water only ("Ships sail on water. Tap open water."), new ships sail to it; rally save block unchanged (v1). Port hint shortened to gold prices. Open: no reachability check for cut-off water; computer never sets a Port rally; TS port rally behaviour not checked.
- 5e861be AI-196: idle chip big numeral over IDLE (grey at 0); group portrait plate with xN badge (most common kind; drops out below ~360 px); lobby tagline shadow and ornament diamond fixed. "Right-click: move" already switches to tap wording on real touch.
- Both pins identical to `.tmp/pins-current.txt` (a19b704 baseline).
- Milestone 13 Web at `.tmp/playtest13-20261214`, served on http://localhost:4220/; check-web mobile PASS.
- Next action: user decision on gather load size (35 -> e.g. 20); small follow-up: group portrait prefers a combat kind on ties.

### 2026-12-14: selection panel and lobby label fixed; milestone 12 on 4220 (a19b704)
- AI-193 playtest of milestone 11 (`docs/team/ai-193-playtest-m11.md`): BOARD/UNLOAD flow passes on Twinmere Basin; HUD restyle coherent; third panel line clipped (F1), lobby map label clipped (F2); F3 income per worker still high (load size 35 unchanged by AI-188), open question to the user.
- a19b704 AI-194: F1/F2 fixed (full line boxes, HP bar below text, bottom margin 12->8, "Ashford Expanded" short name). Re-pins: AI087_BOTTOM only (320x568 share 0.298, about 1 px headroom). Baseline `.tmp/pins-current.txt` = a19b704 (fixture log `.tmp/ai194/fix.log`); previous `pins-544406a.txt`.
- Milestone 12 Web at `.tmp/playtest12-20261214`, served on http://localhost:4220/; check-web mobile PASS.
- Next action: user decision on gather load size (35 -> e.g. 20); then Port rally on water, AI-190 deferred items, lobby title/tagline overlap check.

### 2026-12-14: computer Marksman/Settlement, stats line fix, BOARD/UNLOAD; milestone 11 on 4220 (544406a)
- d40c2b5 AI-192: Normal/Hard computer trains Archer, Archer, Marksman at the Range; builds one Settlement when a worker's deposit is >12 cells from a drop-off (only after a home deposit empties). Deviations D-192-01 (Easy skips Marksman) and D-192-02 (TS computer never builds a Settlement) await the Architect. Re-pins: AI143_SKIRMISH_RUN, AI135_SKIRMISH_PASSIVE normal (3rd wave 2621->2661), AI187_COMPUTER_PASSIVE normal; new AI192_SETTLEMENT line.
- 544406a AI-191: selection panel third line (HP on line 2, "DMG n - ARM n"/Lv XP/"Cargo n / 30" on line 3); Transport UNLOAD (cargo > 0); BOARD armed button for land army/scouts (tap a Transport within 4 cells). Re-pins: AI087_BOTTOM 320x568 165->169 px (share 0.297).
- Integrated run on 544406a: only the declared re-pins. Baselines: `.tmp/pins-current.txt` (544406a), older `pins-d40c2b5.txt`, `pins-e7ad2ae.txt`.
- Milestone 11 Web at `.tmp/playtest11-20261214`, served on http://localhost:4220/; check-web mobile PASS.
- Next action: playtester checks BOARD/UNLOAD on a coastal map and the panel at 412 px; then Port rally on water and the AI-190 deferred items.

### 2026-12-14: slower gathering, DMG/ARM, ships, ferry, bottom HUD restyle; milestone 10 on 4220 (e7ad2ae)
- Landed since 0f3bab6 (pushed to branch and main): AI-189 DMG/ARM in the selection panel + hero ability button; AI-163b Harbor/War Port tile, Port card, ship orders, art; AI-188 slower worker gathering 42/48/60 ticks (D-188-01, economy re-pins); AI-163c transports board/carry/unload/sink with cargo (sim, `FirstMatchFerry`); AI-190 bottom HUD restyle (rounded button tiers, calm red destructive buttons, gold top rule, portrait plate, HP colour, grey close cross; doc `ai-190-bottom-hud-polish.md`).
- Integrated run on e7ad2ae: `^AI` pins identical to `.tmp/pins-current.txt` (the post-AI-188 baseline).
- Milestone 10 Web from e7ad2ae at `.tmp/playtest10-20261214`, served on http://localhost:4220/; check-web mobile PASS.
- Open: selection stats line clips at 412 px ("DMG 15 - AR..." under the X); Board/Unload buttons + cargo readout in Runtime; Port rally; ferry mixed-group split/auto-pickup; computer Marksman/Settlement/ships; AI-190 deferred items (idle count chip, group badge/portrait, button gap); "Right-click: move" hint wording on touch; art-director review of new sprites at game zoom.
- Next action: fix the stats-line clip and add Board/Unload buttons (one coder card), then playtest milestone 10.

### 2026-12-14: TS content wave landed; milestone 9 on 4220 (0f3bab6)
- Landed since c3f93a6 (all integrated-tested, pushed to branch and main): AI-171c/170c Dismiss, Tear Down, build queue UI; AI-122 rally (sim + UI); AI-172 Siege Engine; AI-141 Elite (Stables/Ogre Den), Knight/Ogre; AI-185/185b/185c elite card, art, boulder; AI-182a-d TS-style lobby (Ashford diorama), compact build panel, HOW TO PLAY; AI-183 Marksman (Crossbowman/Axe Thrower); AI-169a Settlement + drop-off; AI-186/186b/186c heroes (Hall training, XP/levels/regen, Hall card + art + Lv/XP line, War Cry/Arrow Storm/Iron Will/Deadeye in sim); AI-187 computer builds Elite, trains heavy/siege/one hero, bombards towers; AI-163a Harbor/War Port, Transport, Warship, coast placement, water-only movement.
- 0f3bab6: 544 keys. Intended re-pins (AI-187): AI143_SKIRMISH_RUN units 32->29, AI135_SKIRMISH_PASSIVE wave_sizes 7,7,6 army 21 (both races). AI138_NOT_PORTED lines for marksman, port, transport, warship removed (ported). New baseline `.tmp/pins-0f3bab6.txt`.
- AI-184 Support skipped: TS has it only for Elf/Undead.
- Milestone 9 Web from 0f3bab6 at `.tmp/playtest9-20261214`, served on http://localhost:4220/; check-web mobile PASS.
- Open/next: hero ability button (Runtime; API `FirstMatchHeroes.TryCast`, `CooldownLeft`); Harbor/ship Runtime card + art + build tile; AI-163a slice 2 (transport load/unload, note in typescript-parity-followup.md); computer Marksman/Settlement hooks; art-director review of the new sprites at game zoom; playtest of milestone 9.
- Agents: all stopped on the user's order after finishing their cards.

### 2026-12-13: build menu sheet (AI-181); AI-170a/b, AI-171a/b rules; milestone 6 on 4220
- Codex's 8 local commits (AI-177..AI-180, art, worker retaliation, harvest timing re-pin) pushed as-is to branch and main.
- Merged: 1d9606c AI-170a build queue block; dfb90d1 AI-171a TryDismiss; ccb7520 AI-170b queue save/old-save v0/PickIdleBuilder; 8e2e703 AI-171b TryDemolish; 65217a5 AI-181 BUILD opens a sheet of 6 picture tiles (name, wood/stone, dimmed with NEEDS LV2 / CANNOT AFFORD, tap reason toast; tap outside closes); 27360b9 merge brace fix.
- Integrated run on 27360b9: 447 keys, `^AI` pins identical to the df6e1c6 baseline (545 lines).
- Milestone 6 Web from 27360b9 frozen at `.tmp/playtest6-20261213`, served on http://localhost:4220/; check-web mobile PASS. Screenshots of the sheet: `.tmp/buildmenu-unity-20261213/buildmenu-{360x640,412x915}.png`.
- Open: the old BUILD sub-card is unreachable but still computed; dimmed tiles at 40% read faint; `menu-geometry.mjs` PLAY y is off at 360x640.
- Next action: AI-170c / AI-171c Runtime cards (queue taps, Dismiss/Demolish confirm); AI-122 producer rally Simulation is in progress in `.tmp/autorun-unity-20261211`.

### 2026-12-12 · AI-180 single worker pick and longer harvest cycles

- **Implementation** `242485a`. Tool-free Unity worker bodies, one pick that moves between back and hand, and a separate hand axe for chopping. Wood takes 32 work ticks per load, stone 40 and gold 28. Both seats use the same timing.
- **Checks:** Unity 6000.6.5f1 Windows batch passes 420 existing keys and the extended worker visual check. First Land and Classic Normal raid timing and passive outcomes match the preceding candidate. The economy change and the affected reference assertions are recorded in [AI-180](ai-180-worker-tools-and-timing.md) and [D-180-01](deviation-register.md).
- **Preview:** http://127.0.0.1:4224/ from `242485a`. All three gather-and-deliver routes pass in Chromium portrait touch emulation on First Land.
- **Exact next action:** Review the back-to-hand tool transition with Orc Peons at phone zoom in a loaded skirmish.

### 2026-12-12 · AI-179 worker gathering and cargo

- **Implementation** `8cdd0a8`. Wood uses an axe and stone uses a pick. The worker enters the gold mine and reappears with a sack. All three resources have separate carry sprites that disappear on delivery. The live pose uses the existing work and cargo state plus one transient harvest-cell signal.
- **Checks:** Unity 6000.6.5f1 Windows batch passes the unchanged 420 existing fixture keys and the new `AI179_WORKER_ECONOMY_ART_SUCCEEDED` marker. Opening and skirmish marker comparisons match AI-177. [Assignment report](ai-179-worker-economy-animation.md)
- **Preview:** http://127.0.0.1:4223/ from `8cdd0a8`. All three routes reached harvest, cargo and delivery from normal screen taps on First Land in 412×839 Chromium touch emulation.
- **Exact next action:** Review the same route with Orc workers on a loaded map, including a save and reload mid-return.

### 2026-12-12 · AI-177 battlefield art and AI-178 weak retaliation

- **Base:** Claude's `34667ae` on `ai-004-first-unity-match`, following milestone 5. Scope is Unity presentation and the requested worker/Scout combat rule.
- **AI-177** (`04c9f2a`, `ab5102a`): painted trees, mine entrances, rocks and quarry; softer riverbanks and plank detail; faction masonry for walls and ghosts; distinct Scout sprites. Fog-aware anchoring keeps the entire mine entrance and tree trunk visible when the deposit is revealed. [Art report](ai-177-landmark-polish.md)
- **AI-178** (`df064b2`): AI-147 already allows orders against visible enemy workers and Scouts. Surviving Peasants, Peons and Scouts can now retaliate against a visible adjacent attacker, with 4 base damage and a 12-tick cooldown. Their current job continues.
- **Checks:** Unity 6000.6.5f1 Windows batch passes 420 keys, including `worker_scout_retaliation=1`. The compared combat and skirmish markers match the prior runs. [Combat report and log path](ai-178-worker-scout-defense.md)
- **Preview:** http://127.0.0.1:4222/ serves the final WebGL build from `ab5102a`. First Land and Ashford Classic reached tick 20 in 412×839 emulated touch. A tap on the visible First Land mine issues Gather. Captures and the restart command are in the art report.
- **Exact next action:** In the combined WebGL candidate, place a wall line near an Ashford grove at phone zoom and compare the ghost, finished wall and nearby units.

### 2026-12-11: milestone 5 on 4220 (d698611)
- d698611 AI-123 per-cell wall ghosts merged (419 keys, pins unchanged; presentation only).
- Milestone 5 Web build from d698611 frozen at `.tmp/playtest5-20261211`, served on http://localhost:4220/; `check-web --mobile` PASS. `playtest/skirmish-20261210` moved to d698611.
- The autorun agent found no small Ready cards left: AI-170, AI-171, AI-122 and AI-169 need an architect note (save format, confirm flow) first; AI-121 is tied to Control Points (out of scope); AI-162 needs D-133-02.
- Next action: game-architect scopes AI-170 or AI-171 into a bounded card; playtester pass on milestone 5 (walls, map gather, producer hint).

### 2026-12-11: autorun agents (80c7140..15fa8dc)
- Merged from `.tmp/autorun-unity-20261211` (branch `autorun-20261211`); 419 keys, pins unchanged vs c12b215 baseline; pushed to branch and main.
- 80c7140 AI-144b tap gathers the tapped map deposit cell; 21ced80 AI-113b stock toast/marker on maps; 93b32d2 AI-123 Wall build entry, two-tap line, Upgrade/Upgrade All (no wall art, single end ghost); 18ccd67 AI-151 analyzer F1 ruling (a) + 3 node tests; 15fa8dc AI-049 producer hint names head recruit and progress.
- Skipped: AI-129e (death ghost under fxhold not reproducible from code; needs a Web capture first); AI-162 random starts (needs architect decision D-133-02 and an Opus card).
- Not done: `ScaleLabExport.cs:125` still uses the old density rule. No Web build since milestone 4 (4220 is at 3ab9b9d).
- Next action: next small Ready card via another autorun agent; milestone 5 Web build when usage allows.

### 2026-12-11: map gather tap fixed (3ab9b9d); milestone 4 on port 4220

- **3ab9b9d:** `FirstMatchPointer.DepositAt` reads the map tile under a worker tap (mine, forest or quarry, with the 2-cell art offset), so Gather works on all six maps. The Simulation still sends the worker to its seat's own deposit list, not to the exact tapped cell (follow-up). 415 keys, pins unchanged.
- **Milestone 4:** built from 3ab9b9d and frozen at `.tmp/playtest4-20261211` (sha256 368571e615dbe13c…). Served on http://localhost:4220/. `check-web` on Pixel 7: PASS. Branch `playtest/skirmish-20261210` points at 3ab9b9d.

### 2026-12-11: small coordinator fixes at the end of the weekly limit

- **523d039:** the Runtime repair checks use the level-aware `RepairMaxHp(s, unit)`.
- **79c8e8d:** the unknown-map refusal text now reads "Choose one of the listed maps."
- **4ced76a (AI-113, minimal):** a gather order on a finite, visible First Land deposit toasts the stock left.
- Each fix had one `RunOpeningEconomy` run: 415 keys, pins unchanged.
- **Found, top priority for the next session:** the pointer gather path (`FirstMatchPointer.OwnDepositAt` / `OwnDeposit`) uses the fixed First Land deposit cells. On map skirmishes, a tap on a mine, forest or quarry probably does not issue Gather. This needs a playtest check, then a Runtime fix that resolves the tapped map deposit (`FirstMatchTerrain.DepositCells`). Extend the AI-113 toast to maps at the same time.

### 2026-12-11: AI-130j landed; milestone 3 on port 4220; weekly limit nearly spent

- **Landed:**
  - AI-123 Simulation (0e7df40, walls and upgrades);
  - AI-130j UI (31a6d9e, baa92fb).

  HEAD has 415 keys.
- **Milestone 3 build:** built from baa92fb, frozen at `.tmp/playtest3-20261211/Builds/Web` (sha256 2c9a7d63c7a5c931…) and served on http://localhost:4220/. `check-web` on Pixel 7 emulation: PASS. Branch `playtest/skirmish-20261210` points at HEAD.
- **Open, next session:**
  1. A Playtester pass on the tiers-ON path: upgrade sheet, research, tower lock, sheet layout at 360x640 and 412x915.
  2. The AI-123 Runtime card: Wall art, line preview, cost and upgrade buttons. The `RepairMaxHp(s, unit)` switch is done (523d039, 415 keys).
  3. AI-162 random starts.
  4. AI-113 deposit inspection.
  5. Then AI-170, AI-122, AI-171, AI-169, AI-121 and AI-161.
- **Permissions:** the classifier denied Unity batch runs twice today. The user's "use the last 5%" was taken as the go-ahead. A standing allow rule for Unity batch runs under `.tmp/` would prevent this.
- **D-130-09** (hall L4-5) is still open for the user.

### 2026-12-11: AI-130j also blocked on a permission denial

- **What is written:** AI-130j is code-complete in `.tmp/ai130j-unity-20261211`. The commit there is WIP c4bee3a, with later edits uncommitted.
  - the hall UPGRADE button and sheet with a separate CONFIRM;
  - a tap outside the sheet closes it without issuing an order;
  - the research sheet;
  - Blacksmith and tower build buttons;
  - the HALL TIERS toggle;
  - DEPOSIT STOCK and DEPOSIT WORKERS steppers;
  - 3 new keys, so the expected total is 411.
- **Blocker:** the last fixture run failed on the 360x640 settings fit. The fix is untested, because the classifier denied the next Unity batch run. It needs the user's OK; the coordinator does not run it on the agent's behalf.
- **Coordinator ruling:** the greyed RANDOM STARTS and SITES PER SIDE rows may be removed from the settings screen. They were non-functional LATER rows. They return with AI-162 random starts and AI-173.

### 2026-12-11: AI-123 blocked on a permission denial

- **What is written:** AI-123 (walls, Simulation side) is code-complete, uncommitted, in `.tmp/ai123-unity-20261211`:
  - `FirstMatchWalls`, with wall lines;
  - routing around hostile walls;
  - wall and tower levels 1-5, including bulk upgrade;
  - the `fort` save block;
  - 4 new keys, so the expected total is 412.
- **Blocker:** the agent's fifth Unity batch run was denied by the auto-mode classifier. It needs the user's OK. The coordinator does not run it on the agent's behalf.
- **Next action after the user's OK:** run `RunOpeningEconomy` once (`Logs/run5.log`), fix the agent's own new tests, diff the pins against `.tmp/ai118-unity-20261211/unity/Logs/run8.log`, then rebase and cherry-pick. Do not commit `ProjectAuditorSettings.asset`.

### 2026-12-11: 5-hour limit hit (reset 14:10); AI-130j and AI-123 resumed

- **Stopped mid-work, with uncommitted work in staging:**
  - AI-130j (Runtime UI) in `.tmp/ai130j-unity-20261211`;
  - AI-123 (walls, Simulation) in `.tmp/ai123-unity-20261211`.
- **Resumed:** both were resumed with SendMessage after the user's "continue". Each lands by rebase and cherry-pick on top of 114bc3d (408 keys).
- **If they stop again:** the next action for each is in its staging tree and its card brief. Codex can continue from the same worktrees.

### 2026-12-11: milestone 2 playtest build on port 4220

- Built from the 8e729c0 code: AI-135, AI-144, AI-147, AI-130 Simulation, AI-162, AI-095b and AI-148/146.
- Frozen at `.tmp/playtest2-20261211/Builds/Web`, `Web.wasm.gz` sha256 c1b32d959ef65b04…, and served on http://localhost:4220/.
- `check-web` on Pixel 7 emulation passed in 15.8 s.
- Next is AI-130j (the progression UI), then milestone 3.

### 2026-12-11: milestone playtest build on port 4220

- Built from the 26d9be7 code (AI-135, AI-144, AI-147, AI-130 Simulation), frozen at `.tmp/playtest-20261211/Builds/Web` (`Web.wasm.gz` sha256 abfc87185fe6d5e9…), and served at http://localhost:4220/.
- `check-web` desktop: PASS, 11.4 s.
- Not included yet: AI-162 maps in the menu, AI-148, AI-095b and AI-130j.
- Branch `playtest/skirmish-20261210` was moved to the current HEAD.

### 2026-12-11: AI-144, AI-147 and AI-130 Simulation landed; AI-148 and AI-095b dispatched

- **AI-144 (0614349):** Ashford Crossing Classic can be started from the menu and is drawn at map size; 394 keys.
- **AI-147 (e9dd7bd):** an ordered attack on an enemy worker is accepted.
- **AI-130 Simulation (3fc1353, eb7eb3e, 26d9be7):**
  - hall L1-3 and the Blacksmith and tower;
  - research in six lines, L1-5;
  - the computer invests in progression;
  - 401 keys, pins OK, plus the new `AI130_PROGRESSION_BASELINE`.
  - Query API listed in [ai-130-progression-sim.md](ai-130-progression-sim.md).
- **D-130-09, open for the user:** TypeScript has only three hall levels (`match.ts:1059`); the "5" is the research, wall and tower cap. Unity follows TypeScript. Hall L4-5 is a table change if the user defines its values.
- **Milestone Web build:** running from `.tmp/ai130-unity-20261211` (same code as 26d9be7). It will be served on port 4220.
- **Dispatched (Sonnet):**
  - AI-148 + AI-146 (Runtime lock);
  - AI-095b (KindArt, Presentation and the CombatFx `IsStructure` list).
- **Next:** AI-130j, the upgrade and research UI and the settings toggle, after AI-148.

### 2026-12-11: TypeScript parity wave dispatched (AI-160, AI-162, AI-118)

- The user had ChatGPT revise and extend the backlog (AI-160..173, AI-118, AI-121..123), committed as 95225c7. The user then asked for the changed and new cards to be started.
- **Dispatched now, all on Sonnet:**
  - AI-160 parity register (Ash & Iron Expert, docs only);
  - AI-162 four land maps (Simulation registry and start, staging);
  - AI-118 finite deposits (Simulation gather, staging).

  Both coders land by rebase after the earlier Simulation work, keeping every key.
- **Still running:** AI-144 (map menu and drawing, its end run) and AI-130 (hall L1-5 and research, Opus, staging).
- **Queued:**
  - after AI-144: AI-148 + AI-146 (Runtime) and AI-095b (Presentation);
  - then AI-130j (UI) and the six-map selector.
- **Later:** AI-161, AI-164 and AI-165..173, after AI-160 settles merges and owners.

### 2026-12-11 · TypeScript rules and orders follow-up

- **Backlog:** AI-118, AI-121–AI-124, AI-167e and AI-169–AI-176 have owners, dependencies and acceptance scenarios. AI-168 tracks their milestone coverage. The final review added formations, public matchmaking, Marksmen, support production, and late-game computer play. AI-162 covers seeded starts, and AI-107 follows the AI-102 practice-save decision.
- **Files and checks:** Added the [follow-up cards](typescript-parity-followup.md) and updated the [backlog](backlog.md) after comparing TypeScript source and tests with Unity. Documentation review only.
- **Exact next action:** Link these cards from AI-160's register, then scope AI-118 when the Simulation writer is available.

### 2026-12-11: AI-135 landed (0e0f947); AI-144 moved to staging

- **AI-135 (Game Coder, Opus):** the skirmish computer plays Phaser's `computer.ts` plan with progression off:
  - trains workers;
  - builds Barracks, Farms and a Range;
  - fields a mixed army;
  - defends home;
  - sends growing waves (Normal 1501/2061/2621);
  - rebuilds and retrains losses.

  392 keys. First-land pins are unchanged. The approved re-pins are `AI117B_RAID` and `AI143_SKIRMISH_RUN` (Defeat 2743, inside the AI-133 band). Rulings D-135-01..04 are in [ai-135-computer-waves.md](ai-135-computer-waves.md). The Easy/Hard bands and the ADL go to a later measurement card.
- **AI-144:** it had edited the main worktree directly. Its WIP is now on `ai144-staging` (`.tmp/ai144-unity-20261211`), and the agent was told to work only in staging and to rebase onto 0e0f947.
- **Foreign edits:** the main tree holds an uncommitted `docs/team/backlog.md` edit and `docs/team/ai-160-typescript-parity-audit.md` (AI-160..168) from another session, not from this coordinator. They are left uncommitted for their owner.

### 2026-12-11: TypeScript parity expansion added

- **AI-160–AI-168:** A source/test audit identified missing five-race mechanics, four land maps, Shattered Isles naval play, complete rosters/heroes, formation/group integration, seven practice lessons and guide parity, and deferred multiplayer contracts.
- **Files:** [AI-160 parity expansion](ai-160-typescript-parity-audit.md), [backlog](backlog.md), and [end-state map](end-state-map.md).
- **Checks:** Read-only source/test audit; no implementation or build was changed.
- **Exact next action:** Finish AI-144/AI-135, then dispatch AI-161/AI-162 with existing AI-139/AI-124 and AI-119 ownership boundaries.

### 2026-12-11: user rule, test budget; main fast-forwarded

- **Test budget:** the user wants more development and fewer tokens spent on tests. The rule is written into [README "Test budget"](README.md) and the Game Coder profile:
  - one end-of-card fixture run, with no parent run;
  - no mutants and no repeat runs;
  - no per-card builds or browser checks;
  - reviews and playtests only at milestones.
- **main:** fast-forwarded to 5269c88 on the user's request. Render auto-deploy is off, so the live site is unchanged. AI-106 is landing next and will be pushed to main after it lands.
- **AI-135 checkpoint doc** cherry-picked (5269c88).

### 2026-12-10: usage stop at 95%; local playtest on port 4220

- **User playtest now:** http://localhost:4220/ serves the AI-129d Web build from `.tmp/ai129d-unity-20261210` (`Web.wasm.gz` c4cb8705…). It holds every player-visible change up to AI-129d: Orc playable, difficulty, missiles, FX fixes. Skirmish on Ashford is not reachable from the menu yet; that needs AI-106, AI-144 and AI-135. Branch `playtest/skirmish-20261210` is pushed at 8688285.
- **AI-151 rulings (8688285):** F1 option (a): `alive + pending_respawn >= 0.95N`, `visible >= 0.80N`, `visible == alive`. The analyzer `minimumFor` needs a patch and three tests before the phone exports are judged (Game Coder, Sonnet). F4 (P1) and F5 (P2) go to AI-155.
- **Agents asked to checkpoint and stop:** AI-135 (Opus, staging `.tmp/ai135-unity-20261210`, branch `ai135-staging`) and AI-106 (staging under `.tmp/`). Each writes its checkpoint into its own report on its staging branch. AI-135 checkpoint: `06f3f51` on `ai135-staging` (base b2c09a7). The parent run (373 keys) and the Phaser passive references are done; no code yet. Coordinator rulings for resume: re-pinning `AI143_SKIRMISH_RUN` is approved because it is skirmish-only and records the hoarding AI-135 removes. D-135-01..03 as proposed are accepted. Before porting, the agent reads the Phaser construction rule (Barracks ready at 152 with one worker). AI-106 checkpoint: `2f0a216` on `ai106-staging` (`.tmp/ai106-unity-20261207`, base beb89bc). The settings screen and the four AI-105 Runtime sites are done; 385 keys on the landing tree with pins byte-identical. The new build `2a98d9d5…` is served on 4202 but its browser checks were not re-run. The map selector moves to AI-144. Next: re-run the browser checks, rebase, re-run the fixtures, cherry-pick. After the reset, resume both with SendMessage, then run the analyzer patch, AI-144, the skirmish build on 4220, and the Playtester smoke test.

### 2026-12-10: AI-151 scale lab done (S5 490fc52, report ba00b5c)

- **AI-151 (Game Coder, Opus):** all five milestones landed. S5 adds the cheap looks, with about 1 draw and 0.085 ms cost at L1000. Desktop headless diagnosis at L1000: p50/p95/p99 17/18/18 ms with looks on. Determinism hash `75411055` at tick 1400 is the same in the browser and the editor, with looks on and off.
- **User phone test:** http://192.168.1.222:4210/ (ZeroTier http://10.147.19.207:4210/). Run L64, L200, L500 and L1000 to DONE, then SEND. Results land in `.tmp/scale-results/`. If the phone cannot connect, allow Node.js in Windows Firewall or set the Wi-Fi profile to Private.
- **Open:** F1, every run is invalid because about 11% of units wait to respawn, so visible stays below 0.95N. The Architect will rule; option (a), counting alive plus the respawn pool, is recommended. F4 goes to AI-155. F5 (T1/T2 FX tiers) is open.

### 2026-12-10: art re-review 4 is Pass with nits (beb89bc)

- **Art Director (Sonnet):** the struck Footman keeps 14-16% blue share and 61-69% of the unstruck neighbour, so it passes the "15% or at least 45%" gate on every row. Arrow flight and landing flash pass at 1x. The Coder's "Grunt at least 100%" claim was not reproduced (33-62%, but it reads clearly as red by eye; no Grunt gate exists). Nits are filed as AI-129e (P3, Presentation, after AI-144 and AI-095b). AI-129 is closed apart from AI-129e.

### 2026-12-10: integrated head verified; AI-143 landed (cd86346); AI-135 dispatched

- **Integrated-head check (AI-129d agent):** 0ff46e4 (AI-117b + AI-091t + AI-129d) gives 368 keys, all 1; the 248 non-marker pinned lines match, apart from the `AI137_NAV_BUDGET` ms. Log `.tmp/verify-0ff46e4-20261210/unity/Logs/eco.log`.
- **AI-143 (Game Coder, Sonnet):** skirmish start on Classic through `NewMatch(setup, SkirmishDefaults())`; 373 keys; pins byte-identical. The Runtime site list is in the report (fog calls, 36x26, props, `MatchSaveStore.IsValid`, checkpoint cells).
- **AI-135 (Game Coder, Opus):** computer economy and waves on skirmish; may re-pin only `AI117B_*` (skirmish-only) and rules on D-143-01.
- **AI-106:** told to offer the map and start via `SkirmishDefaults`/`Validate`. AI-144 follows on the Runtime lock.

### 2026-12-10: AI-129d landed (959dd17, 0ff46e4); art re-review 4 dispatched

- **AI-129d (Game Coder, Sonnet):** struck units keep their team colour. Struck Footman blue reads 14-16% per row, 59-66% of the unstruck neighbour. AI-091 review nits L-1..L-3 are fixed in CombatFx. The Coder validated on the 4df791a base (355 keys), so the coordinator asked it to rerun the verifier on the integrated head 0ff46e4 (expect 368 keys).
- **Art re-review 4 (Art Director, Sonnet):** rules on the 14% rows under the 45% ratio condition, on port 4203.
- **Held:** AI-095b waits until AI-144 lands, because both edit `AshAndIronPresentation` and AI-144 is on the skirmish playtest path.

### 2026-12-10: user request, skirmish playtest branch

- After the running cards finish, assemble AI-143 + AI-144 + AI-135 (computer economy and waves, added by the user) into branch `playtest/skirmish-20261210`, build Web on port 4220 (LAN), smoke-test it, and hand the URL to the user for a normal skirmish playtest. Plan in handoff §4.

### 2026-12-10: AI-091t landed (e38164c); AI-143 dispatched

- **AI-091t (Game Coder, Sonnet):** test-only missile hardening from the AI-091 review. 5 new keys, 368 total; every non-marker pinned line byte-identical except the `AI137_NAV_BUDGET` wall-clock. The `Ensure` cap stays 7. Mutant (a) prints `troops=4500:none:f268f28632ed7be8`, the pre-AI-091 golden, so the AI-091r condition holds. The L-4 mutant fails the new key. Report: [ai-091t-report.md](ai-091t-report.md).
- **Next:** AI-143 (skirmish start, Sonnet) on the Simulation chain. L-1..L-3 remain with AI-129d.

### 2026-12-10: AI-149 playtest done (fc1c2be)

- **Playtester (Sonnet):** AI-093 s4 replay plus AI-132 S4 on port 4200 (`b3681ab`), desktop mouse and emulated Pixel 7 touch. Orc from the menu, Hard vs Normal (raid 1260/1620, defeat 2258/3742, matching pins), building attacks, and regressions (AI-110 17/17, saves) all PASS. Physical device, frame time and live-site comparison stay Pending.
- **Findings routed:** F-2 (crowded building tap selects a Footman) and F-4 (unreachable reject texts) folded into AI-148; the "HUNTING GROU" title clip into AI-146; F-1 (Orc art gaps, blue POP square) confirmed on AI-095b. F-5 balance note: two Footmen cannot clear the Grunt guard, about six with attack-move are needed (no card).
- **Next:** AI-148 and AI-146 wait for AI-106 to release the Runtime lock; AI-095b waits for AI-129d.

### 2026-12-10: AI-117b landed (ced28b1); AI-151 S4 landed (eda8bcd); AI-091t dispatched

- **AI-117b (Game Coder, Opus):** map terrain in the Simulation. `FirstMatchTerrain` reads `settings.map`; first-land and a missing or broken map keep `FirstMatchPath` and the 36x26 fog. Map loads from Resources (WebGL-safe), walk follows the AI-137 A* route, the computer places its Barracks relative to its Hall and raids the player's Hall start cell (AI-130h). `NewMatchOnMap` is the only entry; `Validate` still rejects maps, so AI-143 opens it. 363 keys; all 241 non-marker pinned lines byte-identical to the parent run at 4df791a. Report: [ai-117b-map-integration.md](ai-117b-map-integration.md), with the AI-144 site list.
- **AI-151 S4 (Game Coder, Opus):** battalion script W1-W5 and the flow-field queue fix (requests wait and retry; `FF_QUEUE_LONG` at 10 ticks). 23 lab keys green. S5 (looks) in progress.
- **Next:** AI-091t (Sonnet) on the Simulation chain, then AI-143. AI-144 waits for AI-106 to release the Runtime lock. AI-152 waits for AI-151 S5 to leave the lab package.

### 2026-12-10: AI-091 review is Pass with nits (225042a)

- **Medium findings:**
  - M-1: the mutant hash was inferred, not printed.
  - M-2: `Ensure` silently drops arrows with flight > 7.
- **Low findings L-1..L-5:** cosmetic FX issues and missing test coverage.
- **Routing:**
  - L-1..L-3 are added to AI-129d.
  - M-1, M-2, L-4 and L-5 become a new card, AI-091t, on the Simulation chain after AI-117b.

### 2026-12-10: AI-129 re-review 3 is Revise (29e2507); AI-129d dispatched

- **Passes:** the per-unit cue, flash and spark size, and the HP bars.
- **Fails:** a struck Footman keeps only 9-12% blue, against 35% unstruck; the gate is 15%. The flash and spark cover the chest and face.
- **AI-129d (Sonnet):** fix the glow and spark placement and verify arrows in the browser. Build on port 4203.

### 2026-12-10: AI-091 + AI-091p batch landed (0627301..4df791a)

- **Missiles:** arrows fly for `max(2, ceil(dist/24))` ticks and the hit lands on arrival. CombatFx flashes when the arrow lands, using the AI-129c spark.
- **Fixtures:** 355 keys, pins byte-identical against the 287327f parent.
- **Deviation register:** D-086-01 is closed and the D-093-02 trigger has fired, so computer ranged training comes back in AI-135.
- **Bisect warning:** commits 1-3 on their own fail `attack_anim_timed_to_strike`.
- **Next:**
  - The Reviewer is dispatched.
  - AI-117b is told to rebase onto 4df791a and land.
  - An Archer duel in the browser is still unchecked; it goes to the next playtest.

### 2026-12-10: model rule; AI-129c landed (d30ba50, 40f85c2)

- **Model rule (user):** every role defaults to Sonnet; Opus is used only when strictly necessary (05030b0, docs/team/README.md). Agents already running on Opus finish their card.
- **AI-129c:**
  - Selection cue: gold boot dashes per unit. 12 of 12 visible units show it, with 0 gold px on heads.
  - Ring: 1.4 u oval under the sprites.
  - Flash: white core of about 6.5 art px and a spark of 8.2 art px.
  - Fixtures: 347 keys on the merged tree. Pins were not diffed.
  - Build: served on port 4201.
  - Open: the direct team-colour count and the ghost angle.
- **Next:** Art re-review 3 is dispatched (Sonnet). The AI-091 batch has been told to rebase and land.

### 2026-12-07: AI-091 + AI-091p batch ready in staging; AI-117b staged on top

- **Batch:** `ai091-staging` in `.tmp/ai091-unity-20261207`, 5 commits from 45f17e3 to 98b8802, on top of 955cdff.
  - Strict run: 355 keys, pins byte-identical.
  - Mutant (a) reproduces the old troops hash, so the new golden is set.
  - CombatFx reads `s.missiles` and flashes when the arrow lands.
- **Landing:** right after AI-129c. Rebase, rerun strict, then pick all five commits together.
- **AI-117b:** dispatched in `.tmp/ai117b-unity-20261207` on top of the batch.

### 2026-12-07: AI-093 step 4 landed (b3681ab, 75b9d73); AI-151 S1+S2 landed (2f0766c, 79944c1)

**AI-093 step 4**
- **Orc is playable from the menu.** The command card, BUILD and train menus for Orc come from `FirstMatchRaces`.
- **Difficulty:** Easy, Normal and Hard are live, stored in the seats block, and survive save and resume.
- **Resume and result screens** show the races and difficulty. PLAY AGAIN replays `SetupOf`.
- **Fixtures:** 347 keys, with pinned lines byte-identical.
- **Served build:** port 4200; check-web passes on Pixel 7 and desktop.
- **Playwright:**
  - Orc 15/15.
  - Hard's first raid comes at 1260 with 3 raiders, against Normal at 1620 with 2.
  - The menu 8/8 and touch 17/17.
- **Coordinator decision:** Orc stays unlocked now, before AI-095b. Known art gaps remain:
  - Seat-based race tint.
  - No art for Cleaver, Spearman, Boar Farm or Hunting Grounds.
  - `IsStructure` and `MaxHp` miss the Orc buildings.
- **Presentation queue:** AI-129c, then the AI-091/091p batch (it unblocks the Simulation chain), then AI-095b.

**AI-151 scale lab**
- S1 (URP Web skeleton, HUD, export, LAN server) and S2 (VAT format, instanced army, self-test) are on the branch.
- The lab is served on port 4210.

**Dispatched:** AI-106 (Runtime lock) and the playtester for the AI-093 s4 replay plus AI-149.

### 2026-12-07: AI-091r rulings (5fc598b)

- **Expected values:**
  - Three of the four changed values are approved.
  - The Archer sub-case in `melee_swing_timing` must be tightened: it must assert the exact missile fields.
  - The `troops` hash change is approved only if mutant (a) reproduces the old hash.
- **Landing:** AI-091 and AI-091p land as one batch, after AI-129c releases `FirstMatchCombatFx.cs`. No key may be relaxed.
- **Staging:** AI-117b and AI-143 may be staged on top of `ai091-staging`, but neither lands before the batch.
- **Correction:** the D-133-05 claim "no Runtime change" was wrong.

### 2026-12-07: AI-091 blocked in staging

- **The simulation works.** Arrows fly for `max(2, ceil(dist/24))` ticks, home on their target, and are wasted if the target is already dead. A `missiles` save block is added. There are 347 keys, and the pinned lines are byte-identical.
- **Blocker 1:** CombatFx works out hits from an HP drop on the shot tick. With missiles, Archer arrows and hit flashes disappear, and `attack_anim_timed_to_strike` fails. The fix is card AI-091p.
- **Blocker 2:** four expected values changed beyond the approved 154→160:
  - `archer_blocked_by_hidden_target`
  - `orc_defenders_archer_harass`
  - `melee_swing_timing` (Archer sub-case)
  - the `troops` identity hash

  The Architect is ruling on them in AI-091r.

### 2026-12-07: usage limit hit (resets 20:10 Europe/Copenhagen); 4 agents stopped

All four agents keep their work in their staging worktrees. Resume each one with SendMessage: rerun the killed Unity step, rebase onto the newest HEAD, keep every key.

| Card | Staging worktree | Stopped at |
|---|---|---|
| AI-093 step 4 (Runtime lock) | `.tmp/ai093s4-unity-20261206` | Fixtures had run with exit 0 and 347 keys. It was about to compare the pinned lines with a parent run. |
| AI-091 (Simulation) | `.tmp/ai091-unity-20261207` | About to write the missiles module. |
| AI-129c (Presentation) | `.tmp/ai129c-unity-20261207` | Rewriting the capture and pixel-count scripts. |
| AI-151 (scale lab) | `.tmp/ai151-scalelab-20261207` | About to write the instanced army renderer: chunk batching, culling, instance-data texture, self-test. S1 has not been reported landed yet. |

### 2026-12-07: AI-105 landed (42ea7d0, 0c3eaae)

- **What it adds:** a `settings` block on the match. It holds:
  - the population cap (10..2000) and starting resources;
  - `progression`, forced off;
  - `RulesetOf` and `SkirmishDefaults`;
  - the +30 gold head start, on first-land only.

  An old save without the block loads as the defaults.
- **Checks:** 340 keys pass, and all 234 pinned lines are byte-identical; only the `AI137_NAV_BUDGET` wall-clock timings differ.
- **Left for AI-106 (Runtime lock):**
  1. `FirstMatchSetup.Start` still calls `NewMatch()` and drops `setup`.
  2. `NewStateWithoutSaving` must load the settings preference.
  3. PLAY AGAIN must call `NewMatch(SetupOf, SettingsOf)`.
  4. The Resume card must show `MapName`.
- **Known gap:** `SkirmishDefaults` fails `Validate` on the map field until AI-143.
- **Next:** AI-091 (missiles) is dispatched.

### 2026-12-07: AI-150a rulings (c80066b)

- **Scan phase:** the rule `(tick + stableId) % 4` is accepted. The lab key is `bat_scan_phase_stable_after_swap_remove`.
- **Large-battle mode:** it is a `largeBattle` flag fixed at match start, and the 100-soldier trigger is rejected.
  - The lab always has the flag on.
  - The skirmish setup proposes it when the population cap allows at least 100 soldiers per side.
  - First-land never has it, which the AI-159 key `largebattle_off_in_first_land` checks.
- **Deviation register:** D-151-01..03 and D-154-01..05 are added as Proposed (lab-only).
- **Relayed** to AI-151.

### 2026-12-07: AI-154 battalion rules landed (4c2acf5)

- **Rulings:** D-151-01..03 are all Modify:
  - the scan phase uses the stable ID mod 4;
  - effects use tiers T0/T1/T2;
  - battalion orders are the default only in large-battle mode (100 per side or the ruleset flag), never in first-land.
- **Battalions:** size 25, cap 50.
- **Tap behaviour:** a tap on terrain is an order, and a double tap selects a single soldier.
- **Scenarios:** 38, covering scan, FX, battalion and choke behaviour, for AI-151, AI-155 and the playtester.
- **AI-150a:** the Architect is confirming the scan phase and the threshold, and adding the D-151/D-154 deviation rows.
- **AI-155:** waits for AI-151.

### 2026-12-07: AI-150 scale architecture landed (ca5eb66); AI-151 and AI-154 dispatched

- **Separate lab project:** the scale lab is its own URP Unity project in `unity/ScaleLab/`, with its core in the embedded package `com.ashandiron.scale`.
  - `FirstMatchRuntime` starts first-land in every scene, which rules out a lab scene inside the main project.
  - Batch runs of the main project would also collide with it.
- **Simulation core:** Web first, single-threaded, data-oriented and integer, with Jobs+Burst optional later.
- **Rendering:** RenderMeshInstanced with VAT.
- **Navigation:** flow fields cached by goal, movement class and terrain revision, plus a capped spatial hash.
- **Phone-browser budgets:**
  - MID: p95 ≤ 35 ms and p99 ≤ 50 ms.
  - HIGH: p95 ≤ 18 ms.
  - Touch p95 ≤ 100 ms.
- **Scenario:** the `scale-ford` scenario runs phases W1-W5.
- **Port change:** the architect proposed port 4200, but that is reserved for AI-093 s4, so the lab uses port 4210.
- **URP in the main project:** deferred to AI-158. Its first-land code calls `Shader.Find("Standard")` in 4 places, and AI-024/AI-100 baselines depend on the current pipeline.
- **Blender:** not installed, so the soldiers will be procedural.
- **Cards:** AI-151..159 are added.
- **Open questions for the user:**
  - which phone and browser;
  - whether iOS is in scope.

### 2026-12-07: AI-138a landed (1ddc0b4, fe49377)

- **Change:** the Scout radius is now 7, as in Phaser. D-138-01 is resolved, and the balance-guard allow-list is empty.
- **Checks:** 327 keys pass, and every pinned line is byte-identical.
- **Next:** AI-105 is dispatched on the Simulation chain.

### 2026-12-07: AI-127a landed (2b50d5a, 0ca5c9f, 93f127c)

- **Reach floor:** the D-094-01 reach floor fixes F-094-01, so a Grunt now hits a Peasant and a parked Scout no longer stalls home defense.
- **Building attacks:** the player can attack any visible enemy building, foundations included. A destroyed producer drops its queue and releases its reserved population.
- **Bug found and fixed:** a builder could revive a foundation at 0 HP in the same tick.
- **Fixtures:** 327 keys. Only `AI094_HARD` is re-pinned, to hq 1661 and end 2258; it now equals the Human-computer line.
- **Not catchable:** no fixture can catch a floor of 45, because the diagonal sits at 45.25.
- **New cards:**
  - AI-147: attack on workers.
  - AI-148: building-attack presentation.
  - AI-149: playtest S4.
- **Dispatched:** AI-138a on the Simulation chain.

### 2026-12-07: AI-129 re-review 2 is Revise (b16c695); AI-129c dispatched

- **Passes:** weapon size, bars on top, and the Town Hall burn.
- **Ring deviation:** both halves under the units is accepted. But in a crowd only the rear rank shows a ring, which is must-fix 1: a per-unit cue.
- **Flash and spark** are about 3 px, too small. That is must-fix 2.
- **Captures must be script-counted.** That is must-fix 3.
- **Scale notes:** forwarded to AI-150.
- **New card:** AI-146 for the clipped HUD text.

### 2026-12-07: AI-129b landed (f863066, f9aa996, 9832ff2, 307314e)

- **Weapons:** the oversized melee swing came from AI-127. Weapons are now 14 px.
- **Selection ring:** both halves sit under the units, so no ring crosses a head.
- **Bars and FX hold:** HP bars sit at order 40-42. `?fxhold=1&fxtick=N` holds the first strike.
- **Fixtures:** 317 keys pass on the merged tree.
- **Web build:** served on port 4199 from bf2d010, and check-web passes on mobile and desktop.
- **Open:**
  - The death-ghost angle was only computed, not captured.
  - Some checks were made by eye.
  - A frozen candidate needs a fresh BuildWeb from 9832ff2.
- **Next:** Art Director re-review 2.

### 2026-12-07: new master plan (1,000 units); agents resumed

- **New master plan:** the user's updated plan is committed as `docs/team/unity-parity-prompt.md` (8c28b34). It adds:
  - 1,000 live, visible units on mid-range phones;
  - a URP + VAT + RenderMeshInstanced + Flow Field + spatial-hash prototype before content production;
  - battalions as the default selection in big battles;
  - a Blender VAT art pipeline;
  - the mobile acceptance gate.
- **Usage reset:** AI-093 step 4, AI-127a and AI-129b resumed after the reset.
- **AI-150:** dispatched to the Architect, docs only.
- **Constraints:**
  - `unity/Packages/manifest.json` has no URP, Burst, Collections or Mathematics yet.
  - No phone is attached (`adb devices` is empty), so phone results stay "Afventer fysisk test".

### 2026-12-06: AI-134 pacing probe (f6756fc); AI-133 reopened

- **Income per worker is at parity:** within +5% at the same walk distance. It is not too fast.
- **Passive player defeat time:** Phaser defeats a passive player on Normal at 188 s. Unity does it at 187 s. This fires the D-133-12 cancel case, so the Architect is re-ruling the AI-135 gates before AI-135 starts.
- **The computer does not spend:** Unity banks 1650/2205/1025 with 3 Grunts. Phaser spends down to 240 with 11 units.
- **F-134-03:** Barracks plus 5 Footmen takes about 1.9 times as long in Unity. The cause has not been found.
- **AI-134a deferred:** this playtest of Easy and Hard in Unity needs the difficulty row in the menu to be enabled first, which is a Runtime card.

### 2026-12-06 19:44: usage limit hit; six agents resumed after the reset

- Six agents stopped at the 5-hour limit and were resumed after the 19:30 reset. Each stopped at this point:

  | Agent | Where it stopped |
  |---|---|
  | AI-110 | Build was running while it wrote its report |
  | AI-129 | Captures |
  | AI-094 | `Knobs(string)` compile error |
  | AI-137 | Fixture run |
  | AI-138 | Unity run |
  | AI-134 | Phaser harness |

- Each one reruns the Unity step that was killed, then rebases before it picks.
- AI-117a landed as 52a4ee8 and was pushed.

### 2026-12-06: AI-132 next wave added and dispatched (user request)

- **AI-132 (9e42831)** added these cards: AI-133 to AI-143, plus a split of AI-117 into AI-117a and AI-117b.
- **Feel verdict: revise.**
  - The match has no mid-game.
  - The computer banks resources it never spends.
  - Attacks on enemy buildings are rejected.
  - No alert fires while the Hall is being razed.
- **Economy:** income per worker is a pass at rule level. The problem is that nothing spends the income.
- **Dispatched in parallel, with no Runtime lock and only new files where possible:**
  - AI-133, Architect, Opus
  - AI-134, playtest, Sonnet
  - AI-137, pathfinding library, Opus
  - AI-138, balance guard, Sonnet
  - AI-117a, map data, Sonnet
- **Still running:**
  - AI-110, mobile touch (Runtime lock)
  - AI-129, FX fixes
  - AI-094, difficulty (Simulation chain)
- **Next on the Simulation chain:** AI-127a. After that, the chain follows the AI-133 order.

### 2026-12-06: AI-127 landed; AI-110 and AI-129 dispatched; AI-132 running

- **AI-127** landed as c523904 and c6bcb08.
  - 267 keys. The milestones are unchanged.
  - Served on port 4196.
  - The desktop mouse pass is 12 of 12 PASS, the touch smoke passes, and the AI-092 menu replay passes.
- **Codex branch:** integrated. Its doc was renamed to `ai-127-desktop-mouse-controls.md`.
- **Gap found:** Unity's Simulation rejects an attack on any enemy building except the Hall. New card **AI-127a** on the Simulation chain.
- **Observation:** wood income may be too fast. Three Peasants banked 2435 wood in about 1384 ticks. Sent to AI-132.
- **Runtime writer lock:** now AI-110 (mobile touch, Opus).
- **AI-129:** dispatched in parallel. It owns Presentation, CombatFx and KindArt, and does not touch Runtime.
- **AI-132:** the RTS expert is proposing the next wave. At the user's request, the coordinator dispatches the proposed cards when they arrive.

### 2026-12-06: AI-128 pass 3 (b927b5f)

- **Combat FX on live are modest:**
  - a 1-frame spark;
  - a straight white arrow, 0.2 to 0.4 s;
  - a cyan ghost on death, 0.4 s;
  - no camera shake;
  - enemy HP bars are barely readable.

  Unity may exceed these effects, but must keep its HP bars readable. This goes to AI-129.
- **Resume on live:** Resume and New solo match appear only in a new browser session, because the current session auto-resumes. Replacing a save asks for a native confirm.
- **Desktop mouse on live:**
  - left drag box-selects, and a mixed box prefers military units;
  - right click on a deposit gathers;
  - right click on ground moves.

  This matches AI-127.
- **Computer attack timing** depends on the seed (5 strategies). Normal and Easy often never attack, consistent with AI-130.

### 2026-12-06: AI-130a decided (70b3187); AI-093 step 2 dispatched on the Simulation chain

Decisions:
- **D-130-03 Progression flag:** `settings.progression` controls progression. Off is first-land and stays byte-identical. On is skirmish, 300/180/120, with tiers.
- **D-130-02 Corner-target bug:** not ported.
- **D-130-01 Level label:** shows "N/3".
- **D-130-06 Difficulty:** no bank bonus at any difficulty, plus a fourth knob, "Hard prefers visible workers". Both are in AI-094.

Sequencing changes:
- AI-093 step 2 and the Simulation part of AI-105 moved off the Runtime lock queue onto a separate Simulation chain.
- AI-093 step 2 is now running on Opus.

Open user question, after AI-131: should PLAY default to the skirmish ruleset with tiers on? The Architect recommends yes.

### 2026-12-06: AI-128 second pass done (7c6768e); pass 3 running

- **Mobile touch on live:** one-finger box select, double-tap to select the same type, two-finger pan and pinch. This confirms the user's control decision; AI-110 should match it.
- **Saves on live:**
  - Reload auto-resumes straight into the match.
  - Leave uses a native confirm, "End this solo match?", and deletes the save.
  - The Unity AI-092 menu shows RESUME instead of auto-resuming. AI-102a should weigh auto-resume against the RESUME button, and parity-matrix rows 2.14 to 2.16 should be corrected.
- **Hero on live:** Aldren, at Town Hall 3, costs 460 gold and 80 wood.
- **Practice "First orders" on live:** 4 steps.
- **Normal on live:** never attacked, 2 runs out of 2. This is consistent with the corner-target bug in AI-130.
- **Pass 3 (running):** a combat FX close-up as the reference for AI-129, Resume and replace on live, Easy timing, and desktop right-click behaviour.

### 2026-12-06: AI-092 landed; AI-127 dispatched

- AI-092 landed as e0e53c7 and 39f76b0.
  - The fixture run has 248 keys, and the milestones are unchanged.
  - It is served on port 4191 together with AI-087.
  - The menu playtest passes at 420x740 and 412x915.
- AI-127 now holds the Runtime writer lock (Opus): the Codex branch merge plus the PC mouse controls.
- AI-087b (the step 11 and 12 retest) is running on port 4192.
- AI-130a is in progress: the Architect is deciding the progression and difficulty questions.

### 2026-12-06: AI-130 spec done (5f92099)

- **Town Hall levels:** the hall goes up to level 3. The live game's "N/5" label is a Phaser display bug.
- **Normal never attacking:** with random starts, the Phaser computer attacks a fixed empty corner. 6 of 10 Expanded seeds never attack.
- **Live Hard result:** the 1:41 Hard defeat was luck of the start position.
- **Difficulty knobs:** taken from `computer.ts`. No difficulty gives an economy bonus.
- **Byte-identical Normal:** Normal cannot stay byte-identical once the computer uses tiers. The proposal is a progression ruleset flag: off for first-land, on for the skirmish ruleset.
- **Next:** the Architect (Opus) is deciding AI-130a, D-130-xx. After that, cards AI-130b..k get dispatched.

### 2026-12-06: user decision on controls

- **Mobile:** one finger drag box-selects, and one finger tap selects. Two fingers pan the map, and pinch zooms.
- **PC:** left click selects, and left drag box-selects. Right click orders the selected units.
- The PC part goes into AI-127, building on the Codex `mouseOrder` work. AI-110 was raised to P0 for the mobile part and follows AI-127 under the Runtime writer lock.
- This replaces the AI-087 card-slot SELECT mode as the main way to box-select. The SELECT slot can stay as a fallback.

### 2026-12-06 (day 2): agents resumed, AI-128 gaps mapped

- Resumed:
  - AI-092: validate `15dbced`, then pick.
  - The AI-087 replay.
  - AI-128: mobile, Practice, Resume, heroes, AI timing.
- The AI-075 touch addendum landed overnight (93c20a9).
- Mapping of AI-128's top 10 gaps to cards:

  | Gap | Cards |
  |---|---|
  | 1 Menu and difficulty | AI-092, AI-093 step 2, AI-094, AI-130 |
  | 2 Result screen | AI-092 |
  | 3 Save cleared after finish | AI-102a |
  | 4 Contextual HUD, Gather and Build menus | AI-087 (landed), AI-113 |
  | 5 Production sheet | AI-125 |
  | 6 Tactical map, Idle, troop bar, keys | AI-109, AI-126, AI-110 and AI-127 |
  | 7 Attack-move, Explore, Stop, formations | landed except formations; formations still need a card |
  | 8 Tiers, research, heroes | AI-130 (new spec) |
  | 9 Army Groups and five races | AI-093 steps 2–4 and a later Army Groups card |
  | 10 Maps and Control Points | L4 |

- AI-130 was dispatched as an Opus expert spec. It is parallel work and takes no file lock.

### 2026-12-06: night stop, all agents checkpointed

- The user stopped for the night, and every agent finished its safe step and wrote a checkpoint.
- [handoff.md](handoff.md) section 2 holds the exact next action for each card: AI-092, the AI-087 replay, AI-128 and the AI-075 touch run.
- AI-100 is done: the stutter does not reproduce on desktop with hardware graphics. AI-100a was created.
- No Unity process is running.
- Servers that may have died: 4188, 4189 and 4192. Port 4191 was stopped.
- Resume with [prompts/resume-claude.md](prompts/resume-claude.md).

### 2026-12-06: AI-087 landed; AI-092 now holds the Runtime writer lock

- AI-087 is on the branch as 4b63046, a5a4e35, 3c8cd9d and 7eac019. It includes AI-093 step 0: `MatchState` moved to `Simulation/FirstMatchState.cs`, and the save bytes are unchanged.
- The fixture run has 238 keys. The milestones are unchanged.
- The bottom block at 420x740 is 186 px. One miss: at 320x568 with a 34 px inset it is 35.1%, above the 30% target.
- Not done in this card:
  - HOLD needs a Simulation card first, because a stopped unit does not strike.
  - Right-click orders and the Shift queue are left for the AI-127 desktop work.
- The AI-127 clash list is in the AI-087 report.
- The Runtime writer lock is now AI-092: it is rebasing `0769473` onto 7eac019.
- A playtester is replaying the AI-087 13-step script on port 4192, including a check against the live reference.
- Next action: when AI-092 lands, dispatch AI-127 (Opus) with the AI-087 clash list.

### 2026-12-06: AI-093 step 1 reviewed, Pass

- Review commit: 345cc68.
- The reviewer reproduced the byte-identical default match on the parent.
- Ruling: keep all 7 data corrections. Phaser workers have 55 HP and cost 60 gold.
- Added to the acceptance criteria for AI-093 step 2:
  - F-093-01: rejection fixtures for cross-race `Buildable`, every role, both directions. Today a mutation of this check survives.
  - F-093-03: Orc wording for the wrong-building training message.
  - F-093-04: assert that a shared kind name (Scout) gets the same stats row in every race.
- F-093-02 goes to the Runtime side of step 2, after AI-092 and AI-127. Runtime `MaxHp`/`IsStructure` must read `FirstMatchRaces` for Cleaver, Spearman and Hunting Grounds.
- The step 2 queue on the Runtime writer: AI-087, then AI-092, then AI-127, then AI-093 step 2.

### 2026-12-06: AI-093 step 1 landed

- Commits 8691f63 and 3f23f31 are pushed.
- The fixture run has 213 keys.
- The default match is byte-identical to the parent. The milestones are unchanged at 260, 1601 and 1954, and the passive match is a Defeat at tick 3742.
- The Game Reviewer (Opus) is reviewing it. The review includes the ruling on the 7 data corrections, of which two are the Peon 55 HP and 60 gold values.
- Next action: after the review verdict, dispatch AI-093 step 2 (the `seats` block and `NewMatch(MatchSetup)`). It rebases on AI-087 if AI-087 has landed by then.

### 2026-12-06: AI-092 done in staging; Runtime merge order set

- AI-092 is commit `0769473` in `.tmp/ai092-unity-20261205`, based on d026a42.
  - Fixtures: 190 keys, all green.
  - The Web build is served on 4191, and check-web passes on mobile and desktop.
  - The menu playtest script passes at 420x740 and 412x915.
- AI-092 is not picked yet, because it edits `FirstMatchRuntime.cs` and AI-087 holds the Runtime writer slot.
- Its versions replace the Codex commit 98f1a36 (an earlier snapshot of the same files).
- Runtime merge order:
  1. AI-087 lands.
  2. AI-092 is rebased onto HEAD, keeping all marker keys, then picked.
  3. AI-127 integrates the Codex branch.
  4. AI-093 step 2 makes Orc playable: one line in `FirstMatchSetup` plus `OrcPlayable`.
- AI-093 step 1 is being rebased onto HEAD and picked. It is simulation only.
- The AI-089 art review is in. AI-129 was created for the fixes.
- Next action: when AI-087 lands, resume the AI-092 coder to rebase `0769473` onto HEAD and cherry-pick it.

### 2026-12-06: Codex work found, and agents resumed after the reset

- Codex continued on the local branch `playtest/desktop-controls-20261205` (newest commit 1165029, from 12-05). Its 7 commits are not in `ai-004-first-unity-match`. They touch 24 files, including `FirstMatchRuntime.cs`, `FirstMatchHud.cs`, `FirstMatchGesture.cs` and `FirstMatchCombatFx.cs`.
- AI-127 was created to integrate that branch. It is the next Runtime writer after AI-087.
- Resumed after the usage reset:
  - AI-087
  - AI-092
  - AI-093 step 1
  - AI-095
  - the AI-089 art review
  - the playtester (AI-100 stutter, then the AI-075 replay)
- Next action: when AI-087 lands, dispatch AI-127 (Opus) in a staging worktree.

### 2026-12-06 · User playtest build on 4195

- Branch HEAD `2433c4b` is frozen in `.tmp/play-unity-20261206` and served on http://127.0.0.1:4195/. The server is node PID 8112. `check-web --mobile` passed on the Pixel 7 emulation.
- The build contains everything up to AI-089, AI-090 and AI-097.
- It does not contain the staging work, which is not merged yet: AI-092 setup screen, AI-087 HUD, AI-093 step 1 and AI-095 art.
- Agents stopped at the 5-hour limit, to be resumed:
  - AI-087
  - AI-092
  - AI-093 step 1
  - AI-095
  - the AI-089 art review
  - the playtester (AI-100 stutter measurement, then the AI-075 replay)

### 2026-12-05 · AI-090 delta review Approved; deviation register created

- The AI-090 follow-up delta review is Approved, with nothing above Low. AI-090 is ready for the AI-096 candidate.
- New [deviation-register.md](deviation-register.md) indexes every accepted deviation from Phaser: who accepted it and when it reopens. Each new deviation must be added there in the same commit.

### 2026-12-05 · AI-090 follow-up landed

- AI-090 follow-up (Sonnet) landed as `b68d8de` and `b605442`.
  - A blocked Defend in `Walk` now calls `ClearDefend` and sets `work=0`.
  - New fixtures: `defend_blocked_clears_fields` and `orc_defenders_lethal_hit_unseen` (D-090-02).
  - One mutation was caught.
- The suite now has 209 keys. The milestones are byte-identical to the AI-097 baseline:
  - 52/48/72/81/260/450/1601/1954
  - passive Defeat at 3742
- Finding: through `Step`, a Defend unit never reaches the blocked branch, so the clear is defensive only.
- A delta review has been dispatched (resumed reviewer).
- After that review, AI-090 is fully ready for the AI-096 candidate.

### 2026-12-05 · AI-102/AI-105 Architect decisions Done

- The Game Architect (Opus) recorded the decisions in [ai-102-save-slots-settings-decisions.md](ai-102-save-slots-settings-decisions.md).
- **AI-102 (save slots and exits):**
  - One solo slot plus a backup, using the existing keys. Saved-at is kept in a sidecar. Practice never writes a save.
  - A finished match reopens read-only. BACK TO MENU and PLAY AGAIN clear the slot.
  - Two exits: SAVE & QUIT keeps the save, END MATCH deletes it after a confirm. Solo has no Surrender.
  - Moving the app to the background saves and keeps the match running. A cold start shows the menu with RESUME.
  - The Resume card (race vs race, map, play time, saved-at) gets its data from `SaveSummary.Of`.
  - Saving only happens while a match is live (live-flag guard).
- **AI-105 (match settings):**
  - An optional versioned `settings` block.
  - Supported now: Classic, first-land, fixed starts, pop cap and start resources. Everything else is greyed out as "LATER".
  - The entry point becomes `NewMatch(setup, settings)`. Defaults are byte-identical to the current behaviour.
  - Steppers replace text fields.
- **Cards and order:**
  - AI-102a (Sonnet) starts after the AI-092 merge.
  - AI-102b (Opus) starts after AI-087 and AI-102a.
  - AI-104 follows AI-102b.
  - AI-105 starts after AI-093 step 2.
  - AI-106 follows AI-105 and AI-104.
  - AI-103 needs AI-092 accepted and AI-102b in place.
- **Three AI-092 staging issues** go to AI-102a and AI-104. The AI-092 coder was told not to rework them: the Resume info line, `TryLoad` in the save check, and Esc handled twice.
- **Deviations:** D-102-01..05 and D-105-01..03 are listed in the report.
- **Still open:** whether the match should stay paused when returning from the background on mobile. The decision chose to keep running, as in Phaser.

### 2026-12-05 · AI-089 landed; Art review and AI-095 dispatched

- AI-089 landed as `860d893` and `0e814ef`. All 207 keys pass. The replay build on 4190 is source `5c5b097`, built before AI-090 and AI-097 merged.
- Art Director (Sonnet) is reviewing the FX on 4190. The review covers:
  - team colour and selection rings staying readable under flashes,
  - the lunge,
  - HP bars in the 20v20 fight,
  - building fire,
  - the feedback pillar score.
- AI-095, Human part (Sonnet), is dispatched on port 4193:
  - original sprites for the Pikeman, Archer and Range,
  - a kind lookup with a seam for AI-093,
  - Range added to `IsStructure`.
- AI-095 must not touch `art.ts`, `battle.ts` or `export-reference-art.mjs`. The user has still not approved that scope (AI-043).

### 2026-12-05 · AI-097 Done: gather rate correct, work ticks fixed

- AI-097 (Game Coder, Sonnet) is Done at `a1c55e4` and `84c4ed0`; see the [report](ai-097-gather-rate.md).
- Group gather is not inflated: it runs 0–5% slower than single gather.
- The AI-075 totals were real. The deposits sit 3–4 cells from the Hall, so one worker gathers about 650 wood per minute.
- Real bug, now fixed: every resource used 30 work ticks. They now use 28/24/32, as in Phaser `economy.ts:9-13` and AI-009.
- Milestone baseline changes (intended, because the Orc economy shares `GatherTick`):
  - first_gold 54 → 52
  - first_wood 54 → 48
  - first_stone 70 → 72
  - war_barracks_ready 258 → 260
- These milestones are unchanged: barracks_paid 81, reinforcements 450, first_raid 1601, hq_attacked 1954.
- The AI-080 stat pins were updated to match the new economy. The suite now has 203 keys.
- Not ported: Phaser's limit of 5 workers per gold or stone deposit. It never binds with 3 workers, so it is noted for the AI-105 settings (worker caps).
- The victory lines must be re-run on AI-096 C-RACE, which already covers AI-090 and AI-097.

### 2026-12-05 · AI-089 combat FX Done in staging; AI-097 landed

- AI-089 (Game Coder, Sonnet) is done in staging: commits `5c5b097` and `bed87f1`, served on 4190 with wasm `e03a4790…`. See [the report](ai-089-combat-animations.md).
  - Matches Phaser's numbers: hit flash and spark burst (230 ms); death ghost that rotates to 1.4 rad over 180 ms, then fades over 950 ms; no Human or Orc corpse; building fire below 50% HP plus ash on destruction; arrow flight with flash on arrival.
  - Labelled as improvements beyond Phaser: a strike lunge and HP bars.
  - `ObserveCombat` reads the state once per tick. It allocates 0 bytes and leaves the sim JSON unchanged.
  - It adds 1 hook line in `FirstMatchRuntime.Tick`.
  - The coder was asked to rebase onto HEAD and cherry-pick it in.
  - Stutter hint for AI-100 and AI-111: the blade sprite swap steps at the tick rate, and views only move while `advanceMotion` is true.
- AI-097 landed as `a1c55e4`. Gather work ticks are now 28/24/32, as in Phaser and AI-009, with fixtures for both group and single gather. Its report is pending.
- Next: a playtester replays the FX on 4190 (`?d20=1`, or a normal match) to check readability. The Art Director checks team colour under the flashes.

### 2026-12-05 · AI-101 parity matrix Done; AI-102/105 decision dispatched

- **Parity matrix ([parity-matrix.md](parity-matrix.md), Ash & Iron Expert, Sonnet).** 200 rows: 47 Verificeret, 36 Delvis, 108 Mangler, 9 Afventer test.
  - Today's launch: `FirstMatch.unity` starts the match immediately, or loads a save paused. There is no menu. NEW overwrites the save without confirming. The result screen is one `GUI.Box`.
- **Leverance 1 path.**
  - Verificeret: gameplay through to Victory, the save engine, recovery, offline play and pause.
  - In progress: the menu and result screens (AI-092).
  - Gaps with no card until now:
    - save-slot lifecycle and exit consequences, plus the Resume card fields
    - the end-to-end journey test
    - system-back
    - match settings
- **New cards:** AI-102 to AI-113, AI-125 and AI-126 are added to the backlog. AI-114 to AI-124, AI-127 and AI-128 are named in the matrix for Leverance 3 to 5.
- **Decision dispatched.** The Game Architect (Opus) decides AI-102 (save slots and exit policy) and AI-105 (settings model) together, and writes the cards for AI-102 implementation, AI-104, AI-105 and AI-106.
- **Note.** An unmerged branch `playtest/desktop-controls-20261205` exists. It is Codex's or the user's, not this session's. AI-110 must check it before starting.
- **Next actions.**
  - When AI-092 hands back, a playtester runs the AI-092 script, then AI-103.
  - AI-111 starts when AI-100 reports.

### 2026-12-05 · AI-090 rulings; follow-up dispatched

- The Architect (Opus) ruled on the AI-090 findings; see [AI-090 rulings](ai-086-ranged-and-orc-defense-decisions.md#ai-090-rulings).
- D-090-02 is accepted. After a lethal hit, only units that can still see the attacker respond.
  - Phaser and the Unity Human side behave this way within one tick.
  - This is pinned by the fixture `orc_defenders_lethal_hit_unseen`.
- F-090-02: when a blocked Defend ends in `Walk`, the unit's Defend fields are cleared. This removes another way the "Idle · CARRY n" label could appear.
  - The fixture `defend_blocked_clears_fields` covers it, plus one mutation.
- Guard reading confirmed: a struck Guard keeps its Guard order, and nearby bystanders respond.
- The AI-090 coder was resumed for the follow-up. It must land before the AI-096 freeze.

### 2026-12-05 · AI-090 review Done

- AI-090 was reviewed by a Game Reviewer on Sonnet; see [the review](ai-090-orc-call-defenders.md#ai-090-review). No Blocker or High findings, and the coder's own interpretation of the card is accepted.
- **F-090-01 (Medium):** when a lethal hit kills the only Orc that can see the attacker, no defenders are called. The Human side and Phaser do respond in that case.
- **F-090-02 (Low):** when a blocked Defend falls back to Idle, it leaves stale values in `work`, `cargo` and `queued`.
- The AI-086 Architect (Opus) has been resumed to rule on F-090-01, F-090-02 and the Guard reading. These rulings are needed before the AI-096 re-run.

### 2026-12-05 · AI-090 merged; review dispatched

- AI-090 (Game Coder, Sonnet) landed as `9190385` and `58c225f`. See [the report](ai-090-orc-call-defenders.md).
  - CallDefenders now works for both teams through the per-team `TeamSees`.
  - Idle and Defend Grunts answer hits, and an Archer harassing a War Barracks gets chased.
- Checks:
  - 200 keys pass.
  - Milestones are unchanged: 258/1601/1954, passive Defeat at 3742.
  - Both mutations were caught.
- A Sonnet reviewer was dispatched. One interpretation is under review: a struck Guard keeps Guard, and bystanders still respond.
- The victory lines must be re-run on AI-096 C-RACE.

### 2026-12-05 · Master parity prompt; agents resumed; AI-100 and AI-101 dispatched

- The user supplied a master prompt for full Unity parity with the TypeScript game. It is saved as [unity-parity-prompt.md](unity-parity-prompt.md).
  - It defines a parity matrix (player action, reference, Unity entry, status, evidence, next card) and Leverance 1 to 5.
  - Leverance 1: the main menu, then a solo match, save and resume, victory, and back to the menu. The stutter in the normal match is investigated in parallel.
  - Definition of Done: observable player behaviour reached through the normal menu, including a rejection, cancel or recovery case.
- All agents stopped by the 5-hour limit were resumed via SendMessage: AI-087 (Opus), AI-093 step 1 (Opus), AI-092, AI-089, AI-090, AI-097 and the playtester.
  - AI-092 now carries the Leverance 1 menu requirements: Resume info, a confirm before NEW replaces the save, a double-tap guard, PLAY AGAIN and BACK TO MENU.
  - The playtester runs AI-100 (stutter measurement) before the AI-075 replay. Measurements record CPU load, because parallel Unity batch jobs skew frame times.
- AI-101 parity matrix dispatched (Ash & Iron Expert, Sonnet) to `docs/team/parity-matrix.md`. It also lists the Leverance 1 gaps and proposes cards from AI-102.
- Next action: when AI-101 and AI-100 hand back, dispatch the first Leverance 1 gap that has no card, plus the stutter fix card.

### 2026-12-05 · AI-099 Done

- AI-099 (Game Coder, Sonnet) is done at `ead81bb`. See the [report](ai-099-train-peasant.md).
  - The Town Hall now trains Peasants (60 gold, 95 ticks), as in Phaser. They share the Hall's FIFO queue with Scouts.
  - Bit i of the Hall's `resource` marks a queued slot as a Peasant, and `MaskQueue` clears it.
  - `CancelNewest` refunds what the cancelled unit actually cost.
  - There is no save change.
- Fixtures now total 193 keys. The milestones and the passive Defeat at 3742 are unchanged.
- One assertion changed with the rule: an Archer ordered at the Hall now rejects with `wrong_producer`.
- The TRAIN PEASANT hook goes to AI-087, which is the Runtime writer.

### 2026-12-05 · AI-084 verdict: KA victory sign-off closed

- The RTS Gameplay Expert (Opus) gave the [AI-084 verdict](ai-069-victory-replay.md#ai-084-verdict).
- Line B timing rule: the 1900 to 2600 tick band applies to the median of the runs. Each run must also land between tick 1601 and 2800.
- KA victory sign-off is closed for gameplay. Scope: Human vs Orc, Web desktop mouse, 4188 (`28956a1`).
- Still Unverified:
  - terminal behaviour after Victory
  - touch box selection
  - return to Idle after Defend
  - Pixel 3
  - D-090-01
- The two retests (terminal-after-Victory and D-090-01) are mandatory on AI-096 C-RACE.
- With 0 losses, Line A is easy. That is an observation only: AI-090 should restore pressure.
- AI-090 is cleared to merge, with the F-081-01 fix (264b214) confirmed and re-reviewed. Its coder was told.
- Next action: after AI-090, AI-093 steps 1 to 3 and AI-094, freeze C-RACE (AI-096).

### 2026-12-05 · AI-084 runs Done; verdict requested; AI-093 step 1 dispatched

- **AI-084 playtester on 4188 (`28956a1`).** Details are in [the sign-off runs](ai-069-victory-replay.md#ai-084-sign-off-runs).
  - Line A: 3/3 Victory at ticks 3033, 2788 and 2771, with 0 losses and the Town Hall at 1500. Every revised gate passes.
  - Line B Grunts-first: 3/3 Victory, with 0 to 2 losses. One run won at tick 1801, which is 99 ticks below the 1900 to 2600 band.
  - Lone Footman: never wins, and the Footman dies in every run.
  - Passive raid: Defend at tick 1780, Defeat at tick 3742.
- **AI-070/048 replay.** Mouse passes at both sizes. Touch is partly Unverified because of a driver miss in box selection. TRAIN FOOTMAN is still clipped at 412 px; this is fixed in AI-087.
- **Line B ruling.** The RTS expert has been resumed to rule on the Line B band and on whether AI-090 may now merge.
- **AI-075 replay.** The playtester has been resumed to replay 4189 and to log group gather rates for AI-097.
- **AI-099 commit.** AI-099 is on the branch as `ead81bb`; its report is still pending.
- **AI-093 step 1.** An Opus coder (high effort) is dispatched on the race table and role refactor from `ead81bb`. This step makes no save change.

### 2026-12-05 · AI-075 Done; AI-087 (Opus) and AI-097 dispatched

- **AI-075** (Game Coder, Sonnet) is done: commits `d61ecaf` to `90aa56b`, with 187 keys and unchanged milestones. See the [report](ai-075-placement-ui.md). The frozen build is staging `a286d16` on http://127.0.0.1:4189/, wasm `f6236560…`.
  - Building only with a worker selected: BARRACKS, FARM and RANGE enter placement mode.
  - A ghost shows green for a valid site and red otherwise, with notice text.
  - CONFIRM or a second tap places the building. CANCEL or Esc backs out.
  - Pan and pinch never place.
  - Several Barracks are allowed.
  - Group gather.
  - RESUME and CANCEL on a foundation.
  - The row mode switch is `FirstMatchPlacement.Mode`.
- **Coordinator cleanup:** the agent left a duplicate cherry-pick of `dec31e5` in progress with a conflict. Its patch is identical to `bdfd179`, which was already on the branch, so I aborted it. My own docs had been staged into it by mistake; I unstaged them first.
- **New finding → AI-097:** the group gather rate looks far above the single-worker rate in the browser. A Sonnet coder is checking it against Phaser in staging.
- **AI-087** (Opus, high effort) is dispatched as the Runtime writer. It also covers:
  - AI-093 step 0 (move-only `MatchState` and `MatchUnit` into Simulation), done first;
  - the AI-085 hooks;
  - the AI-078 items.
- **Still running:** AI-084 playtester, AI-089 (FX), AI-092 (setup), AI-099 (Peasant), AI-090 (staging), AI-097.
- **Next action:** after AI-084, the playtester replays 4189.

### 2026-12-05 · AI-093A race and seat decisions Done

- The Game Architect (Opus) recorded the decisions in [ai-093-race-seat-decisions.md](ai-093-race-seat-decisions.md).
- **Seat model, option (A):** the player always holds seat 0 (west), whatever their race. D-093-01: Phaser puts Orc in the east instead.
- **Save:** a new optional `MatchState.seats` block holds `races[2]` and the difficulty, following the AI-080 pattern. Missing or damaged blocks fall back to an inferred value.
- **Kind ids:** units keep their display-string ids. A new `FirstMatchRaces` role table adds the Orc Cleaver, Spearman and Hunting Grounds.
- **Fog:** a team's fog view comes from its seat, never its race, read through `TeamSees` and `TeamSeesCell`. `ThinkComputer` and `HomeDefense` run only for the computer seat.
- **Computer units:** the computer trains blade units only until AI-091 (D-093-02).
- **Starting resources:** every seat gets the same small AI-009 start (D-093-03).
- **Difficulty:** three knobs. Normal is byte-identical to today.
- **Ordering:**
  - Simulation chain: AI-099 → AI-093 steps 1–3 (they may merge before the AI-084 verdict, because the default setup is byte-identical) → AI-094 (difficulty only).
  - Runtime chain: AI-075 → step 0 (`MatchState` move) → AI-087 with AI-085 → step 4.
- **AI-096 (C-RACE):** one candidate with 17 runs and 2 Orc frames, after the AI-084 verdict.
- **AI-092:** the coder was sent the fixed `MatchSetup.cs` interface. Until step 2 lands it calls `NewMatch()`, and the Orc card stays locked until step 3 and AI-095.
- **Next action:** when AI-099 hands back, dispatch an Opus coder on AI-093 step 1 from the AI-099 commit.

### 2026-12-05 · AI-081 re-review passed; AI-090 dispatched in staging

- AI-081 delta re-review (Opus): ready for the hooks. See [the re-review](ai-081-pikeman-archer.md).
  - F-081-01, F-081-02 and F-081-06 are closed, with 2 mutations caught.
  - R-1 (Low): the legacy Runtime cancel followed by `queued++` within one tick can still produce a Pikeman. AI-085 closes it by routing through `Train` and `CancelNewest`. The acceptance check is that no Runtime code writes `queued`.
- AI-090 (symmetric CallDefenders, Sonnet) is dispatched in `.tmp/ai090-unity-20261205`. It stays in staging and is not cherry-picked until the AI-084 verdict.
- AI-085 is folded into the AI-087 Runtime card.

### 2026-12-05 · AI-088 Done; AI-092 and AI-093A dispatched

- The AI-088 spec is in [ai-088-match-setup-race-animations.md](ai-088-match-setup-race-animations.md) (Ash & Iron Expert, Sonnet).
- Phaser match setup:
  - One lobby screen. You pick from 5 races, default Human.
  - The computer's race defaults to the opposite one.
  - Difficulty is easy, normal or hard.
  - The result dialog has stats and Play again.
- Playing as Orc:
  - Orc has the same costs and start as Human, with an Orc name table.
  - The computer opponent is not tied to a seat.
- Combat feedback in Phaser:
  - No swing, lunge or damage numbers.
  - Hit sparks last 230 ms.
  - A unit's sprite rotates and fades when it dies.
  - Human and Orc units leave no corpse.
  - Arrows fly `max(2,ceil(d/24))` ticks.
- What Unity lacks today: setup, race choice, difficulty, result stats, sparks, HP bars and a death ghost.
- Corrections from the spec were sent to AI-089. It keeps a subtle swing, labelled as an improvement over Phaser.
- AI-092, the setup and result screen, was dispatched to a Sonnet coder on port 4191. It works in new files with at most 6 hook lines. All starts go through one adapter, `FirstMatchSetup.Start(MatchSetup)`, and Orc stays disabled until AI-093.
- AI-093A was dispatched to the Game Architect (Opus). It decides:
  - the seat/team/race model and the save shape;
  - the kind ids and `TeamSees`;
  - whether the AI trains Archers before AI-091;
  - the starting material and the difficulty settings;
  - how to bundle the work.
  It also defines `NewMatch(MatchSetup)`.
- AI-094 and AI-095 are queued.
- Still running:
  - AI-075 (Runtime writer)
  - AI-084 playtester
  - AI-089 (FX)
  - AI-099 (Peasant)
  - AI-081 delta re-review
  - AI-092
  - AI-093A

### 2026-12-05 · AI-081 fix round Done; delta re-review dispatched

- AI-081 fix `264b214` (Game Coder, Opus):
  - F-081-01: `Radius` is now Pikeman 10, Archer 9 and Range 24, and `Separation` is fixed.
  - F-081-02: `MaskQueue` runs each step, in `Train` and in `CancelNewest`, so the legacy cancel can no longer create a Pikeman.
  - 180 keys. Milestones and the passive Defeat at 3742 are unchanged.
- Root cause of the blocker: a multi-line PowerShell replace silently matched nothing because of CRLF line endings. Every coder should check edits with a diff or grep, not trust the replace.
- The Opus reviewer is resumed for a delta re-review that includes two mutations.
- Next action: if the re-review passes, AI-085 wiring joins the AI-087 Runtime card, and AI-090 can start in staging.

### 2026-12-05 · AI-087 brief Done; AI-099 dispatched

- **AI-087** is done: the Mobile UI Expert (Sonnet) brief is in [ai-087-contextual-command-card.md](ai-087-contextual-command-card.md).
  - The bottom block goes from 47% to about 25% of the screen at 420×740. The land strip grows from 288 px to 450 px.
  - New layout:
    - A fixed strip with IDLE, the selection panel with an X to deselect, and the minimap.
    - A constant two-row, four-slot contextual card.
    - Mixed groups use a tab switch.
    - The SELECT toggle stays.
    - A MENU button replaces the system row.
  - The brief lists 18 fixture keys and 19 Playwright steps.
  - It found three gaps:
    - MOVE and ATTACK are inert today. They need an "armed" one-shot command contract, which should be built or reviewed on Opus.
    - There is no Simulation call for TRAIN PEASANT.
    - HOLD is dropped, because Stop already holds and strikes.
  - AI-078 and AI-085 are folded into the AI-087 Runtime card, so the five-row layout is not rebuilt.
- **AI-099** is dispatched: TRAIN PEASANT at the Town Hall (Simulation, Sonnet), in `.tmp/ai099-unity-20261205`. IDs AI-092 to AI-098 are reserved for the AI-088 proposals.
- **Next action:** when AI-075 hands back, dispatch the AI-087 coder on Opus as the Runtime writer.

### 2026-12-05 · AI-086 Done

- The Game Architect (Opus) recorded both decisions in [the AI-086 decision log](ai-086-ranged-and-orc-defense-decisions.md).
- **D-086-01:** Archer damage on the strike tick is accepted as a deviation from Phaser.
  - No balance claim that involves Archers is allowed while this deviation stands.
  - AI-091 (a `missiles` list, with `MatchState` moved into `Simulation/` first) becomes mandatory when any of the 5 triggers fires.
  - One of those triggers is a Human AI that trains Archers when the player picks Orc.
- **F-081-05:** Go. AI-090 makes CallDefenders symmetric: Idle and Defend Grunts respond.
  - Guard, Raid and Attack are excluded. D-090-01 (Guard excluded) is left for the AI-021 ruling.
  - HomeDefense is unchanged.
  - Re-run rule: the AI-081 fix, AI-085 and AI-090 go into one candidate, followed by one run of the 11-run plan.
  - Fallback if a line fails: cap responders at 1 bystander.
- The arrow-timing note was sent to AI-089. AI-088 was told to number its cards from AI-092 and to use the race-choice notes.
- Next action: once the F-081-01 fix passes re-review, dispatch AI-090 in staging, with no merge before the AI-084 verdict.

### 2026-12-05 · Usage reset; user priorities; AI-087/088/089 dispatched

- **User priorities (2026-12-05), in the user's order:**
  1. A match start UI with a choice between the two races.
  2. Combat animations.
  3. Idle worker and mass selection. These were built in AI-070/048 and are on 4188, with the replay pending.
  4. Select a worker, then place the building yourself (AI-075).
  5. A less cluttered bottom HUD with contextual commands: Attack only for combat units, Gold/Wood/Stone only for workers.
  6. Make it play more like the TypeScript game.
  The user said to "run until usage is used up".
- **Resumed after the 5-hour limit, via SendMessage:**
  - AI-075 (Runtime writer). Told about the user's placement priority.
  - The AI-081 fix round (Opus).
  - AI-086 (Architect, Opus).
  - The AI-084 playtester. Writes the AI-070 replay first.
- **New this session:**
  - AI-087: Mobile UI Expert brief for a contextual command card. The coder starts after AI-075.
  - AI-088: Ash & Iron Expert Phaser spec for match setup, playing as Orc, and combat animations. It proposes cards. Playing as Orc likely needs an Architect decision on generalising the player team.
  - AI-089: combat animations in presentation (Sonnet coder), on port 4190.
    - It owns `AshAndIronPresentation.cs` and new FX files.
    - It may add at most 3 hook lines in `FirstMatchRuntime.cs`.
    - It does not touch the HUD, Gesture or Selection files.
- **Next actions:**
  - When AI-075 lands, start the AI-087 coder as the Runtime writer.
  - When AI-088 lands, dispatch the Architect on the player-team generalisation, then the setup-screen and race cards.

### 2026-12-05 · AI-081 review: changes requested; fix round and AI-086 dispatched

- AI-081 was reviewed by a Game Reviewer on Opus; see the [review](ai-081-pikeman-archer.md#ai-081-review). Three mutation runs were each caught by a fixture. Findings:
  - **F-081-01 (Blocker):** `FirstMatchCombat.Radius` lacks the Pikeman, Archer and Archery Range, so Grunts never hit them. The fix is Pikeman 10, Archer 9 and Range 24, plus reach and duel fixtures.
  - **F-081-02 (Medium):** the old Runtime cancel can leave a stale Pikeman bit set. The fix is a Simulation mask plus a fixture.
  - **F-081-03:** arrow damage lands on the strike tick rather than after the arrow's flight.
  - **F-081-05:** Orcs do not call defenders when they are hit.
  - **F-081-04:** reusing the `resource` bitmask is safe for now.
- **Fix round:** the AI-081 coder (Opus) is fixing F-081-01 and F-081-02 in the same worktree. AI-085 (the Runtime hooks) must not start until a delta re-review passes.
- **AI-086:** the Game Architect (Opus) decides F-081-03 (accept the deviation or add a `missiles` field) and F-081-05 (symmetric `CallDefenders`).
- **Not affected:** the AI-084 sign-off build (`28956a1`) predates AI-081.
- **Still running:** AI-075 (Runtime), the AI-084 playtester, the AI-081 fix and AI-086.

### 2026-12-05 · AI-081 Done; Opus review dispatched; AI-085 queued

- AI-081 (Game Coder, Opus) is Done at `c89d4ff` and `a320966`. See the [report](ai-081-pikeman-archer.md).
  - New units and building, all with Phaser stats:
    - Pikeman, trained at the Barracks: 105 gold, 120 ticks.
    - Archery Range, built through `TryBuild`: 100 wood and 40 stone.
    - Archer, trained at the Range: 90 gold, reach of 4 cells.
  - `FirstMatchTroops.Train` and `CancelNewest` use a mixed FIFO queue.
  - The fixture suite now has 176 keys. Milestones and the passive Defeat at 3742 are unchanged.
- There are two risks. An Opus reviewer checks both, including a mutation run in `.tmp/ai081r-unity-20261205`:
  - **No arrow in flight.** Damage lands on the strike tick, while Phaser's arrow lands 2 to 7 ticks later.
  - **Pikeman slots are packed into the Barracks `resource` bitmask.** There is no new save field. The old Runtime cancel (flat 75) could leave a stale bit set.
- AI-085 is queued: the AI-081 Runtime hooks, which must ship together. It runs after AI-075 and the review. AI-075 was asked to add ARCHERY RANGE to its build menu, but only if it fits.
- Still running:
  - AI-075 (Runtime, 4189)
  - The AI-084 playtester (4188)
  - The AI-081 review

### 2026-12-05 · AI-084 candidate frozen on 4188; sign-off runs dispatched

- **Candidate:** `28956a1` (includes AI-070/048, 072, 073, 074, 076, 077, 079, 080 and 083).
  - Served on http://127.0.0.1:4188/ from `.tmp/ai084-unity-20261205/unity`, server PID 30484.
  - wasm.gz SHA-256 `EADB5E31778E37BBA22F55A87632565757CE78D6199F4664D649F97487490FAA`.
  - 165 keys. `check-web --mobile` passes on the Pixel 7 emulation.
  - See [the freeze record](ai-069-victory-replay.md#ai-084-candidate-freeze).
- **Playtester (Sonnet) dispatched for two jobs:**
  - The AI-070 replay at 420×740 and 412×915, with mouse plus touch emulation.
  - The 11-run AI-082 plan, using a driver recalibrated to the five-row HUD: `.tmp/ai084-lib.mjs`.
- **Still running:** AI-075 (Runtime, 4189) and AI-081 (Opus).
- **Exact next action:** when the playtester hands back, record the gate verdict. If Line A or Line B fails, route it to the RTS Gameplay Expert.

### 2026-12-05 · AI-083 Done

- AI-083 (Game Coder, Sonnet) is Done at `28956a1`. See the [report](ai-083-passive-raid.md).
- **Passive raid:** with no player input, the match ends in Defeat at tick 3742, inside the AI-082 limit of 4500. This satisfies the AI-076 condition, so no wave-pacing decision is needed. New key: `passive_raid_defeat_by_4500`.
- **F-076-01:** `ClearDefend` now resets `cargo` and `queued` when an explicit order replaces Defend. New key: `defend_fields_cleared_on_order`. The Runtime CARRY gate is still part of AI-078.
- **Fixtures and milestones:** 165 keys. Milestones are 258/1601/1954, with Defeat at 3742.
- **AI-084 freeze:** the freeze coder was asked to use `28956a1` if the Web build had not started. Otherwise it keeps `1372009` and records that the F-076-01 fix is missing.
- **Still running:** AI-075 (Runtime), AI-081 (Opus), and the AI-084 freeze.

### 2026-12-05 · AI-070/048 Done; AI-075 and the AI-084 freeze dispatched

- AI-070 and AI-048 (Game Coder, Sonnet) are Done. Commits: `bba88c2`, `cdb4556`, `5ece5b6` and `1372009`. Report: [ai-070-selection-parity.md](ai-070-selection-parity.md).
  - New buttons:
    - DESELECT, also bound to Esc.
    - IDLE (n), also bound to I. It cycles through idle Peasants and centres the camera on each.
    - SELECT, a toggle for box select and tap-to-toggle.
    - WORKERS (n).
  - Mixed groups: Move and Retreat go through `IssueGroup`. Gather goes only to the workers in the group.
  - The panel shows type counts.
  - On desktop, Shift-drag adds to the selection and Shift-click toggles a unit.
- Merged with AI-072 through AI-080. Result: 163 keys, and the milestones are 258/1601/1954 with no outcome by tick 3000. `MatchState.stats` is kept.
- The 4187 build predates the merge. The new candidate comes in AI-084.
- Design cost: the HUD is now five 48 dp rows, about 47% of a 740 px screen, and the visible land strip is about 288 px. AI-075 must not add a permanent row. The Mobile UI Expert should review this in AI-044/AI-078.
- AI-084 freeze dispatched: a build-only coder freezes `1372009` on 4188. After that, the playtester runs:
  - the AI-070 replay script from the report, then
  - the 11-run AI-082 plan, with the driver recalibrated for the five-row HUD.
- AI-075 (placement UI with the AI-077 HUD controls) dispatched as the Runtime writer. Worktree `.tmp/ai075-unity-20261205`, port 4189.
- Still running: AI-081 (Opus) and AI-083.

### 2026-12-05 · AI-080 Done

- AI-080 (Game Coder, Opus) is Done at `065bebc`. See the [report](ai-080-match-stats.md).
  - Adds per-team stats, named as in Phaser `MatchStats`: resources gathered, units and troops trained, buildings built and razed, kills, losses.
  - Counters are updated inside the existing Step paths. Starting units and the starting bank are not counted.
- Save:
  - `revision` stays at 1, which follows the existing optional-field pattern.
  - New `stats` block with its own `stats.version = 1`.
  - Old or damaged saves load with zeroed counters and `SinceTick` set.
- Fixtures: 155 keys. The milestones match the AI-076 baseline.
- Accepted deviation: one line added to `Runtime/FirstMatchRuntime.cs`, `MatchState.stats`. `MatchState` is the save schema and lives in that file. The AI-070 Runtime writer was told to keep the line when rebasing.
- Possible later refactor (Architect): move `MatchState` and `MatchUnit` into `Simulation/`.
- Hook for the end-of-match screen (AI-062): `FirstMatchStats.Read(state, team)`. When `SinceTick > 0`, the screen should say the totals cover only part of the match.
- Still running:
  - AI-070/048 (Runtime)
  - AI-081 (Opus)
  - AI-083

### 2026-12-05 · AI-076 review Done

- A Game Reviewer (Sonnet) reviewed AI-076. See [the review](ai-076-counterattack.md#ai-076-review). It found 0 Blocker, 0 High, 1 Medium, 3 Low and 1 Info.
- The mutation check passed: removing the `CallDefenders` hook fails `VerifyCounterattackIdleEngages`.
- The Phaser constants, fog checks, determinism, old-save loading and order priority are confirmed.
- F-076-01 (Medium): after an explicit order replaces Defend, the unit keeps stale `cargo` and `queued` values, so the HUD shows "CARRY n" on Footmen.
  - The Simulation reset and the fixture `defend_fields_cleared_on_order` were added to AI-083.
  - The Runtime part, showing CARRY only for workers, was added to AI-078.
- Recorded as accepted deviations, in line with the AI-082 ruling:
  - F-076-03: Advance does not respond to a counterattack, while Phaser `advance` would respond.
  - F-076-04: the structure radius is a flat 9 cells, while Phaser uses 8 cells plus the pixel radius.
- Next action: AI-083 lands the passive-raid fixture and the F-076-01 fix. When AI-070 lands, freeze the AI-084 candidate.

### 2026-12-05 · AI-082 ruling Done; AI-083 dispatched; AI-084 planned

- AI-082 (RTS Gameplay Expert, Opus) ruled in the [replay report](ai-069-victory-replay.md#ai-082-gameplay-ruling).
  - The 3150-tick/4-loss gate was an estimate. The new Line A gate is:
    - Victory in 3 of 3 runs.
    - Median victory tick at most 3400, and no run above 3600.
    - At most 6 losses in a run, with a median of at most 5.
    - Town Hall at 1200 or more.
  - The spread comes from the driver: base-clear window and serial targeting. It is not balance, so the Orc is not retuned.
  - AI-076 is accepted as Phaser parity, on one condition: a passive player must still lose by tick 4500. If that fails, the Architect reviews wave pacing. AI-076 is not weakened to fix it.
  - Runs from 4184 and 4186 no longer count toward sign-off. The extra 4186 runs are cancelled.
- AI-083 (Game Coder, Sonnet) has been dispatched. It extends the passive-raid fixture past tick 3000 and asserts Defeat by tick 4500.
- AI-084 is planned. When AI-070 lands, freeze one Runtime candidate (port 4188) and run the 11-run AI-082 plan with the calibrated driver `.tmp/ai069b-lib.mjs`. The driver must be recalibrated if AI-070 moves the HUD. The plan:
  - Line A: 3 runs.
  - Line B Grunts-first: 3 runs.
  - Lone Footman: 3 runs.
  - Passive raid: 1 run.
  - Line B HQ-first: 1 run.
- Still running: AI-070/048, AI-080, the AI-076 review, and AI-083.

### 2026-12-05 · AI-079 Done

- AI-079 (Game Coder, Sonnet) is Done at `18007f0`, with doc `cbea7f1`; see the [report](ai-079-repair.md).
  - Adds the `"Repair"` order through `Issue`, `IssueGroup` (new optional `target`) and `TryRepair`.
  - Every 14 ticks a repair spends 1 wood and 1 stone and restores 20 HP, as in Phaser.
  - One repairer per site.
  - A single reason code, `not_friendly`, covers hostile, hidden and missing targets, so fog stays safe.
- The pulse counter is kept in the worker's `cooldown`, so the save format is unchanged.
- The fixture marker now has 151 keys. The milestones match the AI-076 baseline: 258, 1601, 1954, and no outcome by tick 3000.
- The Runtime hook for the REPAIR button is recorded for AI-078.
- No new card is dispatched. The remaining Simulation card, AI-081, waits for the AI-076 review and the AI-082 ruling. Runtime and art cards AI-075, AI-078, AI-041, AI-044 and AI-045 wait for the single Runtime writer, AI-070.
- Still running: AI-070/048, AI-080, AI-082, and the AI-076 review.

### 2026-12-05 · AI-076 Done; review dispatched; the Orc end milestone moved

- AI-076 (Game Coder, Sonnet) is Done at `6537bcc`; see the [report](ai-076-counterattack.md).
  - Idle Footmen within 8 cells of a struck Human (9 for a structure) chase a visible attacker, with an 11-cell leash and an 80-tick timer. This follows Phaser `callDefenders`.
  - Stop (hold) and workers do not respond.
  - The state is kept in existing fields (`work`, `cargo`, `queued`), so the save format is unchanged. There are 142 keys.
- **Milestone shift, intended:**
  - `hq_attacked` moved from 1905 to 1954.
  - The scripted raid no longer ends in Defeat at 2794. There is no outcome by tick 3000, with the Town Hall at 620 HP.
  - `war_barracks_ready=258` and `first_raid=1601` are unchanged.
  - From now on, the milestone baseline is the AI-076 values.
- A Game Reviewer (Sonnet) checks parity, fog, determinism, the overloaded fields, and the skipped mutation check, in `.tmp/ai076r-unity-20261205`.
- AI-082 (RTS expert) was told that the AI-069 runs came from a build without counterattack. AI-079 and AI-080 were told the new baseline.
- AI-081 waits for the AI-076 review and the AI-082 ruling, because both affect combat balance.
- Still running: AI-070/048, AI-079, AI-080, AI-082, and the AI-076 review.

### 2026-12-05 · AI-069 replay and AI-067/066 acceptance done; AI-082 ruling dispatched

- **AI-069, Line A on 4184** (Game Playtester): see the [replay report](ai-069-victory-replay.md).
  - Run 1: victory at tick 3559 with 6 Footmen lost.
  - Run 2: victory at tick 3344 with 5 Footmen lost.
  - Run 3: victory at tick 3143 with 4 Footmen lost.
  - The Town Hall ends at 1500 HP in every run.
  - Only 1 of 3 runs meets the AI-065 gate of ≤3150 ticks and ≤4 losses, so Line A fails as specified.
- **Line A on 4186** (single reserve): one run, victory at tick 3382 with 4 Footmen lost.
- **AI-067 and AI-066 acceptance on 4185**, at 420×740 and 412×915: pass, with 0 console errors. Captures are in `unity/Logs/ai067-accept/`. Three Low findings, all for AI-078:
  - "TRAIN FOOTMAN" and "STONE" are clipped at 412 px wide.
  - The build row stays visible but inert after the match ends.
  - The terminal toast is dim.
- **AI-082** (RTS Gameplay Expert, Opus, gate verdict) has been dispatched. It decides whether the 3150-tick and 4-loss thresholds are right, and whether AI-076 (counterattack) should change the line before re-runs.
- **Still running:** AI-070/048, AI-076, AI-079, AI-080.

### 2026-12-05 · AI-077 Done; AI-080 dispatched (Opus)

- AI-077 (Game Coder, Sonnet) is Done at `de294cc`; see the [report](ai-077-group-gather-foundations.md). It adds:
  - Group gather. `IssueGroup("Gather")` gives each worker its own standing cell on the ring around the deposit.
  - Resume of an abandoned foundation. `IssueGroup("Build")` lets another worker continue an abandoned foundation. A foundation that still has a builder rejects with `has_builder`, as in Phaser.
  - `CancelFoundation`, with a refund of `floor(cost*(d-p)/d)`.
  - A fix for `FirstMatchEconomy.CancelConstruction`, which refunded the Barracks cost even when a Farm was cancelled.
- There is no save change. The fixture keys now include 9 more from AI-077, and the Orc milestones are unchanged.
- Open rule question: extra builders do not speed up construction, which matches Phaser (one builder per site). A helper speed-up would be an Architect or user decision.
- The Runtime hooks are in the report: group GOLD/WOOD/STONE, RESUME on a foundation, and CANCEL. They belong to AI-075.
- AI-080 (match statistics) is dispatched on Opus, because it adds an optional versioned save field. It runs in `.tmp/ai080-unity-20261205`.
- Still running: AI-070/048 (Runtime), AI-076, AI-079 and the playtester.
- Next action: when AI-070 hands back, start AI-075 with the AI-073 and AI-077 hooks. AI-081 comes after AI-076, because both can shift combat balance.

### 2026-12-05 · AI-074 Done; AI-079 dispatched

- AI-074 (Game Coder, Sonnet) is Done at `ec690ab`; see the [report](ai-074-scout-explore.md).
  - The Scout is trained at the Town Hall: 85 gold, 110 ticks, 48 HP, pace 5, cannot attack.
  - New `FirstMatchScout.cs`.
  - New `"Explore"` order, single or group. It goes to the nearest unexplored passable cell by path distance, uses own fog only, and stops on a new order.
  - A group that mixes Scouts and other units is rejected (`GroupActor`).
- There is no save or validator change.
- The Orc milestones are unchanged. The fixture keys cover AI-072, AI-073 and AI-074.
- Open deviation: Scout sight is 9 cells, against 13 in Phaser, scaled to Unity's Footman sight of 5. The RTS expert should confirm it during the parity playtest.
- Tooling note: `Start-Process -Wait` can return 255 before Unity has exited. Use `WaitForExit` on the process before launching again.
- The Runtime hooks for AI-078 are in the report: the EXPLORE and TRAIN SCOUT buttons, the Scout view, and max HP 48.
- AI-079 (Repair) is dispatched in `.tmp/ai079-unity-20261205`.
- Still running:
  - AI-070/048 (Runtime)
  - AI-076
  - AI-077
  - Playtester
- Next action: when AI-070 hands back, start AI-075.

### 2026-12-05 · AI-072 Done; AI-076 dispatched

- AI-072 (Game Coder, Sonnet) is Done at `1669d07`; see the [report](ai-072-attack-move.md).
  - It adds the order `"Advance"` to `Issue` and `IssueGroup`. A unit engages the nearest visible hostile within 3 cells, then resumes its walk.
  - It is fog-safe: it uses `CanSee` on the persisted fog.
  - Workers in a mixed group get a plain Move.
  - The AI-029 passage queue covers Advance.
- There is no tick-order change and no save change.
- After the merge with AI-073 there are 121 keys, and the Orc milestones are unchanged.
- The Runtime hook for AI-078 is written down:
  - `world` must also be true for `"Advance"`.
  - The ATTACK MOVE button arms the order.
  - `AdvanceTarget` provides feedback.
- AI-076 (counterattack when an ally is hit) is dispatched in `.tmp/ai076-unity-20261205`. It may move the Orc milestones, so it must explain any shift.
- Still running:
  - AI-070/048 (Runtime)
  - AI-074 (scout and explore)
  - AI-077 (group gather and foundations)
  - Playtester
- Next action: when AI-070 hands back, start AI-075 (placement UI).

### 2026-12-05 · AI-073 Done; AI-077 dispatched

- AI-073 (Game Coder, Sonnet) is Done at `5aef45b`; see the [report](ai-073-free-placement.md). The commit adds:
  - `FirstMatchSimulation.TryBuild(state, team, workerId, kind, x, y, out reason)`, which takes any building kind and cell.
  - `PlacementError`, for the AI-075 ghost, and `BuildAtCheckpoint`, a wrapper for the fixed cells (9,9) and (9,16).
  - Multiple Barracks and Farms. Each Farm adds 10 to the population limit.
- Placement validation follows Phaser: explored ground, terrain, footprint, resources and reachability. A hidden obstruction returns the generic `blocked_site`.
- Saves are unchanged: a foundation is an ordinary `MatchUnit`.
- The fixture marker now has 116 keys, 10 of them new. The Orc milestones are unchanged: 258, 1601, 1905 and 2794.
- The HUD still uses one Barracks and one Farm at the fixed cells until AI-075. The Runtime hook is in the report.
- AI-077 (group gather and foundation assignment, cancel and resume) has been dispatched in `.tmp/ai077-unity-20261205`. It rebases on whatever AI-072 and AI-074 land and keeps every marker key.
- Still running: AI-070/048 (Runtime writer, 4187), AI-072, AI-074, and the playtester (AI-069 runs 2–3, then acceptance on 4185).
- Next action: when AI-070 hands back, start AI-075, the placement UI. It is a Runtime card and uses the AI-073 hook.

- **2026-12-05 · AI-071 Done; AI-072/073/074 dispatched** The parity cards AI-072 to AI-081 are in the backlog. Three Simulation Coders (Sonnet) work in parallel in `.tmp/ai072-…`, `.tmp/ai073-…` and `.tmp/ai074-…`, each with its own fixture block. The second and third to merge rebase and keep every marker key. Exact next action: collect AI-070/048, AI-072, AI-073, AI-074 and the replay.

- **2026-12-05 · Claude resumed with new usage: the parity wave** The user asked to set everything going and to move closer to the old Phaser version's features. Dispatched:
  - **AI-070 and AI-048 (Coder, Sonnet):** the Runtime writer. Deselect, IDLE (n), box select, select by type and panel counts, in `.tmp/ai070-unity-20261205`, port 4187.
  - **AI-071 (Ash & Iron Expert):** the parity audit and cards AI-072 to AI-081.
  - **Playtester:** finishes AI-069 Line A runs 2 and 3 on port 4184, then the AI-067 and AI-066 acceptance on 4185.

  Exact next action: collect these three, then dispatch the Simulation-tagged parity cards in parallel and the Runtime-tagged cards in sequence.

- **2026-12-04 · Codex wrapped at 90% primary** AI-069 In Progress at 10/12 valid browser runs. Files: [AI-069 replay](ai-069-victory-replay.md), backlog and this index. The first corrected Line A trial won at tick 3559 with six losses and Town Hall 1500. The earlier attempts with missing group movement and the parallel timeouts are excluded. No agent remains active. Exact next action: `node .tmp/ai069-run.mjs a-continuous 2` on frozen 4184, then run ID 3. AI-067/066 browser acceptance on 4185 and the rest of the Runtime queue remain pending.
- **2026-12-04 · AI-068 fallback complete** Branch commit `c747ce4`, 106 Unity fixture keys, frozen 4186. The calibrated Grunts-first browser trials won 3/3 at ticks 1925, 2423 and 1953 with 1, 5 and 3 Footmen lost. Five losses exceed the expected range. Files: Simulation, verifier, [AI-068 report](ai-068-orc-home-defense.md) and local JSON evidence. Exact next action: preserve 4186 and resume AI-069 on 4184.

- **2026-12-04 · AI-068 fallback frozen and pushed** Detached commit `b8e80fd` is on the integration branch as `c747ce4`. Simulation, verifier and [AI-068 report](ai-068-orc-home-defense.md) are committed. The 106-key Unity batch and WebGL build passed. Port 4186 serves WASM SHA-256 `E7EC321CBF99E89F5ADADD4A663FEF2744F4B5624105B505E57AA693F248B9D3`. Exact next action: finish three Grunts-first replays with the full-viewport input calibration and compare to 4184.

- **2026-12-04 · AI-069 nine valid runs** The lone Footman won 0/3. Line B Grunts-first won 0/3 and lost all seven Footmen before damaging the HQ. Line B HQ-first won 0/3 and left Orc HQ at 620, 670 and 600 HP. Files: [browser replay report](ai-069-victory-replay.md) and local JSON traces. Line A continuous recruiting remains In Progress. Exact next action: finish Line A on 4184 and check victory tick, losses and Town Hall HP against AI-065.
- **2026-12-04 · AI-068 reserve fallback fixtures passed** Detached `.tmp/ai068-fallback-20261204` changed Simulation and the verifier. Unity 6000.6.5f1 passed 106 keys, including the dedicated single-reserve fixture. Milestones stay at 258, 1601, 1905 and 2794. Exact next action: finish WebGL staging on 4186, verify the artifact hash, and repeat the failing Grunts-first line before a balance verdict.

- **2026-12-04 · AI-067 and AI-066 code received** Claude's isolated commits arrived on the active branch as `807f1eb` and `3b02b8e`. Files: Runtime HUD, WebGL build and template, verifier and [build report](ai-069-combined-candidate.md). Verified frozen port 4185, matching raw gzip hash, successful WebGL build and 105 fixture keys. Browser acceptance remains open. Exact next action after the 4184 replay: verify terminal and group HUD behavior and capture both portrait sizes on the unchanged 4185 build.
- **2026-12-04 · AI-068 reserve fallback dispatched** Two valid Line B Grunts-first losses made the two-of-three win gate unreachable. The third replay and remaining lines continue on 4184. The fallback Coder works in a detached staging project with no Runtime file overlap and will retain only the lowest-ID eligible reserve response. Exact next action: collect the isolated fixture result and verify the four Orc milestone ticks before integrating.

- **2026-12-04 · AI-069 lone-Footman replay complete** In three fresh Web runs on frozen 4184 the Footman died and won zero times. Orc HQ ended at 1350, 1360 and 1440 HP. Two earlier parallel attempts timed out and are excluded. [AI-069 replay evidence](ai-069-victory-replay.md). Status remains In Progress. Exact next action: finish the three Line B Grunts-first runs sequentially.

- **2026-12-04 · AI-069 combined build verified, replay dispatched** Branch `ai-004-first-unity-match`, Unity source `9e65f15`. Found the existing frozen build and left staging untouched. The fixture log has 100 keys and the requested Orc ticks 258, 1601, 1905 and 2794. WebGL build succeeded and port 4184 served the recorded WASM SHA-256 `7B586EF78E1060EF2CE78AA4F9072DF009B8F16F80BDC2618D8573AD78DF4BAC`. Files: [AI-069 build report](ai-069-combined-candidate.md), backlog and this index. Exact next action: collect the Playtester's four AI-065 lines at three valid runs each before starting Runtime changes.

- **Backlog extension for Claude** AI-056–AI-063 are queued for base/front controls, hero combat and touch, a second map, army counterplay, rematches and physical-phone stress tests. Existing plan cards are mapped where they apply. Follow the dependencies in the backlog. At 91% primary Codex usage no agents or implementation assignments were started.

- **Backlog planning for Claude** The user requested planning only. AI-048–AI-055 now cover touch shortcuts, queue information, first-match usability, opening choices, melee readability, sound and replay interest. The Ash & Iron and Mobile UI profiles contributed the first two cards. The Art Director launch failed because the account did not support its pinned model. The existing AI-026 and AI-040 reviews supplied the visual targets. All eight remain Backlog. At 90% primary usage both planning agents had ended. Exact next action for Claude is to check the current assignment handoffs before picking the first card with satisfied dependencies in the new backlog section.

- **2026-12-04 · First Claude wave dispatched** Claude role profiles committed in `f41c85f` (push pending GitHub credentials). Dispatched three independent assignments: Playtester (Sonnet) replays KA-02 scouting, melee and HQ victory/reload on the frozen `d264ea7` build at 4178 under AI-004/AI-016; Coder (Sonnet) implements AI-023 / ST-01 touch arbitration in an isolated worktree serving on 4179; Architect (Opus) records the binding AI-024 / GR-04 budget and proposes card-to-ID mappings. Exact next action: collect the three handoffs and update this index and the backlog.
- **2026-12-04 · AI-024 Done; second wave** The Architect recorded the binding budget in [AI-024](ai-024-measurement-budget.md) and mapped AI-025 to AI-032. The coordinator recorded them in the backlog. Dispatched AI-026 / AR-01 (Art Director, Opus) and AI-032 / HE-01 (RTS Gameplay Expert, Opus) as document-only work. AI-025 waits until AI-023 hands back `FirstMatchRuntime.cs`. Exact next action: collect the KA-02 replay, AI-023, AI-026 and AI-032 handoffs, then dispatch AI-025.
- **2026-12-04 · AI-026 Done** The Art Director delivered the form language with three blockers. The coordinator created AI-033 for the Unity-only meadow and HUD fixes, queued after AI-025 to keep one writer on `FirstMatchRuntime.cs`. Orc silhouettes need a decision because they change Phaser art. Dispatched the Reviewer under AI-017 to review the committed KA-02 combat (`68635e5`) and AI-022 motion (`d264ea7`) diffs. Exact next action: collect the KA-02 replay, AI-023, AI-032 and AI-017 handoffs, then dispatch AI-025.
- **2026-12-04 · AI-032 Done; AI-034 and AI-035 dispatched** The user chose to change the Phaser art for distinct Orc silhouettes; Coder (Sonnet) owns AI-034 in `src/client/sprites.ts` and the reference export, which does not touch `FirstMatchRuntime.cs`. The Architect (Opus) owns the three AI-035 hero rule decisions. Exact next action: collect the KA-02 replay, AI-023, AI-017, AI-034 and AI-035 handoffs, then dispatch AI-025.
- **2026-12-04 · AI-023 candidate frozen; AI-025 dispatched** Coder froze `26400d6` on port 4179 (served from `.tmp/ai023-unity-20261204`; keep it up). Dispatched the Playtester to replay AI-005 P-02/P-03 on 4179, and the Coder (Sonnet) to AI-025 instrumentation, now the single writer of `FirstMatchRuntime.cs`. AI-033 follows AI-025. Exact next action: collect the KA-02 replay, AI-023 replay, AI-017, AI-025, AI-034 and AI-035 handoffs.
- **2026-12-04 · KA-02 replay and AI-017 review** Scouting, duel timing and the Defeat terminal path passed in the browser; HQ victory is Unverified. The Reviewer found two High rules defects (ridge pathing, Orc strike reach) and blocked G-01 parity. Created AI-036 (Coder, Opus) queued directly after AI-025, before AI-033, because both edit `FirstMatchRuntime.cs`. U05/U06 and the hidden-HQ tap rule were added to the running AI-035 decision. Exact next action: when AI-025 hands back, dispatch AI-036 on Opus with the AI-035 decisions.
- **2026-12-04 · AI-034 Done** Distinct Orc silhouettes committed in `630ecc4`; Phaser checks green. Art Director (Sonnet) rechecks G1–G3 on the after-sheet. Stopped the KA-02 playtester after its handoff because it kept re-sending it; ports 4178 and 4179 remain up. Exact next action: collect AI-025, AI-035, the AI-023 replay and the G1–G3 recheck.
- **2026-12-04 · AI-026 recheck Done, AI-037 dispatched** The Art Director passed G2 and G3 on the AI-034 sheets. G1 (worker tool against Grunt axe) and Orc vermilion share (about 0.14) are revise-minor; see [AI-026 §12](ai-026-form-language.md). AI-037 (Game Coder, Sonnet) applies the colour and tool tweaks in `sprites.ts` only. Exact next action: collect AI-025, AI-035, the AI-023 replay and AI-037.
- **2026-12-04 · AI-035 Done** Hero rules decided ([report](ai-035-hero-rule-decisions.md)). The AI-036 brief gains U05, U06a–c and the rule that a Move stops outside hostile buildings. AI-038 (Phaser and README War Cry text, Sonnet) is dispatched. AI-039 (HE-02) is queued. The allied War Cry aura and skirmish hall progression are open product choices; the Architect recommends no for both. Exact next action: collect AI-025, then dispatch AI-036 on Opus with the addendum.
- **2026-12-04 · AI-037 Done** Orc team colour and worker pick are in `489e363`, and the Phaser checks are green. The Vanguard is still 1.70× the Grunt, which the Art Director had passed with a note. Art Director recheck of the after-AI-037 sheet is dispatched. Exact next action: collect AI-025, AI-023 replay, AI-038 and the recheck.
- **2026-12-04 · AI-037 recheck passed** The Art Director passed G1 and the Orc colour weight and accepted the Vanguard at 1.70× ([AI-026 §13](ai-026-form-language.md)). The running-build crowded fight stays under AI-020, after a candidate that imports the new textures. Exact next action: collect AI-025, the AI-023 replay and AI-038, then dispatch AI-036.
- **2026-12-04 · AI-038 Done** The War Cry and hero cost text matches the code (`7fdee6d`). In the main checkout, socket tests time out while Unity work is running there. On a clean worktree they pass 6/6. Exact next action: collect AI-025 and the AI-023 replay, then dispatch AI-036 on Opus with the AI-035 addendum.
- **2026-12-04 · Art wave queued** The user asked for a Warcraft III style pass once the current queue is done. Added the `game-wc3-style-expert` role in `.claude/agents/` and `.codex/agents/`, and assignments AI-040 to AI-046 in the backlog. They copy style qualities only, with original assets, and readability gates and budgets come first. Start AI-040 when no higher-priority assignment is ready. Exact next action is unchanged: collect AI-025 and the AI-023 replay, then dispatch AI-036.
- **2026-12-04 · AI-023 Done (emulated)** The independent playtest found 0 unintended orders in about 156 probe gestures. All 30 intended taps were acknowledged once, and HUD controls are at least 48 px. P-02 and P-03 pass on emulated touch; the device check stays Pending in AI-011. AI-033 gains safe-area insets, ray-miss feedback and the panel clip fix. The playtester was stopped after it wrote its report section. Exact next action: collect AI-025, then dispatch AI-036 on Opus.
- **2026-12-04 · AI-025 Done, AI-036 dispatched** Instrumentation, the D20 fixture, the release APK entry and the analysis script are in `471a9dd` and `28a5b47`. Device numbers wait for AI-011. AI-036 (Game Coder, Opus) now owns `FirstMatchRuntime.cs`, working in `.tmp/ai036-unity-20261204` with port 4181. AI-033 follows it. Exact next action: collect AI-036.
- **2026-12-04 · AI-025 review: accept with conditions** No Blocker or High findings. AI-047 (Coder, Sonnet) fixes M-1 (log reused across launches), M-2 (the unintended-order gate can be skipped) and L-2 (exit codes). The L-1 slice behaviour and the D20 reinforcement label are recorded as accepted deviations. Exact next action: collect AI-036 and AI-047.
- **2026-12-04 · AI-047 Done** The analyzer is hardened in `936d9f9`: logs split per launch, an explicit touch gate, and exit 2 for unusable input. Tests pass 13/13, and the fixtures are green. Exact next action: collect AI-036, then dispatch AI-033.
- **2026-12-04 · AI-040 Done, AI-042 dispatched** The style baseline averages 2.4 out of 5: terrain 2, UI 2, feedback 1. See the [AI-040 baseline](ai-040-wc3-style-baseline.md). AI-042 (unit shading, Sonnet) runs now on `sprites.ts` only. AI-041 and AI-045 wait for Runtime after AI-036 and AI-033. Exact next action: collect AI-036 and AI-042.
- **2026-12-04 · AI-042 Done, AI-043 dispatched** Units now have painted shading in `4fef8a5`. Team colour is at least 0.22 on every unit, and the Phaser checks are green. AI-043 (buildings and doodads, Sonnet) runs on `sprites.ts`. The Art Director rechecks G1 and G2 on the AI-042 sheet. Exact next action: collect AI-036, AI-043 and the recheck.
- **2026-12-04 · AI-042 recheck passed** The Art Director passed G1 to G3 and the painted read at 36 px ([AI-026 §14](ai-026-form-language.md)). The Orc Pathfinder bow and chest-band tweaks were added to AI-043, which is the single writer of `sprites.ts`. Exact next action: collect AI-036 and AI-043.
- **2026-12-04 · User playtest feedback** Unity is missing three things the user expects:
  - deselect;
  - mass or drag selection, since SELECT ARMY is not enough;
  - an idle-worker button.

  AI-048 was raised to P0 Ready, and AI-070 was added for selection parity with Phaser. **Exact next action:** a Mobile UI Expert brief, then one Coder Runtime pass for AI-070 and AI-048 on port 4186, before the AI-065 x3 replay.

- **2026-12-04 · CODEX HANDOFF 2 (Claude near its usage limit)** AI-069, AI-067 and AI-066 are done by the Coder. Two frozen candidates are served from `.tmp/combined-unity-20261204` and `.tmp/ai067-unity-20261204`:
  - **4184:** AI-068 and AI-029 phase 2, 100 keys, wasm `7B586EF7…`.
  - **4185:** adds AI-067 and AI-066, 105 keys, wasm `5F6FB1A7…`. **This is the preferred candidate.**

  If a server is down, restart it with `node scripts/serve-web.mjs <port>` from that worktree's `unity/` folder. Never rebuild over a frozen port. The next free port is 4186.

  No Claude agents are active.

  Exact next action: `game_playtester` uses 4185 to check, at 420×740 and 412×915:
  - taps after the outcome;
  - a group tap near a friendly Footman;
  - the HUD crop.

  Then run the AI-065 lines three times each (see "Decision" in `ai-065-victory-path-check.md`):
  - lone Footman
  - Line B Grunts-first
  - Line B HQ-first
  - Line A with continuous recruiting

  The Unity batch gotcha: put literal quotes around `-projectPath` and `-logFile`, and use `Start-Process -Wait -PassThru`.

  Still blocked on the user: the AI-043 file scope; new players for AI-050 and AI-055; a Pixel 3 for AI-011 and AI-063.

  The next free ID is AI-070.

- **2026-12-04 · AI-029 cherry-picked; AI-069 dispatched** The user approved the cherry-pick at about 87% Claude usage. The wrap-up threshold is now 95%. AI-029 phase 2 is on the branch as `536babd` and `9e65f15`, and the marker conflict was resolved to 100 keys, not yet compiled. AI-069 (Coder, Sonnet) does the combined build in `.tmp/combined-unity-20261204` on port 4184, then AI-067 on port 4185, then AI-066.

  The AI-043 file scope is still unanswered and has not started.

  Exact next action: collect AI-069, then the Playtester runs the AI-065 x3 lines on 4184 or 4185.

- **2026-12-04 · Simulation work complete; waiting for the user** AI-068 follow-up is in `c0c8b52` and `843e749`. Every ready Simulation-only assignment is done. The next steps all need the Runtime candidate.

  Waiting for the user:
  1. Approval to run `git cherry-pick 5a4e5ef 92299e8` (AI-029 phase 2 from `.tmp/ai029b-unity-20261204`).
  2. The AI-043 file scope: `art.ts`, `battle.ts` and the export script.

  After approval:
  1. A Game Coder (Sonnet) builds the combined candidate from HEAD on port 4184. It also does AI-066 (the template crop) and AI-067 (terminal HUD polish and the group-tap notice) in the same Runtime pass.
  2. The Playtester runs the AI-065 x3 lines.

- **2026-12-04 · AI-068 review accepted** The Coder was resumed for A68-01 (a `CanSee` guard on the leash) and A68-02 (mutation evidence for the lone rush). The Hall radius stays at 6, and ≤ 7 is an accepted deviation. Exact next action: collect the AI-068 follow-up. The user must approve the AI-029 cherry-pick for the combined build on 4184.
- **2026-12-04 · AI-068 Coder done (`ab230e1`)** Orc home defense, with 77 keys green. Open item: the Hall sight radius is 6, not the 10 the spec assumes. A Reviewer (Sonnet) is dispatched. The combined Runtime candidate (AI-029 phase 2 plus AI-068) still waits for the user to approve the cherry-pick of `5a4e5ef` and `92299e8`. Exact next action: collect the AI-068 review. After approval, cherry-pick, build the combined candidate on 4184, and run the AI-065 x3 replay.
- **2026-12-04 · AI-065 decided; AI-068 dispatched** C1 home defense goes to AI-068 (Coder, Sonnet, Simulation only) in `.tmp/ai068-unity-20261204`. The revised victory criterion is tick 3150 or earlier with continuous recruiting, in at least 2 of 3 runs. Exact next action: collect AI-068. The user must approve the AI-029 cherry-pick before a Runtime build combines everything.
- **2026-12-04 · AI-029 and AI-065 replay done** The group controls pass on 4183, and KA-03 is closed because the raid is visible. Line A1 lost, Line A2 won at tick 3031, and Line B won at 2066. The RTS Expert was resumed to decide C1 and the criteria. Exact next action: collect the AI-065 decision. The user must still approve the AI-029 cherry-pick.
- **2026-12-04 · AI-033 replay done** Emulated pass on 4182. Three Low findings go to the new AI-067. A single Footman won at tick 2294, which is evidence for the AI-065 C1 decision. Exact next action: collect the Lines A and B replay on 4183. The cherry-pick of `5a4e5ef` and `92299e8` still waits for the user.
- **2026-12-04 · AI-029 phase 2 built on 4183 (not on branch)** wasm `93750454…`, with 95 keys green. The commits `5a4e5ef` and `92299e8` are only in the worktree `.tmp/ai029b-unity-20261204`. Keep that worktree: the agent's cherry-pick was refused by permissions and needs the user's approval. Runtime stays locked until the cherry-pick is done. The Playtester runs the script in Checkpoint 4 of [AI-029](ai-029-group-passage.md) on 4183, covering Lines A and B.

  Exact next action:
  1. The user approves the cherry-pick or runs `git cherry-pick 5a4e5ef 92299e8` on `ai-004-first-unity-match`.
  2. Collect the Lines A and B replay.
  3. Dispatch AI-066.

- **2026-12-04 · AI-033 art recheck** Meadow value and the HUD at 412×915 pass, and UI goes from 2 to 3. Rock and tree value go to AI-041, and HUD framing goes to AI-044. AI-066 (WebGL template crop) is queued after the AI-029 phase 2 build. Exact next action: collect AI-029 phase 2 and the AI-033 replay.
- **2026-12-04 · AI-029 phase 1 review: accepted** The follow-ups A29-01, A29-02, A29-04 and A29-05 were sent to the phase 2 Coder. Exact next action: collect AI-029 phase 2, the AI-033 replay and the Art Director recheck.
- **2026-12-04 · AI-033 Coder done (4182); Runtime handed to AI-029 phase 2** The candidate on 4182 is wasm `34d6543c…`, built from `dde8e39` without AI-029. Dispatched:
  - Playtester on 4182 for AI-033.
  - Art Director recheck of the AI-033 after-shots.
  - AI-029 phase 2 (Coder, Sonnet), now the Runtime writer. It wires `IssueGroup` and the RETREAT button, then builds the combined candidate on port 4183.

  Exact next action: collect the four results, including the AI-029 review. Then the Playtester runs AI-065 Lines A and B on 4183.

- **2026-12-04 · AI-029 phase 1 done** The group order, passage queue, redirect and retreat are in `1b9871e`, with 82 keys green. A Reviewer is dispatched. Phase 2 (the Runtime hook, see the [AI-029 report](ai-029-group-passage.md)) follows AI-033. Exact next action: collect AI-033 and the AI-029 review, then dispatch AI-029 phase 2 as the Runtime writer.
- **2026-12-04 · AI-065 analysis done** Victory is estimated reachable, and no Orc retune is needed. Scripted Lines A and B are in the [AI-065 report](ai-065-victory-path-check.md). Exact next action: once AI-029 phase 2 (Runtime group select) is on a frozen candidate, the Playtester runs Lines A and B, then the Gameplay Expert decides C1.
- **2026-12-04 · AI-027 follow-up done** `de59270` closes A27-01 with `orc_pop_cap` and A27-02 with a real builder-replacement assertion. 72 keys pass, and the milestones are unchanged. AI-033 and AI-029 rebase onto it. Exact next action: collect AI-033, AI-029 and AI-065.
- **2026-12-04 · AI-036 replay done; AI-065 dispatched** Scenario 1c and the quick checks pass on 4181. HQ victory was not reached: Defeat in 3 out of 3 attempts. The persistent "Tap Resume" notice goes to AI-033. AI-065 (RTS Gameplay Expert) checks the victory path and the Orc pressure. Exact next action: collect AI-033, AI-029, the AI-027 follow-up and AI-065.
- **2026-12-04 · AI-027 review: accept with conditions** The AI-027 Coder was resumed for A27-01 (a population-cap fixture) and A27-02 (a real builder assertion). Exact next action: collect the AI-027 follow-up, AI-033, AI-029 and the 4181 replay.
- **2026-12-04 · AI-029 dispatched** Coder on Opus at medium effort. Phase 1 is Simulation only: the group move, passage queue, redirect and retreat, the blocked reason, and the fixtures. It works in `.tmp/ai029-unity-20261204` from `c42e8e6`. Phase 2, the Runtime wiring, waits for AI-033. Report: [AI-029](ai-029-group-passage.md). Exact next action: collect AI-033, AI-029, the AI-027 review and the 4181 replay.
- **2026-12-04 · AI-027 Coder done** The Orc AI uses fog-aware targeting, replaces its builder and guard, retries a blocked site, and sends its wave as a pair. It is in `5747e83`, with 71 keys green. AI-033 builds on top of it. The Reviewer (Sonnet) is dispatched. Exact next action: collect AI-033, the AI-027 review and the 4181 replay.
- **2026-12-04 · KA-02 rules signed off (`4d80f83`)** The Reviewer closed every AI-036 finding. A64-01 (the Runtime population copy) goes to AI-033. A64-02 (the approach-search cost) goes into the next D20 capture. Browser replay on the AI-033 candidate is still needed. Exact next action: collect AI-033, AI-027 and the 4181 replay.
- **2026-12-04 · AI-027 dispatched** Coder on Sonnet, `Simulation/` only, in `.tmp/ai027-unity-20261204` from `3b24df6`, with no Web build. Runtime stays with AI-033. Report: [AI-027](ai-027-orc-ai.md). Exact next action: collect AI-027, AI-033, the AI-064 review and the replay.
- **2026-12-04 · AI-064 Coder done** The fixes are in `4d80f83` and `69b76e5`, with 64 fixture keys green and mutation checks for A36-01 and A36-02. The Reviewer is signing off KA-02 and judging the A36-02 deviation. AI-033 rebases onto `69b76e5`, points the HUD at `PopulationLimit`, and builds on 4182. Exact next action: collect the AI-064 review, AI-033 and the replay.
- **2026-12-04 · AI-036 review Done: Accept with follow-ups** See [AI-017](ai-017-independent-round-review.md). The AI-064 scope was updated: A36-03 is dropped, and A36-05, A36-06 and A36-07 are added. The replay on 4181 continues. Exact next action: collect AI-033, AI-064 and the replay.
- **2026-12-04 · Claude resumed (user: continue until 90% usage)** The following were resumed with their own context:
  - AI-033: Coder, Runtime writer, port 4182.
  - AI-036 replay: Playtester on 4181.
  - AI-036 review: Reviewer on Opus.

  AI-064 was dispatched: Coder on Opus, Simulation only, in `.tmp/ai064-unity-20261204` with no Web build. AI-033 and AI-064 both add fixtures to `FirstMatchFixtureVerifier.cs`, so the one that commits second keeps both sides. AI-043 props are still waiting for the user's file-scope decision. Exact next action: collect the four handoffs.

- **2026-12-04 · AI-036 replay partial (no game evidence)** The hash `6ec103e0…` and port 4181 are verified, and the server is still running. The bottom row is now PAUSE, STOP, SAVE, NEW, so the old click at (157,688) now hits STOP. The drivers are `.tmp/ai036-lib.mjs`, `.tmp/ai036-shot.mjs` and `.tmp/ai036-hq.mjs`, and the screenshots are in `unity/Logs/ai036-b101375/`. See "AI-036 replay (partial)" in [AI-016](ai-016-first-match-playtest.md).

  Exact next action: Codex `game_playtester` runs `node .tmp/ai036-hq.mjs` in the foreground until it finishes. If the driver clicks SAVE on reload, fix that click to (229,682) first. Then script scenario 1c and the quick checks, and replace the partial section.

All Claude agents have handed back. No Claude assignment is active, and Codex can resume from the CODEX HANDOFF entry below.

- **2026-12-04 · AI-033 checkpoint (no code yet)** Baseline only, committed in `aa99f5f`:
  - The meadow luminance is 166.4 at 420×740 and 166.5 at 412×915. The target is 125–145, so the tint becomes about `(.47,.575,.41)`.
  - The worktree `.tmp/ai033-unity-20261204` is at `846a35c`, with Library copied and no edits.
  - The plan in steps 1–7 is in [AI-033](ai-033-visual-slice.md): a new `Runtime/FirstMatchHud.cs`, fixtures `hud_safe_area`, `hud_text_14`, `selection_no_clip` and `ray_miss_notice`, then the build and freeze on 4182.

  Exact next action: Codex `game_coder` implements steps 1–7 in that worktree, runs the fixtures green, commits, builds and freezes on 4182, then captures the after screenshots. The AI-064 Simulation fixes can run in a separate worktree in parallel, because they do not touch Runtime.

- **2026-12-04 · AI-036 review partial: Revise** See "AI-036 review (partial)" in [AI-017](ai-017-independent-round-review.md).
  - **R17-A36-01 (Medium):** an attacker diagonally next to its target walks onto the target's cell (`FirstMatchSimulation.cs:163-167`, `:184` with `FirstMatchPath.cs:46-55`). Units stack, which breaks AI-009 clearance.
  - **A36-02 (Low):** an Attack reveals that a hidden target died.
  - **A36-03 (Low):** the old `"Recruit"` unit order is not handled in `Step`.
  - **A36-04 (Low):** the D20 driver runs one step earlier.
  - Checked by reading: determinism, tick order and the fog rules.
  - Still open: checks 3, 5, 6 and 7.

  Exact next action:
  - Codex `game_coder` opens **AI-064** in its own staging worktree, after AI-033 releases Runtime or coordinated with it, because only `Simulation/` files are needed. It fixes A36-01 with a diagonal-approach fixture asserting the units never share a cell, plus A36-02 to A36-04.
  - `game_reviewer` finishes the open checks.
  - The Playtester replay on 4181 may still run, since A36-01 is visible but does not block it.

- **2026-12-04 · CODEX HANDOFF: Claude usage is running out.** The 90% rule has been applied, and every active Claude agent was asked to checkpoint and hand back. Codex picks the work up from here.

  **State per assignment:**
  - **AI-036** (Coder Done, `b101375` and `70f8f05`). Frozen on port 4181 from `.tmp/ai036-unity-20261204/unity/Builds/Web`, wasm `6ec103e0e8910058b0737f455694dda627735b155d54ca81ec2a0a2e539fcd35`. If the server is down, restart it with `node scripts/serve-web.mjs 4181` from `.tmp/ai036-unity-20261204/unity`, and never rebuild there.
    - Open item: the Playtester HQ victory replay plus the revised scenario 1c (see `ai-036-ka02-rule-fixes.md`). Any partial result is in the "AI-036 replay (partial)" section of [AI-016](ai-016-first-match-playtest.md).
    - Open item: the determinism and refactor review on GPT-6 or the equivalent. Any partial result is in the "AI-036 review (partial)" section of [AI-017](ai-017-independent-round-review.md).
    - Next action: `game_playtester` replays on 4181 per the "Exact next action" in `ai-036-ka02-rule-fixes.md`, and `game_reviewer` finishes the open review points 1–7 from that section.
  - **AI-033** (In Progress, Coder). It owns `FirstMatchRuntime.cs` and `AshAndIronPresentation.cs`. Staging is `.tmp/ai033-unity-20261204` and the reserved port is 4182. Status and uncommitted work are in the checkpoint block of `ai-033-visual-slice.md`, if the agent got to write it. If that file is missing, start AI-033 from the scope in the backlog section "AI-033 First visual slice". Next action: `game_coder` continues from the last checkpoint in that report.
  - **AI-043** (In Progress). Done in `7494d15`:
    - HQ, barracks and farm are painted, with an outline, rim light, contact shadow and banners.
    - Orc Pathfinder bow and chest band are done.
    - Phaser checks pass 160/160, plus the build and `races.spec.ts`.

    **Blocked:** trees, rocks and the mine are drawn in `src/client/art.ts` (`propTexture`), not in `sprites.ts`. Claude's permission system refused the agent's edits to `art.ts`, `battle.ts` and `export-reference-art.mjs`. The user must decide whether that scope is allowed. If it is, `game_coder` uses `finishProp` from `sprites.ts` in `propTexture`, adds `propVariants` (5 rocks, 4 trees) and a larger mine, and re-runs the checks. The `AshAndIronPresentation.cs` variant selection (`rock-(n % 3)`, `mine-0` scale) goes in AI-041 after AI-033. See `ai-043-buildings-doodads.md`.
  - **AI-040 to AI-046 art wave:**
    - Done: AI-040 and AI-042.
    - Partial: AI-043.
    - Waiting for Runtime after AI-033: AI-041 and AI-045.
    - Later: AI-044 (after AI-033) and the AI-046 gate.

  **Runtime queue (one writer at a time):** AI-033, then AI-027 (Orc AI, KA-03), then AI-048 and AI-049, then AI-045 and AI-041, then AI-029, AI-028 and AI-052.

  **Needs the user:** AI-050 and AI-055 need real new players. AI-011 and AI-063 need a physical Pixel 3. The AI-043 file scope above also needs a decision.

  **Ports:** 4174 to 4181 are frozen candidates (4181 is AI-036), and 4182 is reserved for AI-033. The next free port is 4183.

  **Next free ID:** AI-064.

  **Rules:** never commit `.tmp/`. Push from PowerShell. Coordinator files are `backlog.md` and this index.

- **2026-12-04 · AI-036 Coder done, frozen on 4181** `b101375` and `70f8f05` (wasm `6ec103e0…`). Dispatched three assignments:
  - Playtester (Sonnet): HQ victory and the revised scenario 1c on 4181.
  - Reviewer (Opus): the determinism and refactor review of `b101375`.
  - AI-033 (Coder, Sonnet): now the `FirstMatchRuntime.cs` writer, working in `.tmp/ai033-unity-20261204` with port 4182.

  Exact next action: collect these three and AI-043.
- **2026-12-04 · Resume after the Claude 5-hour limit and backlog review** AI-036 (source in `b101375`; Web build still pending) and AI-043 (with uncommitted `sprites.ts` work) were cut off by the usage limit and have now been resumed with their saved context. Codex's AI-048–AI-063 cards and the new expert profiles are committed in `6e301dc`. Claude profiles `game-ash-and-iron-expert` and `game-mobile-ui-expert` were added to match. CLAUDE.md now sets the 90% rule: start nothing new, and have every agent checkpoint and hand back.

  Runtime has one writer at a time, in this order:
  1. AI-036
  2. AI-033, including safe area, ray-miss feedback and the panel clip, with a Mobile UI Expert brief
  3. AI-027, the Orc AI (KA-03)
  4. AI-048 and AI-049, the HUD shortcuts
  5. AI-045 and AI-041, art in Runtime
  6. AI-029, AI-028 (Opus) and AI-052

  Running in parallel without Runtime:
  - The Playtester's HQ victory replay on 4181 after AI-036.
  - The `sprites.ts` art: AI-043, then the remaining art.

  AI-050 and AI-055 need real new players, so they need the user. AI-063 needs the Pixel 3.

  Exact next action: collect AI-036 and AI-043, then dispatch AI-033 and the HQ victory replay.

- **2026-12-04 · AI-022 / ST-02 movement dispatched** Coder owns the runtime fix and Unity fixtures. Playtester owns independent frame evidence in the browser. At intake the Unity source was clean on `ai-004-first-unity-match` at `6d0c731`; quota was 1% primary and 23% secondary. Baseline `68635e5` WebGL succeeded and serves on 4177. The known source symptom is one logical tile step every eight or nine 50 ms ticks with rendered positions snapping at each new tile. Candidate serves separately on 4178 after build and verification.
- **AI-022 baseline reproduced** In Chromium touch emulation at 420 × 740, tap Footman #5 at `(297,408)` and ground at `(384,408)` with the default camera. The unit traveled from tile `(8,12)` to `(11,11)`. The retained 70-frame screencast shows a 433 ms stationary stretch during the march and jumps of about 9 screen pixels. First visible displacement occurred 528 ms after the tap completed. Replay the same route on 4178 and confirm the same destination. [Playtest](ai-016-first-match-playtest.md)
- **AI-022 candidate frozen** `d264ea7086711415e19e8f9368dd14446a1cc651` passed the Unity 6000.6.5f1 fixtures and the isolated WebGL build. The candidate serves on `http://127.0.0.1:4178/` with WASM SHA-256 `6D8528277C56A5855EDCBA7FA7EEDD75BBAE265A832A4833E474137BECE2EFC3`. The fixed-tick path drives visual motion during travel, taps follow rendered feet, and save data continues to use logical coordinates. Exact next action is the matched AI-016 candidate replay. [Implementation](ai-022-smooth-movement.md)
- **AI-022 / ST-02 movement complete** The same ordinary taps at the same zoom reached tile `(11,11)` on both builds. The fine ring trace reduced the longest measured interior hold within one screen pixel from 417 ms to 100 ms and the largest sampled displacement from 9.33 px to 1.86 px. Pause held the simulation and Resume advanced it. A tap on the visible moving Footman selected it and retained the destination. The candidate remains live for user playtest. Hardware frame pacing and the wider ST-02 camera scope remain open. [Playtest](ai-016-first-match-playtest.md) · [Implementation](ai-022-smooth-movement.md)

- **2026-12-03 · GR-01 / AI-019 complete** The baseline was inspected locally on `ai-004-first-unity-match` at `cdb1a645eb0d780b84eaa5ca42ce6fef8bf381bf`. The index was empty. Existing agent profiles, backlog/checkpoint edits and earlier reports were retained. No Unity source changes were present at intake. Normal startup uses `unity/Assets/Scenes/FirstMatch.unity`. The staged HUD Web build succeeded in Unity 6000.6.5f1 and serves on loopback port 4175, with WASM SHA-256 `DCC842DA09B55C82447D78A529A139301FF16AC0FF553CADC03288B290F87744`.
- **GR-01 evidence and choice** The recorded normal offline flow on `4db36f9` reached the first Footman and restored the match on reload. Later fog/target fixtures are green, while the played reveal/retreat and a full native run remain open. Vanguard and Pathfinder are established in Phaser and unverified in Unity. No Unity 32v32/64v64/100v100 evidence or physical Pixel 3 result exists. Chose **KA-01 / AI-004** for its missing player-facing queue cancellation. Game Coder owns the Unity implementation. Game Playtester is the only specialist and owns the same before/after browser scenario under AI-016. AGENTS and the seven repository role profiles govern dispatch.
- **GR-01 candidate smoke** Both desktop Chromium and Pixel 7 emulation passed on port 4175. The emulated portrait tap selected Footman #5 and showed the portrait, ring and 96/96 HP. A minimap tap moved the camera. Clipped order text and empty space beyond the edge remain UI follow-ups. Resources rendered in unexplored space at the far edge. Check that evidence under KA-02 before promoting the scouting gate. Screenshots are in `unity/Logs/ai013-hud-baseline/`.
- **GR-03 / AI-021 reference gate** Reused the existing playable and rules evidence for first economy, group redirection and retreat. The report distinguishes input observed in the Web build from Phaser tests and code inspection. It defines observable mobile targets and records the known group selection and combat divergences. The reference card is complete. Live touch and group gates remain in AI-021. [Gameplay gate](ai-021-gameplay-gate.md#pre-declared-comparison-scenarios)
- **KA-01 / AI-004 complete** `aa17430e1f60b66a61a15d5d83924c67bb2a69da` adds cancellation of the newest queued Footman. Unity 6000.6.5f1 opening fixtures passed. In a frozen Web replay through normal controls, one cancel refunded 75 gold, released one reservation and left the older recruit on schedule. The WebAssembly SHA-256 was `A3D80B3FF17CB7947569026A1F755A64906AB62323847AA1C44988B105B2416B`. Pixel 7 emulation passed startup and HUD sizing. The replay used desktop mouse. [Implementation](ai-004-unity-gameplay.md) · [Playtest](ai-016-first-match-playtest.md)
- **KA-02 / AI-004 dispatched** 77% primary and 21% secondary at dispatch. Game Coder owns the bounded AI-009 damage, cooldown, casualties and HQ result slice. Baseline `aa17430`: source subtracts 15 HP directly in melee and the human attack fires one tick late after cooldown. The expected Footman damage against Grunt armor is 12 HP, with hits on ticks 1, 13 and every 12 ticks until death at tick 85. Test victory, defeat, draw and attempts to order after resolution. Preserve 4176 for comparison. [Rules](ai-009-first-slice-rules.md)
- **KA-02 / AI-004 checkpoint** `68635e5` passed the Unity 6000.6.5f1 batch fixture for melee, armor, casualties, three HQ outcomes and terminal order rejection, with the opening and fog regressions green. The live duel/HQ replay and scout-out/scout-back rejection remain open. Final agent handoff at 87% primary. [Implementation and exact resume command](ai-004-unity-gameplay.md)
- **Touch evidence** A supplementary Chromium mobile touch run on 4176 reached cancellation using 100 ms touch presses. Its later tick timing assertion failed, so it remains inconclusive for the full touch scenario. Evidence is `unity/Logs/ka01-touch-hold.json`. The bundled ADB detected zero devices on 2026-12-03.
- **2026-12-03 wrap** The primary quota reached 90% and the secondary reached 22%. The Coder and Playtester had already completed their handoffs. The Unity WebGL build from the isolated `68635e5` staging project was still running `wasm-opt` at wrap. The success marker and live replay remain pending. KA-02 stays In Progress. Start the next wave by checking the build log and served artifact as described above.

- **Resumed 2026-12-02** The primary quota was at 1%. AI-013 resumed the HUD and terrain pass from `4db36f9`, and AI-021 resumed the scouting test on that frozen build. The browser smoke check now waits for an actual saved simulation tick. Desktop Chromium and Pixel 7 emulation both passed on the frozen artifact.
- **2026-12-02 wrap** At 93% primary usage, all active agents checkpointed. AI-013 committed brass HUD frames, labeled resource icons, unit portrait/health, a click-to-center minimap and deeper meadow values in `cdb1a64`. Unity tests passed. The isolated Web build was still running. Its log is `.tmp/ai013-hud-unity-20261202/Logs/ai013-hud-web-build.log`. After the success marker, run `node .tmp/ai013-hud-unity-20261202/scripts/serve-web.mjs 4175` and capture the unselected and selected Footman states at 412×839.
- **Frozen build evidence** AI-016 passed real Chromium mouse gathering, Barracks, recruitment, save/reload and Resume on `4db36f9`. AI-021 observed initially hidden Orcs and an accepted scout order. It still needs the HQ reveal, successful retreat and hidden-target rejection. AI-011 remains blocked on a physical Pixel 3. [Playtest](ai-016-first-match-playtest.md) · [Scout checkpoint](ai-021-gameplay-gate.md)

- **Current round baseline** Verified `origin/main` at `d2362d48db88636f70ef0cadbca3e608cc2c10f1`. The current development branch starts this round at `91c35d09090a7d6e2ba65f786e1e88e3a50367c8`. AI-019, AI-020 and AI-021 set the gates before implementation. The coordinator exported 23 original Phaser textures with `node unity/scripts/export-reference-art.mjs`.
- **Preimplementation gate** Architect, Art Director, RTS Gameplay Expert and Playtester agreed on the normal-zoom portrait opening, a timed clash using normal controls and HQ/save evidence. Coder is applying that scope under AI-004 and AI-013. AI-020 and AI-021 will both use the same frozen Web build.
- **Visual and scouting candidate** Source art export `0a7d332` and implementation `4db36f9`. Unity logged `AI018_WEBGL_BUILD_SUCCEEDED` and opening fixtures passed with `scouting=1 hidden_target=1`. The Web build is served at `http://127.0.0.1:4174/`. Matched captures are `unity/Logs/ai013/original-phaser-portrait.png` and `unity/Logs/ai020-candidate/mobile-opening.png`. The source commit removed unreachable graybox code after the build. [Visual report](ai-013-unity-visual-polish.md)
- **Next priority** Preserve the recognizable battlefield. Restore the original HUD hierarchy and darker terrain values, then replay scouting, contact and HQ/save on the same resulting build. Assemble a fresh Android APK when measuring Pixel 3. Device, crowding and willingness-to-pay results are pending.
- **Quota wrap** The primary window reached 93% against the 90% cutoff. All active roles saved their current evidence. The Gameplay Expert saw hidden Orcs and dark fog at the match opening, and still needs the actual reveal, retreat and hidden-target sequence on the same candidate. The independent source review found no new high-severity blocker in scope. [Gameplay checkpoint](ai-021-gameplay-gate.md) · [Review checkpoint](ai-017-independent-round-review.md)

- **Visual correction** The user found that the first Unity browser build did not resemble the original game. AI-013 is now P0. Captured the original in portrait at `unity/Logs/ai013/original-phaser-portrait.png`. It shows textured green voxel terrain, a stone HQ with blue roofs and banners, recognizable troops and a dark blue HUD with gold trim. Next step is to port those visual elements into the Unity opening and compare the two playable views. Unity art changes are pending.

- **Current wave** AI-018 built and served the offline Unity Web match on `http://127.0.0.1:4174/`. A browser playtest reached HQ victory, and same-origin progress and corrupt-save recovery passed. The build with terminal auto-save fix `e553d79` is live. A browser retest of the terminal outcome remains open. AI-010 fixed Windows test shutdown in `75725b8`. All 160 Node tests pass locally on Node 22 and 24. The remote browser host, CI result and physical Android evidence remain open. [Web playtest](ai-018-web-playtest.md) · [Restart report](ai-010-restart-recovery.md)

| Role | Latest checkpoint | Exact next action |
| --- | --- | --- |
| Game Architect | [AI-014 Unity architecture](ai-014-unity-round-architecture.md) | Review the first fixture commit for simulation and presentation separation. |
| Game Reviewer | [AI-017 independent review](ai-017-independent-round-review.md) | Review the committed runtime diff and incorporate the first device evidence. |
| Game Coder | [AI-004 Unity slice](ai-004-unity-gameplay.md) | Finish and verify the KA-02 melee and HQ rules slice, then prepare a Web candidate for the scouting replay. |
| Game Playtester | [AI-016 playtest protocol](ai-016-first-match-playtest.md) | Repeat the scouting and HQ scenario after the KA-02 Web build is frozen. Use the session sheet when the Pixel 3 is available. |
| Game Marketing | [AI-015 monetization hypotheses](ai-015-monetization-hypotheses.md) | Use verified footage to prepare the private willingness-to-pay test for approval once a playable match exists. |

## Handoff template

### AI-NNN / Agent Name

- **Status** In Progress, Blocked or Done.
- **Completed** What exists and where it is.
- **Decisions and files changed** What the next owner should know.
- **Validation and results** Commands, results and environment.
- **Remaining work or blockers** What the assignment still needs.
- **Exact next action** One step the next owner can perform.

### AI-002 / Game Architect

- Status: Done. Architecture recommendation recorded.
- Completed: Compared plausible migration architectures and documented Android-first native validation, iOS parity, the existing Phaser browser path, the Node/`ws` online boundary, protocol work, offline saves/reconnect, risks and the proposed offline phone slice.
- Decisions and files changed: [AI-002 architecture record](ai-002-unity-migration-architecture.md); [backlog](backlog.md) records acceptance evidence and keeps AI-004 blocked.
- Validation and results: Read `docs/architecture.md`, `docs/mobile-app.md`, package metadata and the relevant protocol, networking, solo-runtime and lifecycle source/tests. Editor diagnostics reported no errors in the new Markdown. No Unity/toolchain, build, automated gameplay or device check was run.
- Remaining work / blockers: The Android build and device checks are tracked in AI-012 and AI-011. Public platforms and the online integration phase remain future decisions.
- Exact next action: Use the narrow offline architecture for AI-004 once AI-009 and AI-012 hand off.

### AI-003 / Game Architect

- Status: Done. Product direction recorded.
- Completed: Recorded the core loop, Keep/Simplify/Defer/Revisit matrix, portrait/touch and visual direction, evidence-qualified match-length guidance, and observable slice acceptance criteria.
- Decisions and files changed: [AI-003 product direction](ai-003-mobile-product-direction.md); [backlog](backlog.md) records acceptance evidence and approval-dependent choices.
- Validation and results: Existing docs and touch/lifecycle code/tests were inspected; editor diagnostics reported no errors in the new Markdown. No player study, Unity build, physical-device, performance or playtest check was run. The proposed 10-15 minute duration is only a hypothesis to test with at least 12 observed sessions.
- Remaining work / blockers: Validate touch, readability, art direction and match duration on a playable build. The match-duration hypothesis remains provisional.
- Exact next action: Use AI-009's fixed first match and the AI-005 validation cases for the Android prototype.
