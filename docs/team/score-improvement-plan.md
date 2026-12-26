# How to raise the review scores (plan for next week)

2026-12-25. Game Architect. Suggested ID AI-458 (not yet in the backlog). Based on the [overall review](review-20261225-overall.md) and its four parts, [ai-052](ai-052-openings.md), [ai-437](ai-437-stacking.md) and the [backlog](backlog.md). Nothing was run or changed. All score changes are estimates, and the same reviewer can differ by about half a point between runs.

**Recommendation:** spend the week on what three reviews hit: fights you cannot follow, a first match that is lost in about 3 minutes, and a crowded screen. Leave terrain and new art for later.

**Already fixed in live f9a027c3** (not re-reviewed, probably worth about +0.5 where they apply): crowding, reading, buttons, camera and minimap, menus, feedback, first impression, HUD graphics.

## Proposals, best gain for the effort first

Lanes: cards with the same letter touch the same files and must run one after another. H = HUD, M = menus and result screen, F = fight drawing, R = rules (both simulations), A = map and art assets, B = build. The file split is from the architecture, not checked line by line. At most 2 Unity agents at once.

| # | What the player notices | Raises (estimate) | Size | Main risk | Card | Lane | You decide? |
|---|---|---|---|---|---|---|---|
| 1 | RECRUIT shows soldiers first and heroes last; buttons grey out when training is impossible | Recruiting 7 to 7.5, fun +0.5 | S | Little | new | H | No |
| 2 | A new player starts on Easy (Normal and Hard unchanged) | Fun 4 to 5, play again 4 to 4.5, first five minutes 5 to 5.5 | S | Good players must switch once | AI-401 | M | **Yes** |
| 3 | In-match menu with Resume, How to play and Exit that pauses a solo match; How to play becomes a short opening order (no farm hints); "LATER" boxes removed | Menus 5 to 6.5, accessibility 3 to 3.5, finished product +0.5 | S | A pause must not apply online | new | M | No |
| 4 | Fights you can follow: attack lunge, hit flash, visible death, wider spread, less red tint | Fight clarity 4 to 5.5, combat effects 4 to 5.5, phone readability 5 to 6, units +0.5 | M | Twitching; frame rate with many units. Drawing only, no stacking rule | AI-455 | F | No |
| 16 | **Your idea (2026-12-25):** pick a hero in the main menu and start the match with it (see below) | Heroes 5 to 6.5, race difference 5 to 5.5, fun +0.5, pace +0.5, first impression +0.3 | M | One strong unit can decide the first fight; both seats must get one; changes pace, computer and many pins | new, first step of AI-301 | M then R | **Yes** (details) |
| 5 | End screen shows match time and personal best; after a loss, "try one step easier" | Reward 3 to 4.5, play again +0.5 | S | Little | AI-457 | M | No |
| 6 | Less HUD: one message line, no repeated hints, slimmer top bar and hall panel, buttons of 48 px | Crowding 4 to 6, buttons 5 to 6.5, reading 5 to 5.5 | M | Bigger buttons take space, so both must be one card. Old pins move | new | H | No |
| 7 | More room at the start (about 9 of 14 instead of 9 of 10) | Economy 5 to 6, first five minutes +0.5 | S | Changes pace, computer and many pins | new | R | **Yes** |
| 8 | Army mix matters: first stronger ranged units, then a counter chain | Combat choice 4 to 6, player against player 4 to 5, race difference +0.5 | L | No safe numbers yet for Elf and Undead; race against race not measured | AI-052 | R | **Yes** |
| 9 | Soldiers go back to their order after a short chase | Control 6 to 6.5, fun +0.3 | M | Seen once only. Reproduce before changing anything (auto-fight already has a leash) | AI-454 | R | No |
| 10 | Minimap shows the explored land larger in the same box; camera cannot jump into pure black | Camera and minimap 4 to 6 | M | Taps on unexplored land must still reveal nothing | new | H | No |
| 11 | Explored land is less dark | Terrain 3 to 3.5, phone readability +0.3 | S | Explored and visible must still differ clearly | part of AI-456 | A | No |
| 12 | Real icons for resources and commands; lobby icons taken from the game sprites | HUD graphics 5 to 6.5, consistency 4 to 5 | M | Icons that need learning | new | H | No |
| 13 | Shaded team colour instead of flat slabs; a fixed "own side" cue for every race | Races and colours 5 to 6, buildings 6 to 6.5 | M | Re-bake of all races | new | A | **Yes** (own cue) |
| 14 | Sharper, varied ground, ridges that are not rows of one rock, a landmark per map | Terrain 3 to 5, style 5 to 6, maps +0.5, consistency +0.5 | L | Memory on old phones; readability can get worse | AI-456 | A | No |
| 15 | Shorter wait at first load | Loading 4 to 6 | M | What fills the 22.5 MB was not measured here | new | B | No |

## A hero from the start (proposal 16, the user's idea)

**Why it fits:** the gameplay reviewer never got a hero in either match, because it costs 460 gold and 80 wood against a 300 gold start. A hero from the first second gives the player a face, a skill to use and a reason to choose, and it adds no new button during the match.

