# AI-518 | One hero at a time, also at sea

**Implemented. Unity gates pending.** Owner is the AI-518 coder. Branch `codex/ai-518-hero-at-sea` starts at `int/batch6` (`587a95e3`). Regression `99a72b41`, fix `80181c6f`.

A living on-map or embarked hero, or a hero queued at a living Hall, occupies one slot for its own side. Both simulations reject a second purchase with `hero_limit`. Sinking the Transport frees the slot. Existing save and Quantum fields carry the state. Costs, timings, XP awards and schema are unchanged.

Recruit rows, Hall labels, the hero-fallen watch and the offline Hero stands medal use the same living-hero rule. The online result table has no hero status field. Skill buttons and casts require an on-map hero. Boarding preserves cooldowns and lets their clocks run. A shot launched before boarding can still earn hit XP, including a level-up HP increase in cargo. Nearby kill XP and regeneration require an on-map hero.

**Changed files.** The editor verifier and its HeroAtSea fixture, offline Troops, Heroes, Abilities, Kits and Computer rules, Runtime recruit, Hall and loss views and Medals, and Quantum BuildProduction, WorldHeroes, WorldAbilities and WorldKits.

**Evidence.** The focused fixture failed before the fix for an embarked hero and a reloaded embarked hero, then passed as `hero_at_sea=1` on Windows with .NET 5. The fixture also covers side ownership, sinking, buying back, queued rejection, cast eligibility, hit XP and cooldown retention. The headless run used JSON field serialization. The Unity entry uses MatchSaveStore. The determinism lint passed for 50 simulation files with the existing checker built against the available .NET 5 SDK. The prescribed `qc.sh codex-ai-425` reported seven missing-WKeep errors with this worktree's generated sources, reproduced on the base commit. The same QC project compiled the changed Quantum sources using the coordinator's existing ai-410 reference sources with 0 errors and 6 warnings.

**Unity and parity pending.** Editor 6000.6.5f1 was available. No player build or Unity run was performed. World parity needs current generated Quantum code and an Ashford replay that boards, rejects training, unloads, boards again, sinks, then permits one replacement and rejects a second queued hero. Compare command outcomes, bank and reservations, hero and cargo state, and timer/XP transitions against the oracle. The replay check needs explicit expected outcomes so identical rejections on both sides cannot hide a bad setup. Save reload and UI are covered by the Unity fixture and playtest, outside the replay.

**Next action.** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and checks `hero_at_sea=1` and the existing pinned lines.
