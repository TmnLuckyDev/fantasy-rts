# Independent review of Codex's latest work (2026-12-25)

Reviewer: Game Reviewer. Tree: `b3951787` (source read in `.tmp/ai-270`). Read-only for code. No Unity, no browser, no dotnet probe was run: every finding below comes from reading source. Paths are under `unity/Assets/AshAndIron/`.

## Findings

No Blocker or High finding. "Confirmed" means the code path is unambiguous; nothing here was seen rendered.

### F-01 Medium, confirmed: the top line is blank for 3 s where an instruction should be (AI-447, live in c8a1838f)

`Runtime/FirstMatchRuntime.cs:829` (placement), `:1439` (armed), `:784` (SELECT on), `:1576` (pause), `:1364` (build sheet), `:1369` (dismiss/demolish), all `notice=""`. The setter gives the empty string the normal 3 s deadline (`:58-66`) and `NoticeAt` (`:2142`) returns it before it looks at the active mode.

Scenario: tap SELECT on. The top line is empty for 3 s, then `SelectOnNotice` (how tap and box work) appears late. The same happens to the placement instruction, the armed prompt, the Build sheet hint and the pause hint. The command card or the armed banner covers some of these; SELECT has no other copy.

Why the fixture passes: `Editor/FirstMatchFixtureVerifier.HudAnswers.cs:74-83` asks for the prompt at `expiry + 30f`, never right after the action.

Follow-up: an empty notice should expire at once (`noticeUntil=0`); assert `HeaderText` immediately after each of these actions.

### F-02 Medium, confirmed: an off-screen attack hides the answer to the player's own tap (AI-447)

`FirstMatchRuntime.cs:1250-1251` draws no toast while `headerAttack` is true, and the header shows the attack text instead of the notice (`DrawAttackAlert`). With a sheet open the edge arrow cannot be drawn, so this is the normal case there.

Scenario: under attack off screen, open RECRUIT and tap a hero. `Runtime/FirstMatchRuntime.Recruit.cs:168` asks for a second tap through the notice and a toast only; both are hidden and nothing on the row changes. The player taps again because nothing seemed to happen and buys a 460 gold hero. "Population full" and other refusals are hidden the same way while the alert lives.

Follow-up: let confirmation and refusal toasts through, or draw the attack text elsewhere while a sheet is open.

### F-03 Medium, confirmed: with the economy panel open, the map cannot be panned, pinched or boxed (AI-078)

`Runtime/FirstMatchRuntime.EconomyInfo.cs:98-102` takes ownership of every press on land while the panel shows. A drag sets `economyMoved`, so it does not close the panel (`:113`), and the camera never receives it: `FirstMatchRuntime.cs:194` cancels the touch arbiter, `:239` returns before the mouse gestures, and on Web `FirstMatchCardTouch.jslib` keeps the contact and sends phase 3 on a second finger.

Scenario: tap GOLD, then drag the map to look around. Nothing moves and the panel stays. Pinch does nothing either.

Test gap: `Editor/FirstMatchFixtureVerifier.EconomyInfo.cs` never calls the press, move or end handlers; it checks models and rectangles only.

Follow-up: own only a clean tap on land; pass a drag or second finger to the camera (or close the panel on it).

### F-04 Low, confirmed by arithmetic: resource tap targets cover part of the top line on wide screens (AI-078)

`FirstMatchEconomyInfo.ResourceTarget` spans `InsetT .. InsetT+ControlH`; in the wide layout the notice starts at `InsetT+42` (`FirstMatchHud.cs`, `wideNotice`). Desktop 1920x1080 overlaps by 6 units. Landscape 844x390 has `ControlH` about 91, so about 49 of the header's 69 units under the badges go to the panel, including the LAST ATTACK chip. The fixture checks portrait sizes only.

### F-05 Low, design question: the repair estimate replaces the whole selection panel (AI-078)

`FirstMatchRuntime.cs:2064` returns after `DrawRepairInfo`. A damaged own building loses its HP bar, portrait, builder line and the Town Hall "Upgrading" line. The card documents the portrait and status change; the lost upgrade progress and bar may not be intended.

### F-06 Low, confirmed: a second `PlayerPrefs.Save` on every autosave (AI-078)

`CacheIncome` (`EconomyInfo.cs:45-54`) runs inside `Save()`, which fires every 20 ticks, and flushes PlayerPrefs again after `MatchSaveStore.Save` already did. On Web that is two IndexedDB syncs per second, plus a `MemoryStream` and base64 string. Frame cost not measured. Follow-up: set the key before the save store's flush, or drop the second flush.

## Checked and no defect found

