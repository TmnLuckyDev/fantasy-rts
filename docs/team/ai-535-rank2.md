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
- At rank 2 the button has a gold "2" badge (a gold "II" read as a pause sign).
- The HERO SKILLS menu page adds the Rank 2 line to the rows that have one.

## Shared files (for the AI-527 merge)

`FirstMatchKits.cs`: class made `partial`; `Clean` and `Points` read the rank bits; `TryLearn` forwards rank orders; the changed numbers go through `Value` / `DurationOf`. New rules are in `FirstMatchKits.Rank2.cs` and `WorldKits.Rank2.cs`. The campaign record (`CampaignStore`) now stores skill id + 100 beside the id for a skill at rank 2, and the next mission gives it back; an old record reads as rank 1.

Merged in: `c/ai-527-mission-rules` (58c63d67) and `int/batch6` (dcf5f3e3).

## Checks

- Fixture after the screen rework: `ONE_TEST_OK hero_rank2=1 kit_standard=1 kit_buttons=1 kit_aim=1 kit_save=1 kit_layout=1 campaign_save=1 mission_rules=1`. After the badge and wrap polish only compile and build were run.
- Before the merges: determinism lint passed (51 files), `WORLD_PARITY_OK scripts=92` with six `p1-rank2-*` scripts. Neither was rerun after the merges.
- Pins: only the fixture marker should gain `hero_rank2=1` from this card; not verified.
- Development web build succeeded; pictures in `.tmp/ai-535-shots` (320x568, normal and large text: button, sheet, badge, HERO SKILLS). Pictures 01-06 predate the polish. Experience was set by a temporary, uncommitted URL hook.

## Not verified, weak

- 360x640 and 412x915 were not looked at in a match; layout there is covered by the fixture only.
- HERO SKILLS does not get larger with large text, and has no row for Quickdraw (Standard kit only), so its rank 2 is read in the match sheet.
- Whole fixture, skirmish goldens, two-client online and a real phone were not run. `RoomHeroKits.RuleVersion` is unchanged on purpose; the room version bump is AI-536's.
- The older build in `unity/Builds/Web` was kept as `unity/Builds/Web-before-ai535`.

## Next

Coordinator: run the whole fixture and world parity on the merged branch, then merge.
