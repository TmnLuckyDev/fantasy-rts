# Building an Ash & Iron mission

## 1. Files to work from

Paths start at `unity/Assets/AshAndIron/`. Use the live campaign on `ai-004-first-unity-match` for implementation and the approved AI-520a story for copy. AI-520b and the mission reports describe earlier builds.

| File | What belongs there |
| --- | --- |
| `Simulation/MissionNN.cs` | One `MissionDef` with stable mission and map IDs, revision, two seats (0 player, 1 enemy), races, banks (gold/wood/stone), placements, areas, gates, goals and ordered triggers. Keep definitions flat in `Simulation/` for the headless build. |
| `Simulation/FirstMatchCampaigns.cs`, `FirstMatchMission.cs` | Register the definition as a chapter in its campaign's ordered list. `FirstMatchMission.cs` defines the DSL, goal states and saved mission data. `FirstMatchMission.Rules.cs` handles the player allowlists, skill kit and keepsakes. `FirstMatchSimulation.Mission.cs` runs placement, triggers, standing orders and recovery. Campaign launches use the offline simulation. |
| `Maps/Resources/AshAndIronMaps/<id>.map.txt` | Generated terrain and its Unity `.meta`. Draw campaign-only maps in `unity/QuantumSim/Tools/CampaignMap/maps/` using the campaign's map prefix and use the [CampaignMap workflow](../../unity/QuantumSim/Tools/CampaignMap/README.md) to generate and check the map. A map with a registered campaign prefix loads outside the skirmish picker. A mission can also reuse an existing map ID. |
| `Runtime/FirstMatchFlow.Campaign.cs` | The flow reads titles, tint and defeat copy from the campaign's chapters. Opening text and goals come from the mission. `FirstMatchRuntime.Campaign.cs` and `FirstMatchRuntime.TalkScene.cs` present goals and talk. `FirstMatchRuntime.Props.cs` draws props. |
| `Runtime/CampaignStore.cs`, `MatchSaveStore*.cs`, `Simulation/MatchHash.cs` | Progress, prior choices, hero carryover and separate `.mission` saves. A win earns one star. Completing all optional goals earns another, and doing both within `targetTicks` earns the third (zero removes the time requirement). A mission with no optional goals has one star available. |
| `Editor/FirstMatchFixtureVerifier.MissionNN.cs`, `FirstMatchFixtureVerifier.cs`, `unity/Tools/MissionLab/MissionLab.csproj` | Write a timed mission fixture, register it in `RunOpeningEconomy` and include it in MissionLab for headless use. APIs a Unity Editor fixture calls across assemblies must be public. |

Use `Put(0, "Footman", x, y, "watch")` and `Area("ford", x, y, width, height)` in map cells. Map markers need matching script areas. Check placements, footprints, area centres and routes. `.Shows("chest")` places a script prop at the centre, separate from map scenery. Other keys are `cart`, `shrine`, `cage` and `bell`. New `.meta` GUIDs are unique and exactly 32 hex digits.

`Hold` posts guards, `Patrol` shuttles between post and area centre, `Attack` advances, `Free` clears scripted orders, and `Land` unloads a Transport. With `computer = true`, check each enemy plan. Scripted guards stay out of AI waves. `.From(MatchSetup.Normal)` includes Normal and Hard. `Named` sets name, portrait and local HP bonus. Null allowlists open all entries, empty lists open none. Normal prerequisites still apply. Hero progress carries through authored floors and caps. The briefing accepts kit picks. Test without keepsakes.

`heroMayReturn` enables full-price buyback of the campaign hero at any hall tier. Without it, a fallen hero loses before triggers run. For base missions, `heroNeededUntil` marks when a hero-dependent goal stops needing recovery and `recoveryUntil` marks when the scripted ending can finish without units.

### Adding a campaign

