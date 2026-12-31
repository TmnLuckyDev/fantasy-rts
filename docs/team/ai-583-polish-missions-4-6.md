# AI-583 | Finishing touches on Missions 4–6

**Status.** Codex completed the offline polish from gathered commit `e645c386`. Unity acceptance and Pinewatch's Hard pacing remain open.

- **The Long Night.** The crossing used to sit through long pauses. Nera keeps the watch between raids, Wat answers for the wagon if he makes it home, and the recovered cart gives the existing stone reward. The strongest assault arrives at dawn with a warmer ground tint. The closing camera holds the bridge and points Aldren toward Gorak.
- **The Empty Camp.** A moving mine patrol breaks up two similar camps. Cold beds and ruts lead to the guarded hall, with the shrine and two Stables Knights useful on the way. Hob can remember Old Varr. The chest stays out of sight until the hall falls. Evening falls as the four friendly Knights ride in, and three framed lines end at the arrest.
- **Under the Hill.** Nera earns skill points at Aldren's cell and again at the rock face. The strongroom and Hob pay off in the escape. Existing guards converge at the tunnel, and opening Gorak's cages adds Venn's company. The latest won route sets who remembers the cages in the next briefing, while the best stars are kept.

**Measured.** Windows .NET SDK 5.0.401 Release, 20 simulation ticks per second. MissionLab `--middle-campaign 30` used 30 paired command seeds per player and difficulty. Each cell gives wins out of 30 / mean victory seconds / mean final hero HP % / mean friendly units lost. HP and losses include every attempt. Raw CSVs are in `.tmp/ai583`.

| Mission and player | Easy | Normal | Hard | What improved |
| --- | --- | --- | --- | --- |
| 4 New | 30/630/100/14.5 → 30/630/100/14.6 | 28/630/63/17.8 → 28/630/53/17.9 | 14/630/20/20.0 → 12/630/13/20.1 | Easy wins held and lulls shortened |
| 4 Average | 30/630/100/11.8 → 30/630/100/11.9 | 30/630/80/16.0 → 30/630/77/15.9 | 7/630/13/19.6 → 7/630/13/19.5 | Normal wins held and lulls shortened |
| 4 Good | 30/630/100/10.1 → 30/630/100/10.3 | 30/630/100/15.8 → 30/630/100/15.9 | 30/630/63/19.5 → 29/630/57/19.7 | Stronger dawn assault and shorter lulls |
| 5 New | 30/138/100/3.5 → 30/109/98/2.9 | 30/193/35/22.5 → 30/193/37/26.7 | 30/386/9/62.8 → 30/336/23/57.1 | Faster Easy and Hard clears |
| 5 Average | 30/121/100/2.0 → 30/93/98/1.8 | 30/277/91/20.5 → 30/242/62/18.3 | 27/486/66/41.0 → 27/377/57/34.9 | Faster Normal and Hard clears |
| 5 Good | 30/120/100/1.9 → 30/91/97/1.6 | 30/296/92/22.3 → 28/246/65/24.8 | 24/448/58/47.1 → 25/430/59/41.5 | Faster Normal victories |
| 6 New | 30/78/100/1.0 → 30/77/100/0.4 | 21/79/100/1.5 → 30/79/100/0.9 | 8/81/97/2.4 → 24/81/89/2.3 | Normal wins 21 to 30 |
| 6 Average | 30/127/100/0.0 → 30/126/100/0.0 | 30/128/100/0.0 → 30/127/99/0.5 | 30/138/94/1.6 → 30/130/95/1.7 | Faster Hard escort |
| 6 Good | 30/158/100/0.0 → 29/155/100/0.1 | 30/162/99/0.9 → 30/159/100/1.6 | 18/163/99/2.3 → 14/166/100/3.8 | Cages add a harder last fight |

Longest measured gaps between dialogue, arrivals, completions, visible damage or results were 94.25 → 37 s, 59 → 59 s, 64.75 → 24.65 s in mission order. Runs over 40 seconds went 270 → 0, 2 → 2, 2 → 0. Pinewatch had 9 → 10 attempts still running at the 26-minute cap. Its remaining long Hard lulls include regrouping before the second camp. Focused fixtures returned `mission_04=1 mission05=1 mission06=1`. Normal rehearsals cast every listed skill across legal kits, including both signatures. The cage choice passed both saved routes and a legacy record using the .NET JSON stand-in. Runtime and focused Editor fixtures compiled against Unity 6000.6.5f1 assemblies. Dialogue tops out at 48 characters.

**Hashes.** All nine initial hashes and all 810 end-of-run hashes moved, including capped runs. Mission revisions, trigger state and changed deployments or skill progression account for the differences. Existing expected values were kept. Older in-progress saves for these three missions restart. Initial hashes are shown in Easy, Normal, Hard order.

- `c1-04` `d3d33056c9bc51a8` → `ee23200e89c657f4`, `c4b2c8475e8d2b52` → `624a4ac3a75a013e`, `c32d369c11ae8168` → `87a76a4efa0e6d34`
- `c1-05` `be4c8402705790df` → `a1662c18d62868d0`, `5a7e9d6609547157` → `10b42fd28a8503e0`, `75b4c24d1d976271` → `cba38a8e3bc9e5e6`
- `c1-06` `1f8300b29f426ce5` → `f26800536aafdbe9`, `a002142d69b13d9f` → `e2a92b2e72bd53d7`, `57197adb11b4dcb4` → `61ff049de3c2c2b8`

**Exact next action.** The coordinator runs the Unity 6000.6.5f1 portrait WebGL gate from Twinmere through Gull Narrows, exercising both cage routes and checking the opening and closing camera, dawn and arrest tint, prop cues, hero touch skills and the carried briefing line.
