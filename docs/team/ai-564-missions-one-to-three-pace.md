# AI-564 | Missions 1 to 3 pacing

**Status.** Data changes and offline checks complete. Human pacing is open. Codex owns this card on `codex/ai-564-missions-one-to-three-pace`. The base, `codex/gathered` at `f812f669`, includes `int/batch7` and AI-554's Millbrook tuning.

**What was missing and what changed.** In Millbrook, Wat's rescue now counts as a second optional objective. The mill stores reward a search after the rescue with local healing. In Reedmarsh, Gammer Oll's rescue counts as a second optional objective and opens a place to patch up. A Scout can find the marked back bank without revealing the chief's fire. The fire has a front picket and an inner guard. In Ashford, clearing the pens earns an optional objective and a place to dress wounds before the hall assault. The hall guard counterattacks once the hall takes damage. The three mission definitions keep the approved names, story beats and unit rosters. Older in-progress saves for these missions restart under the new revisions.

**Measured.** Windows, .NET SDK 5.0.401, 12 paired seeds or variants per profile and difficulty. Each cell gives mean victory seconds before → after, with wins out of 12 in brackets. Dialogue stops and human deliberation are outside these times.

| Mission and profile | Easy | Normal | Hard |
| --- | --- | --- | --- |
| 1 Road | 107.8 → 107.8 [12→12] | 130.3 → 130.3 [12→12] | 144.6 → 144.6 [8→8] |
| 1 Finds | 145.3 → 145.5 [12→12] | 172.6 → 172.0 [12→12] | 180.5 → 180.5 [12→12] |
| 1 Careless | 146.8 → 146.8 [12→12] | 151.4 → 151.4 [12→12] | 155.6 → 155.6 [12→12] |
| 2 New | 79.3 → 81.2 [12→12] | 90.1 → 90.3 [12→12] | 102.4 → 100.9 [6→11] |
| 2 Average | 71.1 → 73.9 [12→12] | 79.1 → 80.9 [12→12] | 86.5 → 86.6 [11→12] |
| 2 Good | 65.5 → 67.5 [12→12] | 75.2 → 76.5 [12→12] | 82.9 → 83.4 [12→12] |
| 3 New | 582.0 → 580.1 [12→12] | 584.4 → 583.2 [12→12] | 610.5 → 610.1 [8→10] |
| 3 Average | 375.3 → 374.8 [12→12] | 376.4 → 375.6 [12→12] | 461.4 → 416.0 [4→6] |
| 3 Good | 263.7 → 264.6 [12→12] | 268.7 → 267.6 [12→12] | 289.7 → 278.6 [12→12] |

**Checks and hashes.** Focused mission fixtures, local healing and Scout discovery passed offline. Nine sampled Easy skirmish hashes were identical across First Land, Ashford Original and Ironbreak Pass. The initial Easy campaign hashes moved for `c1-01` (`5320902fe33479cf` → `bd7cf0114030d6c4`), `c1-02` (`9e468a31c333ea18` → `4ba93c5520d6480e`) and `c1-03` (`28d24a26d6a4bafa` → `becd432904945ddf`). Mission revisions and goal and trigger arrays contribute to the hash. Guard placement and orders can also change the battle state. All 108 terminal hashes for each of Missions 2 and 3 changed. Expected hashes remain untouched.

**Unity gate and exact next action.** The coordinator runs one portrait WebGL playthrough of Missions 1–3 on Easy in Unity 6000.6.5f1, checking the new goals, reward props, fog and star results while recording active play and elapsed time. Mission 1's Easy finds route is still short of 170–200 s, Reedmarsh's 5–7 human minutes remain unverified, and Ashford's Good bot still averages under 5 minutes against the 8-minute target.