1. Add a `CampaignDef` to `FirstMatchCampaigns.Shipped` in `Simulation/FirstMatchCampaigns.cs`. Give it a stable lowercase ID using letters, digits and hyphens, a title, subtitle, player race and unique map prefix. Add its speaking names and hero kinds to `Heroes`. Chapter `skills` and `defaultKit` narrow or order that hero's existing skill pool.
2. Add the campaign's `MissionDef` files and list their `CampaignChapter` entries in play order with titles, RGBA ground tints and any defeat lines. IDs are globally unique and stay stable across revisions. Seat 0 uses the campaign race. Seat 1 defaults to the opposing race or takes the mission's explicit `race1`. Reuse a registered map or add a map and its Unity meta using the campaign prefix.
3. Declare any keepsakes and prior-choice rules using source and target chapters in that campaign. Use distinct keepsake bits within the campaign. Evaluate `EarlierChoice` at opening and use an `After` trigger for later effects. Each campaign gets its own progress and resumable slot automatically. The chooser appears once two campaigns have a loadable chapter.

<div style="break-before: page; page-break-before: always;"></div>

## 2. Conditions, actions and text

Import `MissionScript` statically. `On` tests one condition and fires once. `After(i, ...)` waits for trigger `i` and starts any `Time` clock there. `.AlsoAfter(j)` adds a prerequisite. `.Unless(k, l)` blocks if either fired. `.While(condition)` checks a second condition on the firing tick. Use it for positions that must still hold when an action runs. Later triggers see earlier effects that tick. Put loss and deadline ties before wins and closing actions before results. Raise `revision` for incompatible placements, goals or triggers so resume asks for a restart. Dialogue stores trigger and action indices with stride 64.

| Condition | Example and meaning |
| --- | --- |
| `Time` | `Time(7 * Second)` waits seven simulation seconds from start or `After`. |
| `Reach` | `Reach("ford", Hero)` needs one matching living actor in the area. A tag or kind can replace `Hero`, and the third argument sets the seat. |
| `AllReach` | `AllReach("ford", "refugees", "guide")` requires every living unit with those tags to be on the ground inside the area. Each tag must have been registered first. Dead units are ignored and embarked units count as missing. Use `Goal(text).CountMissing(condition)` to show the live count on the active goal after those tags register. |
| `Stands` | `Stands("Farm", 2)` needs two completed player Farms. |
| `HallLevel` | `HallLevel(2)` needs the selected seat's headquarters at level two or higher. |
| `Dead` | `Dead("camp")` needs every actor with the registered tag gone. An absent tag never passes. |
| `Lost` | `Lost("villagers", 3)` needs at least three losses under that tag. |
| `Hit` | `Hit("guard")` finds a tagged actor below full HP or gone. It is a state check. |
| `CampaignChoice` | `EarlierChoice(CampaignChoice.LitBeacon)` checks the supplied earlier choice bit. |
| `NoRecovery` | `On(NoRecovery(), Lose())` is the legacy Mission 8 save slot. The core recovery check after authored triggers handles defeat. |

| Action | Example and meaning |
| --- | --- |
| `Spawn` | `Spawn(0, "watch", x, y, MissionOrder.Hold, null, "Footman")` places a unit. `SpawnAboard(0, "ferry", "watch", "Footman")` uses a living friendly tagged Transport with room. |
| `Say` | `Say("Oda", "The bridge is clear.", "oda")` queues a top-row line if a tagged Oda lives. Omit the tag for unconditional narration. |
| `Talk` | `Talk(Tell("Oda", "The bridge is clear.", "ford"))` pauses play for a scene. `ClosingTalk(...)` keeps the framing. `Tell` can look at an area, tag or `Hero`, and can cue a `lightProp`. |
| `Reveal` | `Reveal("ford")` marks cells explored. Sight still comes from normal fog rules. |
| `Show`, `Done`, `Fail` | `Show(0)` activates a hidden goal. `Done(0)` completes it. `Fail(1)` fails it. `Goal(text, clock: i)` links a countdown to a timed trigger. |
| `Give`, `Open` | `Give(0, wood: 60)` grants resources. `Open("Barracks")` unlocks an allowlist entry. `Open(HallId(2))` unlocks that hall upgrade. |
| `Prop` | `SetProp("chest", MissionPropState.Open)` changes the saved prop state (`Closed`, `Open`, `Lit`). |
| `Release`, `SendAttack` | `Release("guard")` clears the scripted order. `SendAttack("guard", "ford")` redirects the tagged group. |
| `Heal`, `LevelUp` | `Heal("ford")` restores living player units in the area. `LevelUp(2)` raises the first living player hero to at least level two. Keep the requested level within the authored cap. |
| `Win`, `Lose` | `On(Dead("fort"), Win())` and `On(Dead("home"), Lose())` end evaluation. Active main goals follow the result. Optionals keep their scripted states. |

