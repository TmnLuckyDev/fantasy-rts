# AI-582 | Finishing touches on Missions 1–3

**Status.** Offline polish complete. Codex owns this card on `codex/ai-582-polish-missions-1-3`, from gathered commit `17384a3f` with Batch 7 and AI-564.

- **The Silent Bell.** Millbrook’s missing bell gives Aldren his purpose on arrival. A guard moves from the outer fires into Rukk’s hollow to make the finale larger. Cart and mill detours bring Jory and Wat along for a later line, and Nera picks up the trail toward the reeds.
- **Eyes in the Reeds.** Nera establishes why Tam’s trail matters. The watch stone leaves the chief’s fire in fog. The Scout can find Oll’s dry back bank, and Oll can join the ford fight. The two western clears give Nera both skill points. The chief’s fire has the largest garrison, and the clears still work in any order.
- **Smoke at Ashford.** Corven and Oda fill the early building gaps. A Farm opens Barracks and the old pikes join when it stands. Bess speaks again if brought back to the hall, the pens rush the fight after contact, and the largest garrison holds the Great Hall. All three victories hold the camera for three lines and point to the next mission.

**Measured.** Windows .NET SDK 5.0.401 Release, 20 simulation ticks per second. MissionLab `--opening-campaign 30` compared `6482689e` with `fb19802b` using 30 paired policy seeds per player and difficulty, with timing variants in Ashford. Each cell gives wins out of 30 / mean victory seconds / mean final hero HP % / mean friendly losses. HP and losses include every attempt.

| Mission and player | Easy | Normal | Hard | What changed |
| --- | --- | --- | --- | --- |
| 1 Careless | 30/146/62/0.1 → 30/147/54/0.2 | 30/151/47/0.9 → 30/152/41/0.9 | 30/156/41/1.2 → 29/156/39/1.8 | 30 Easy wins held |
| 1 Road | 30/108/88/1.6 → 30/109/83/1.9 | 30/130/49/5.3 → 29/130/38/5.6 | 25/142/22/6.1 → 17/137/13/6.2 | Hard hollow tougher |
| 1 Finds | 30/147/93/1.0 → 30/148/91/1.3 | 30/172/66/6.6 → 30/172/62/6.6 | 30/180/45/7.0 → 28/179/36/7.0 | Detours help on Hard |
| 2 New | 30/82/100/1.1 → 30/81/100/1.0 | 30/90/97/4.3 → 30/89/97/3.8 | 29/99/42/6.4 → 30/97/52/6.3 | 30 Hard wins, +10 HP points |
| 2 Average | 30/74/100/1.1 → 30/74/100/1.1 | 30/82/98/3.6 → 30/81/97/3.4 | 30/89/72/4.9 → 30/88/73/5.0 | Fewer losses on Normal |
| 2 Good | 30/68/100/1.1 → 30/68/100/1.1 | 30/77/99/3.5 → 30/77/99/3.3 | 30/83/76/4.9 → 30/83/77/4.7 | Fewer losses on Normal and Hard |
| 3 New | 30/584/100/5.4 → 30/584/100/5.6 | 30/582/98/13.3 → 30/584/99/13.2 | 23/617/67/40.0 → 14/633/51/45.8 | Shorter early gaps |
| 3 Average | 30/375/100/3.7 → 30/375/100/3.8 | 30/375/97/12.2 → 30/375/92/13.9 | 17/416/58/45.4 → 9/418/46/47.6 | Normal cost more troops |
| 3 Good | 30/265/99/2.8 → 30/265/99/2.9 | 30/267/86/8.0 → 30/268/88/8.8 | 30/287/55/37.0 → 29/304/40/43.6 | All three casts on Normal |

The longest measured gaps between dialogue, friendly arrivals, building completion, visible damage or a result were 17.8 → 17.8 s, 19.5 → 18.4 s, 61.8 → 34.2 s in mission order. Runs over 40 s went from 90 to 0. All runs resolved, and all 270 Easy runs still won. Ashford Hard became costlier at all three skill levels. The three focused fixtures passed. Scripted runs cast both Millbrook skills and all three Ashford skills. A live Reedmarsh fixture used the Scout route and all three Nera skills. The longest dialogue line is 50 characters.

**Hashes.** All nine initial and 810/810 terminal hashes moved. Initial hashes below are in Easy, Normal, Hard order. Mission revisions, trigger state, skill levels and guard behavior explain the movement. Older in-progress saves for these three missions restart. Expected hashes remain untouched.

- `c1-01` `bd7cf0114030d6c4` → `82cba0acd6c05104`, `c85b9e087c652f1b` → `513a238115aa0465`, `5d87fc4e50aff3d6` → `4480e82456d0bf08`
- `c1-02` `4ba93c5520d6480e` → `69b0b68d46eed13e`, `67b1f6213243d0d9` → `aacaeaf46b16d599`, `87537b1ea91f8a9d` → `649554e272d6b225`
- `c1-03` `becd432904945ddf` → `bead8d66ba119f26`, `8cc30cc831d6dc6f` → `4df58fc2ac6d4830`, `8f7a9333b48dadd9` → `f9dc4e06c582f90e`

**Unity gate and exact next action.** The coordinator runs the Unity 6000.6.5f1 portrait WebGL playthrough of Missions 1–3 and records hero-led touch commands and skill use, Farm-to-Barracks build flow, the Scout route and fog, prop and sound cues, and the framing and timing of the opening and closing scenes.
