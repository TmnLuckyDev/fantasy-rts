# AI-584 | The Iron Ships and Ring the Bells

**Status** Ready for coordinator integration and Unity verification. Owner Codex. The branch starts at gathered `17384a3f`, which includes AI-558 and AI-559.

The Narrows release had three timed lines that delayed the result. The opening now names Gull Narrows, Corven and the captives. The transport is required to cross, Oll and the beacon reward the detour, and the tower landing, ore yard and guarded captives read as distinct fights. The captives camera holds for three lines that send Aldren after Corven. At Ironbreak, the toll, healing shrine, road post and side watch lead into the larger fort fight. Hall II brings Wat, Bess, Oll and Tam. Spared workers and the lit beacon bring supplies. Three lines at the bell close the Human story and point Gorak home. The campaign page shows the collected stars. The supplies and stars stay in campaign mode.

**Director runs** Seed 15 Normal finished in 89.7 s and 227.1 s. The longest gaps between dialogue, kills, recruits or completions were 20.4 s and 28.0 s. Aldren led the assaults. Two kits showed War Cry, Rallying Horn, Shoulder Charge, Brace and Banner Plant. Last Stand fired in a winning Hard Narrows run on seed 3. Hard Ironbreak seed 29 reached 45.5 s between beats. The seed sweeps also exposed stalls at Narrows waypoints and long holds in the Ironbreak benchmark's build-up.

**Seed sweeps** 30 per cell on Windows with .NET SDK 5.0.401 at 20 ticks/s. Before `ef13d2c5`, after `912a14cd`. Each cell lists wins / mean elapsed seconds / hero alive at finish / mean units lost, before to after. Time includes failed runs.

| Mission / difficulty | Direct | Reinforced | Explorer |
| --- | --- | --- | --- |
| 7 Easy | 30/95.1/30/1.0 -> 29/103.1/30/0.4 | 30/93.7/30/0.9 -> 30/68.9/30/0.1 | 29/130.9/30/0.6 -> 29/108.7/30/0.2 |
| 7 Normal | 30/106.6/30/4.6 -> 30/87.3/30/3.4 | 30/95.6/30/2.2 -> 30/72.1/30/1.2 | 27/171.0/30/1.4 -> 29/108.2/30/1.2 |
| 7 Hard | 18/306.6/14/9.6 -> 25/174.1/25/7.7 | 29/121.4/29/4.9 -> 29/100.8/29/3.9 | 26/178.2/30/3.2 -> 26/159.3/30/2.6 |
| 8 Easy | 30/786.1/30/2.0 -> 30/787.6/30/2.8 | 30/769.4/30/0.6 -> 30/773.3/30/0.4 | 30/768.2/30/0.6 -> 30/766.8/30/0.5 |
| 8 Normal | 30/828.0/30/14.9 -> 30/792.8/29/8.3 | 30/772.5/30/2.9 -> 30/774.0/30/3.0 | 30/769.0/30/1.9 -> 30/767.0/30/2.1 |
| 8 Hard | 30/925.1/30/32.2 -> 29/949.5/28/38.3 | 30/776.4/30/6.0 -> 30/775.7/30/5.3 | 30/764.0/30/2.9 -> 30/768.2/30/2.7 |

Narrows wins rose from 249/270 to 257/270 and losses fell in all nine groups. Ironbreak moved from 270/270 to 269/270. The direct Normal player lost 6.6 fewer units on average. The direct Hard player lost one more match and averaged 6.1 more casualties.

**Checks and hashes** Release build clean. `mission_seven=1`, `mission_eight=1` and the extracted campaign-save fixture passed, with a JSON stand-in for Unity. All 108,009 ordinary match trace lines matched. Expected pins stay untouched. All 18 seed-15 scenario hashes moved (both missions, three players and three difficulties) because of revision 3, changed trigger and dialogue state, and changed encounters or callback timing. Exact pairs are in the results commit.

**Unity gate** In Unity 6000.6.5f1, run the editor fixture and check portrait WebGL crossing, hero skills and camp readability, closing framing and Skip/reload, one bell chime, and the won page after saving. No Unity target was built here.

**Next action** Coordinator applies AI-584 to the current gathered tip, preserving AI-557's scouted gate and AI-560's recovery behavior.
