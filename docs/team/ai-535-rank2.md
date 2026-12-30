# AI-535: rank 2 of the Standard kit skills

2026-12-29, branch `c/ai-535-rank2` from 416e932a. Numbers: the twelve rows of [the proposal](ai-301-rank2-proposal.md), approved 2026-12-29.

## Rules (both simulations)

- A hero of level 3 spends a point on a learned skill of the twelve. Order: `LearnSkill` with target = skill id + 100. A plain repeated learn is still refused.
- State: bit `slot + 3` of the existing learned bits. No `.qtn` change and no codegen. An older save or room state reads as rank 1; a stray rank bit is dropped on load.
- Timed skills in ticks at 20 Hz: Banner Plant 105 (5.25 s), Quickdraw 110 (5.5 s), Spotter's Flare 140, Caltrop Line 140.
- Reach, cooldown and other effects are unchanged. Signatures and other skills have no rank 2.
- Computer: Normal and Hard take rank 2 after all kit skills are learned (so at level 5). Easy does not.

## Screen

The first version took rank 2 by holding a skill button. It was replaced (too easy to miss, and on a button that casts).

- With the hero selected and a point that can be used, a gold "SKILL +" button with the number of points stands in the skill row, where the first unlearned skill stood. Learned buttons stay in their places. With all three learned it is a fourth place; ARMY steps aside for it and DESELECT narrows.
- It opens the SKILLS sheet: picture, name and words per skill, with LEARN, or RANK 2 with "now -> then", or "Level 3". One tap takes one; the sheet closes when no point can be used. A tap on the land or CLOSE closes it. The match goes on.
- Skill buttons only cast or explain. Learning by a tap on an unlearned skill button is gone: learning is in the sheet only.
- At rank 2 the button has a gold "II".
- The HERO SKILLS menu page adds the Rank 2 line to the rows that have one.

## Shared files (for the AI-527 merge)

`FirstMatchKits.cs`: class made `partial`; `Clean` and `Points` read the rank bits; `TryLearn` forwards rank orders; the changed numbers go through `Value` / `DurationOf`. New rules are in `FirstMatchKits.Rank2.cs` and `WorldKits.Rank2.cs`. The campaign record (`CampaignStore`) now stores skill id + 100 beside the id for a skill at rank 2, and the next mission gives it back; an old record reads as rank 1.

Merged in: `c/ai-527-mission-rules` (58c63d67) and `int/batch6` (dcf5f3e3).

## Checks

- `VerifyAi535Rank2` (`hero_rank2=1`): passed alone (`ONE_TEST_OK hero_rank2=1`).
- Determinism lint: passed, 51 files.
- Parity: six new `p1-rank2-*` scripts (`gen-p1-rank2.mjs`); together every one of the twelve skills reaches rank 2. `WORLD_PARITY_OK scripts=92 areas=match,units,bank,buildings`.
- Pins: only the fixture marker should gain `hero_rank2=1` (no table or balance number changed); not verified, the whole fixture was not run.

## Not verified, weak

- Nothing was seen on screen (no development build): the plus, the "II", the hold by touch, the line lengths and the HERO SKILLS rows at 320 px with large text. Those rows shrink their text to fit, so they may become small.
- The hold is discoverable only through the plus and the two lines.
- The whole fixture, the skirmish goldens, two-client online and a real phone were not run. The room version string (`b6-1`) is not bumped; the release must do it, or an old and a new build can meet in a room. `RoomHeroKits.RuleVersion` is also not bumped: its comment asks for that when effects change, but it would reset players' saved hero skill picks to Standard.
- Strength was not measured again; the proposal's lab is the only measure.

## Next

Coordinator: run the whole fixture and merge (after AI-527, or resolve `FirstMatchKits.cs`), then look at the buttons and the HERO SKILLS page at 320 px.
