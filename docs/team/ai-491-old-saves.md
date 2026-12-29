# AI-491 — Old saved matches

**Complete in .NET.** Owner: Codex. Branch: `codex/ai-491-old-saves`, from `int/heroes2` at `bcffc05c`. Public release: `f9a027c3`, confirmed in the release checkpoint. Implementation and fixtures: `3967fc2b`.

AI-480 briefly saved halls with up to 2,250 HP. Before the fix, 13 of 15 saves from `5ba2839b` resumed with a hall above the current 2,000 HP maximum. `MatchSaveStore.Parse` now caps over-limit headquarters. Saved HP of 1,187, 1,500 and 1,937 stayed unchanged. The loader keeps saved hero skills, learn flags, cooldowns and active effects.

| Reader | Evidence |
| --- | --- |
| AI-491 | 375 saves from 25 Git-archived revisions loaded and advanced 3,000 ticks with the computer enabled. Sources include the public release, subsequent rule or save merges on paths to the integration base and the intermediate hall changes. All five races were sampled at ticks 30, 860 and 1,760 on First Land and Twinmere Basin. |
| AI-491 | Five additional public-release saves at tick 3,660 advanced to 6,660. All 20 saves written by the AI-491 build reserialized byte for byte and advanced 3,000 ticks, including five at tick 3,660. |
| AI-136 style branch, `faa149f2` | All 15 public-release saves defaulted to Balanced. All 15 saves from the style build round-tripped byte for byte, including three with Defensive selected. All 30 advanced 3,000 ticks. |

Scenarios exercised recruit and construction queues, army groups and rallies, wall upgrades, research, heroes and ferry cargo. The harness funded construction and spawned transports and passengers at the coast before boarding them through the game rules. Three small saves are stored in `Editor/OldSaves`. The focused Editor fixture compiled and passed under the headless harness with `old_saves=1`. Its five new Unity metadata GUIDs are unique and 32 hexadecimal characters each.

**Environment.** Windows, .NET SDK 5.0.401, offline Simulation with the WebGL save-store path and local substitutes for `JsonUtility` and `PlayerPrefs`. Archives, harness and logs are in `.tmp/ai-491-scratch`. Unity 6000.6.5f1's actual serializer, browser persistence and the full pinned fixture suite remain unverified.

**Next action:** run Unity 6000.6.5f1's `FirstMatchFixtureVerifier.RunOpeningEconomy` on this branch and confirm `old_saves=1` alongside the existing pins.