Write short, original UTF-8 lines in character and action-led goals with approved names. The briefing takes two lines and opening `Show` goals from `Time(0)` triggers without an `After`. Keep the briefing spoiler-free. Discover side goals in play. Guard stale lines with tags or `Unless`. Check glyphs and two-line paging at both portrait text sizes. No farm hints or advance attack warnings. [AI-565 text inventory](ai-565-campaign-text-table.md)

<div style="break-before: page; page-break-before: always;"></div>

## 3. Traps, measurements and handoff

| Earlier mission work | Check the live behavior |
| --- | --- |
| AI-526, The Silent Bell | Clear the camp first as well as last. Victory still needs the bell and pen rescue. Test both detours and suppress a companion's line after death. |
| AI-545, Eyes in the Reeds | Run all camp orders and the same-tick hero loss. Four Archers start on every tier. A minimum-tier filter cannot give Easy an exclusive extra Archer. |
| AI-542, Smoke at Ashford | Reach plus camp clear gates cart and toll rewards. Farm completion opens Barracks, and the first regular raid clear or 6:00 opens Pikeman training. Check scripted rush, idle loss and final talk before the result. |
| AI-546, The Long Night | Check the wagon in both orders and before the cutoff. The hold closes at 10:00 and wins at 10:30. Preserve the hall's timed win even if the army is gone. Dawn tint is a runtime rule. |
| AI-547, The Empty Camp | The hall fall opens the chest objective. Test loss of Aldren when he is still needed, the hall/chest same-tick path and a save during the arrest. Shared recovery now covers exhausted hero buyback. |
| AI-548 / AI-589, Under the Hill | The victory trigger checks Nera and the entire surviving escort at the tunnel on the same tick, after the exit watch and any cage pursuit. Check casualty tiers, approach order, re-entry and a full-party group order. Revision 2 retains its trigger and action indices. |
| AI-549, The Iron Ships | The fisher landing provides a ready Transport. Check water patrols, full cargo paths, Oll's landing and reload mid-crossing. The 15/12/10-minute deadline takes precedence if the last shed falls on the same tick. An earlier clear stops timeout during the ending. |
| AI-550, Ring the Bells | Both hall losses on one tick favor defeat. A tower shot can finish the fort. The framed closing Talk leads victory by one tick, and the bell has a line cue. Test a destroyed bell tower, exhausted recovery and a reload during Talk. |

From the repo root, run `dotnet run --project unity/Tools/MissionLab -c Release -- --opening-fixtures` (also `--middle-fixtures` and `--finale-fixtures`). For samples use `--opening-campaign 12`, `--middle-campaign 12` or `--mission-one 100 road finds careless`. Log revision, SDK, seeds, difficulty, command cadence, wins/losses/timeouts, hero HP/falls, unit losses, and longest gap with its event definition. On base maps time income, first recruit, raid contact and march. Report simulation seconds (`tick / 20`) separately from first-time portrait play including reading and planning.

- [ ] Check the start, route, every unlock/goal, both outcomes, skipped optionals, event-order ties and recoverability. Test paused scenes, construction and loaded ferries across arbitrary-tick reloads. Compare immediate and final hashes. Preserve expected pins and name any measured hash that moves, with scenario, tick and reason.
- [ ] Keep approved counts, names, story and balance. Workers gather on orders and can pass through their own buildings and walls without a gate. Other units cannot use that passage. Keep the enemy base hidden until scouted. Preserve building info → BUILD → repeat silhouette placement on lift → STOP BUILDING, and wall placement on lift.
- [ ] Keep sliding taps on the lower buttons (`FirstMatchRuntime.HudTouch.cs`), swipe-up group adds, automatic SELECT exit after a selection, and top-row messages. Preserve original assets, offline campaign, PvP-only online, no competitive purchases and no ads.
- [ ] Check UTF-8, partial runtime member uniqueness and fixture source literals (`python ../coordinator/srcchecks.py <old-ref>` from the card worktree). Have the coordinator run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and verify pins, save/retry/next mission, fog, art and touch on portrait WebGL.