- AI-078 online: the income and worker counts use the local seat (`RoomMatchView.Stats` maps the seat; the shadow copies order, resource and cargo type). A new or loaded match resets the window; a stale cache is refused by save stamp, tick and totals.
- AI-078 repair numbers: pulse count, wall stone-only cost and fortified pulse match `RepairTick`. Estimated Arial Bold widths for the two repair lines at 360x640 (237 units) fit the 272 unit column.
- AI-447: the group hint keeps only the captured finger; an existing world drag continues. STOP text is wired for both seats.
- AI-436 (`fe867074`, merged `ae269a34`): oracle and Quantum `BuildRules`/`StructureRules` use the same integer difference formula; the legacy slice defers hits. Not re-run.
- AI-272 (`b2acf617`, merged `ae269a34`): votes go through compare-and-swap, only the old seat 0 commits, the new room checks setup and seat, failures end in a shown state, army groups and income reset with the new state. Source read only; the checkpoint records a passing two-client rematch.

## Unmerged leftovers

`git cherry` and a line-by-line search of each branch diff against `ai-004-first-unity-match` sources. Nothing was deleted or changed.

| Branch or worktree | Verdict | Evidence |
|---|---|---|
| codex/ai-227, 228, 229 | On main | codex-inbox: "coordinator merged ... milestone 20". Only 4, 1 and 3 added lines differ (later rewording). |
| codex/ai-242, 243 | On main | `65db4190` and the "Merge gated" commits. Differences are in files changed later (WallTerrain, nav). |
| codex/ai-259 | On main by another route | `ceb32280 fix(ai-259): finish HUD follow-ups`; remaining lines are older layout values. |
| codex/ai-260-nav-invalidation-repair | On main | backlog-archive: "Done, merged: the -repair branch"; files now in `QuantumSim/Simulation/Nav/Core`. |
| codex/ai-261 | On main | `Concealed`, `ambushRevealedUntil` and the ElfAmbush fixture are present. |
| codex/ai-265 | On main | HUD slice `ca2ead28`. The card stays "Partly done" for ground values and fog edge, which this branch does not contain. |
| codex/ai-275 | On main by another route | AI-270 `DrawOpponentLine`: clock, opponent race, seat colour. |
| codex/ai-296 | On main by another route | `8731a3a7`: fog reset and deferred destroy are present. Its extra `WorldCombatTest` case (mid-array death with a Hall death) is not on main; small optional test to port. |
| codex/ai-303, 304, 305 | On main by another route (Claude rebuilt) | `ea578aef`, `e0ce0797`, `400d2f56`. |
| codex/ai-428-match-settings | On main | `git cherry` shows no unique patch; `f8f5d652`. |
| q-x/ai-232, 233, 234 | On main | codex-inbox: "Done, merged"; tables now in `QuantumSim/Data`. |
| q-x/ai-238 resume checkpoint | Superseded | AI-238 Done (`e164be1b`, `7e9c8de8`). |
| .tmp/codex-ai-260-unity (uncommitted) | Superseded | Parallel first implementation; the -repair branch was chosen. |
| **.tmp/codex-ai-297-unity (uncommitted)** | **Useful and missing** | Main still has five strategies, a map-derived choice and only the hero difference (`FirstMatchComputer.cs:8, 75-131`). The WIP has the explicit `Auto` setup, rush, defensive, expansion and counter behaviour of the AI-297 ruling: exactly what backlog AI-136 lists as left. 6 files, never built or tested; `git apply --check` fails on the current tree (base `05aee59`, computer since changed by AI-353/373/398/445). Use as reference under AI-136. |
| **.tmp/codex-ai-306-unity (uncommitted)** | **Partly useful** | Saved groups are superseded by AI-434. Not on main: one-tap unit-type chips (army tiles are draw-only) and a touch-down target preview, both inside open card AI-306. Never compiled; base is old. The AI-306 backlog line "No troop bar, groups or replenish" is out of date about groups. |

## Not checked

- Nothing was built, run or seen: no Unity fixture, pins, world parity, WebGL, browser, phone or live online room.
- AI-078 deposit tap (`c/ai-078-deposit-tap`, Claude's part) was not reviewed beyond the merged HUD code it touches.
- AI-436: goldens, the Unity log, fortification credit on a tower under construction, and the 60-match loss figures.
- AI-272: WebGL driver behaviour, timeouts and reconnect paths were not exercised.
- Codex's earlier cards (AI-425, 429, 434, 435) were outside the scope.

## Exact next action

The coordinator cards F-01, F-02 and F-03 for a Game Coder, and links the AI-297 WIP from AI-136 before any worktree is cleaned.