**What the player does:** picks a race, then one of that race's heroes on the same menu page (portrait, name, one line about its skill). The choice is remembered. The hero stands beside the main hall when the match starts.

**Suggested rules, to be tested**

- Both sides always get one: the computer picks its own, and online each player picks theirs. No hero is bought or unlocked with money.
- The hero starts at level 1. Today a side can have only one living or queued hero. If that stays, a dead hero is replaced by recruiting one at today's price (460 gold, 80 wood), so losing it hurts but does not end the match.
- It needs room in the starting population, so build it together with proposal 7.
- The menu must not get more crowded: the hero choice replaces the description text on the chosen race card, or opens as its own short step.

**Order of work:** (1) measure with scripted matches what a level 1 hero does to the first fight, early attacks and seat fairness; (2) rules in both simulations, with the computer; (3) menu choice; (4) the choice in the online room. Choosing skills (AI-301, twelve skills already have rules) can later be added to the same place.

**Watch for:** early attacks almost never pay today (AI-052). A starting hero may help them, or may make the first fight decide everything. Measure before tuning army counters (8), since both change the same fights.

## Three quick wins to start with

1. **RECRUIT order** (1).
2. **In-match menu and How to play** (3).
3. **Easy for new players** (2), once you say yes. If you say no, take the result screen (5).

## First week

1. You playtest and answer the decisions below. Fold what you find into the order.
2. Quick wins: lane H does 1, lane M does 3, then 2 and 5.
3. Two Unity lanes side by side: **fights (4)** and **less HUD (6)**.
4. Without Unity, beside them: balance measurements for Elf and Undead (first half of 8). No rule change yet.
5. If there is room: population (7) together with the starting hero (16) if you say yes to it, first as measurements without a rule change; then reproduce the chase (9), then lighter explored land (11).
6. End with one frozen build and two separate gates (gameplay feel and visual), then your playtest. Run the full four-part review again only after that.

**Later:** minimap (10), icons (12), team colour (13), terrain (14), loading (15), the actual balance change (8), new Elf and Undead building shapes (not listed: large art work).

## Not worth it now

- **The side-step rule against stacking (AI-437) on its own:** halved sharing, but twitched and made only 0 to 3 percent more soldiers visible.
- **A hold-position button and marks on unattended building sites:** put more on the screen.
- **Softening Normal or Hard:** goes against your wish for harder waves.
- **Hero loadouts (AI-301) to raise the hero score:** reviewers never reached a hero. Starting with a hero (16) does more; skill choice can follow in the same menu.
- **Ranged +4 damage with a price cut:** measured as dominant for four races.
- **Desktop layout, formations, island maps, large battles:** little or no effect on a phone score.
- **A text size setting before 6:** larger text makes crowding worse on the same screen.

## What code and art alone cannot raise

- **Real phone (AI-011):** reading size, thumb reach, feel, frame rate, heat and real loading are only browser evidence now. Sound was not judged at all.
- **Player against player:** balance, lag and fun need two real players; finding an opponent needs players (AI-167e).
- **New player scores:** need at least three people who never saw the game (AI-050).
- **Wish to play again:** a record helps a little; lasting pull needs more content and opponents.

## Expected averages (estimates)

| Part | Now | After the first week | After everything |
|---|---|---|---|
| Interface | 5.5 | 6.3 | 6.9 |
| Gameplay | 5.0 | 5.4 | 6.4 |
| New player | 4.8 | 5.5 | 6.3 |
| Art | 4.7 | 5.2 | 6.1 |

About 6.5 overall is a realistic ceiling for this list. Going higher takes phone evidence, sound, players and much more hand-made art.

## Decided by the user, 2026-12-26

- Every match starts with a hero (16). A dead hero is replaced at full price; one hero at a time stays.
- The menu also offers "PICK FOR ME", selected for a new player, so that a match can start at once. It picks one of the race's heroes for each match.
- The coordinator starts the proposals judged safe: 1, 2, 3, 5 (AI-458, AI-457), 4 (AI-455), 16 with 7 (AI-459), then 6 (AI-460). Army counters (8) wait for complete measurements.

## Decisions for you

1. Should a new player start on **Easy**? (Alternative: keep Normal; a softer Easy first wave, around 3:00, is a separate question.)
2. **More population** at the start?
3. **Army counters:** may unit numbers change (ranged damage first; worker train time 125 to 140 ticks so early attacks pay)? Should fights also last longer?
4. **A hero from the start (16)**: does every match begin with one, or is it a match setting? After it dies, may you recruit either hero of your race or only the chosen one, and at today's price? Does the limit of one hero at a time stay? (This replaces the earlier question about a cheaper first hero.)
5. A fixed **own-side colour cue** whatever race you play?

## Checkpoint

- Status: Done (plan). Proposal 16 added on 2026-12-25 at the user's request. Its scores are estimates and are not in the averages above.
- Validation: none run; checked in source only that the starting limit is 10 and that auto-fight has an 8-cell leash.
- Exact next action: you playtest and answer the five decisions; then the coordinator adds the chosen cards to the backlog from AI-458.
