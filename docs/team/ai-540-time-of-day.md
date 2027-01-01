# AI-540 Campaign time of day

**Status:** Implemented on `codex/ai-540-time-of-day`. Unity acceptance pending. Owner Codex. Base `d8a8271f` (batch 7).

Campaign terrain used the same lighting palette in every mission. Each campaign entry now carries its own tint. The Silent Bell and Eyes in the Reeds use morning, Smoke at Ashford and The Empty Camp use noon, The Iron Ships and Ring the Bells use evening, The Long Night uses night, and Under the Hill uses underground. These are presentation fields keyed by mission ID, so a normal match on a reused campaign map has no tint. No mission story or match rules changed.

`FirstMatchFlow.Campaign.cs` stores the palettes. `AshAndIronPresentation.cs` draws a single overlay above flat ground detail and below fog, units, rings, bars and text. It reuses the fog mesh and Unity's built-in white texture. `FirstMatchFixtureVerifier.MatchStart.cs` adds `campaign_ground_tint=1` for render order, one material pass, palette changes and removal on the same prepared world.

| Tint | Minimum contrast retained vs noon | Minimum visible-to-explored contrast, soft / classic fog |
| --- | ---: | ---: |
| Morning | 88.50% | 1.416 / 1.460 |
| Noon | 100% | 1.369 / 1.411 |
| Evening | 84.89% | 1.388 / 1.428 |
| Night | 83.35% | 1.356 / 1.397 |
| Underground | 83.97% | 1.366 / 1.405 |

Node swept all 16,777,216 8-bit RGB ground colours using rounded source-over blending in the project's gamma colour space. The reported lower bound is the smaller ratio of the two ground luminances plus 0.05, in either direction. That bounds the retained luminance contrast for any unchanged opaque unit pixel. Night also retained at least 82.66% versus untinted ground. Fog figures are the minimum across seven terrain swatches using the existing explored alpha values of 88 and 96. This models compositing before GPU and phone display checks.

**Match hashes:** No expected values changed. No match hash is expected to move because only presentation code and an Editor fixture changed. Unity pins are pending.

**Offline checks:** .NET 5.0.401 built MissionLab with zero warnings and errors. Its aggregate run recorded 108/108 victories for Missions 1–3, then exited at its unsupported `c1-05` scripted-player case. The focused run returned `MISSION_OK mission01=1`. The diff and strict UTF-8 report checks passed.

**Unity gate:** Unity 6000.6.5f1, WebGL portrait at phone zoom. Check palette distinction, visible versus explored land, and unchanged unit colours, rings, bars and text. Use the Frame Debugger to confirm one extra ground draw in campaign and zero in a normal match. Batch 7 has no playable mission scripts for The Long Night or Under the Hill. Check their live maps after those scripts land.

**Next action:** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on the integration branch and check `campaign_ground_tint=1` and the existing hash pins.
