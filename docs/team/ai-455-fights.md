# AI-455 A fight you can follow

Branch `c/ai-455-fights`, from `b7d984be`. Drawing only: no rules, no Quantum, no saves. Not released, not pushed.

## Verdict from the pictures

**Somewhat better, not solved.** Sides are told apart at a glance, a fallen unit is now seen lying, and a hit shows. A 20 against 20 fight
is still one heap: big bodies (Grunts above all) cover each other, and the lunge is small inside it. A person has not watched it move.

## Kept

| Part | What | Judgement |
| --- | --- | --- |
| Muted enemy | Enemy unit bodies take 45 percent of the seat colour (own side 100). Collar ring, bars and buildings unchanged. | Clear gain: the red mass is gone. In grayscale the sides still differ mostly by ring and diamond bar ends, not by body. |
| Death | The baked death clip lies 1 s at full strength, greys, fades over 0.8 s (was 0.95 s in all), and draws under living units. | Clear gain in a small fight; mostly hidden inside a heap. |
| Hit | Struck unit flashes 0.1 s towards white (35 percent; 70 made white cut-outs) and is knocked back once (was a red tint and a shake). | Visible. |
| Lunge | The painted body moves 0.42 cells at its target and holds to 0.12 s, back by 0.3 s. Shooters kick back 0.12. | Seen in the duel series; weak in a heap. No side-by-side without it. |
| Crowd numbers | From 12 fighting units: 2 damage numbers instead of 4, font and impact smaller. | Calmer. |

## Dropped

Wider spread (fan radius 1.5 to 1.8 cells, spacing 1 x 1.35 to 1.15 x 1.5). Half-uncovered fighters moved from 77.4 to 79.9 percent
(Human against Orc) and 78.3 to 80.1 (Elf against Undead), the open Human fight fell from 85.4 to 82.1, mean drawn offset rose from 0.62 to
0.76 cells and held-spot swaps reached 0.48 of the 0.50 bound. `FirstMatchMotion.cs` is as at `b7d984be`.

The URL switches (`?no455=`) tried for side by side pictures did nothing in the release Web build and were removed.

## Verification

- `RunOpeningEconomy`: marker with `fight_read=1`, pins 841 of 841, none changed. `uncalled.py`: only `VerifyAi095UnknownKindFallback`, not from this card.
- Web build of `d53200ea`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22507013`; `Web.wasm.unityweb` SHA-256
  `99a5196e44bf72e977f4a6029df38f506103c3c5924e9be9724458b2f81d98da`, `Web.data.unityweb` `baaf1ec1a193cc82a55d7e926429645f86d91ae31b94871a4d4b57fafcf8163c`.
- `?art=classic`: one staged fight looks right (`classic/`).
- Editor frame time (`RunFightCost`, fighting units drawn at 60 fps with the fixed stage, two runs, this desktop):

| Units | Before ms per frame | After (`d0d5e42d`) |
| --- | --- | --- |
| 40 | 1.65 / 1.79 | 1.36 / 1.62 |
| 100 | 3.68 / 3.48 | 3.04 / 2.99 |

  No slowdown; the difference is within what this machine varies. The heap growth over the run is too noisy to compare (196 to 2220 KB before,
  772 to 1064 KB after); by reading, the card adds no per-frame allocation (materials are made once per atlas and seat).
- Not done: phone, a person watching motion, online view.

## Pictures

`.tmp/ai-400f/.tmp-lab/ai455/`: `fight.mjs` (staged duel, 8 against 8, 20 against 20 mixed, building; 360x640; 16 frames each),
`before/`, `after/`, `classic/`, `s-stills.png` (top before, bottom after).

## Checkpoint 2026-12-26

Status: done, waiting for a look. Next action: the game-playtester watches the 8 against 8 and 20 against 20 fights in motion on a phone
(serve `unity/Builds/Web` with `node unity/scripts/serve-web.mjs 4291`; the server is stopped) and says whether the hit flash and lunge read, or whether the heap needs AI-437's joint rule and drawing card.
