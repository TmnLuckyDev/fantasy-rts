# AI-597 Random matches on today's rules

**Complete offline.** Owner Codex. Base `ai-004-first-unity-match` at `bd64382b`. Dependencies none. The sweep found no rule faults. No online rule or skirmish hash changed, so the room version can stay.

The lab allows only friendly workers to occupy walls and buildings. Focused checks passed for placing a wall under a friendly worker, crossing that side's wall, and ordering an idle worker out of a farm inside a closed ring of friendly walls. The random players use standard kits and can order signature casts, skill learning and casting, and fallen-hero purchases.

**Measured on Windows x64, .NET SDK 5.0.401 and runtime 5.0.10.** All 1,200 matches passed across the six selectable maps, five races and both progression settings. Both seats cast every starting hero's signature, with 1,300 accepted casts across ten heroes. All 288,572 replayed tick hashes matched. The lab aggregate moved from the preliminary `d01a5cae4755e0e2` to `1da04deee98770f6` when standard kits were included in the seeded starting states. The short random runs recorded zero accepted kit-skill orders or buybacks. The focused case learned and cast Rallying Horn, bought back the fallen hero at Hall level 1, and verified the returning hero retained the skill. The existing AI-586 replay finished at its pinned hash `0062ba4d403cec5b`. The Release build and the runtime duplicate-member and fixture-reference checks passed.

**Unity gate pending.** Unity 6000.6.5f1 still needs to show the worker leaving its own wall enclosure on the mobile two-client skirmish build. The lab exercised the offline simulation.

**Next action** In a two-client Unity skirmish, order an idle guest worker out of a closed ring of its own walls and confirm both clients show it outside.
