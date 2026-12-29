# AI-514 Result buttons that stay put, and a word when your hero falls (2026-12-29)

Branch `c/ai-514-result-and-hero` from `int/batch6` (a2712137), code commit 914e7e39. Presentation only: no rule, save or checksum change.

## What changed
1. **Online result page.** Three fixed rows: REMATCH (turns into a dead "Waiting for your opponent", later "Starting rematch"), then CANCEL or the opponent's note, then BACK TO MENU. Nothing moves between states. The offline page has no REMATCH and its buttons were already fixed.
2. **Opponent left.** "Your opponent left the match." stands under VICTORY; the same words are no longer repeated below the buttons.
3. **Hero death.** "Aldren has fallen. Recruit again at the Town Hall for 460 gold, 80 wood." Below Hall level 3: "... Recruiting again needs Town Hall level 3 and 460 gold, 80 wood." Shown 6 s in the answer (toast) place, which outranks the attack words. Once per death, after it has held 10 ticks (online frames are predicted). Silent for the enemy hero, a dismissed hero, a hero aboard a Transport, a loaded match and a rejoin.
4. **Vanished skill buttons.** Their places give no tap and no right click for 0.5 s.
5. **Rematch colour.** The start line begins "You are red this time." when the colour changed.

Also fixed: the result buttons (online and offline) were 43 CSS px high at 320x568, deviceScaleFactor 2 (`48f / h.Scale`; now `48f * h.UnitsPerCss`).

New code is in `FirstMatchRuntime.Losses.cs`; checks in `FirstMatchFixtureVerifier.ResultHero.cs` (key `result_hero=1`).

## Evidence
- Fixture (quick.sh): `ONE_TEST_OK result_hero=1 rematch=1 online_menu=1 online_trouble=1 host_gone=1 small_screens=1 pages_fit=1 medals=1 recruit_order=1 easy_default=1 match_menu=1 result_best=1 comfort=1 result_buttons=1`. Button size and place are checked at 320x568, 360x640 and 412x915, deviceScaleFactor 1 and 2.
- Web build `AI018_WEBGL_BUILD_SUCCEEDED bytes=19340507`, wasm SHA-256 `2f90c1d4...8a35d`, in `.tmp/ai-404/unity/Builds/Web`.
- Live, two headless browsers, DPR 2, 127.0.0.1:4295 (`serve-cand.mjs`), A 360x640, B 412x915:
  - Double tap on REMATCH (0.6 s apart) by the host: stayed on the result, dead button, BACK TO MENU unmoved; the guest saw "wants a rematch".
  - Double tap by the guest: both entered round 1.
  - Round 2 start: "You are blue this time. Nera..." and "You are red this time. Vesha...".
  - Guest closed mid-match: VICTORY, "Your opponent left the match." under it.
  - No page errors, no mismatch in the console logs; last checksums read in round 0 were equal.
- Pictures and logs: `.tmp/ai-514-shots` (not in git).

## Not verified
The hero message and the dead skill-button places in a live match (fixture only; no hero died). The full fixture run and its pins (no rule code touched). Real phone. CANCEL tap after the move.

## Weak
- The empty rows on the result page (opponent left, ordinary states) are the price of buttons that never move.
- Any vanishing of the skill strip (also by deselecting) blocks its places for 0.5 s.
- The hero rule `HasHero` ignores a hero aboard a Transport, so a second one could be recruited then; seen while reading, not changed (rule).
- A dismissed-hero silence is set when the order is sent; a dismiss the online rules refuse later would keep that hero's death quiet.

**Next action:** coordinator merges `c/ai-514-result-and-hero` with AI-510/AI-511 and runs the full fixture gate.
