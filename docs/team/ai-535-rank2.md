# AI-535: rank 2 of the Standard kit skills

2026-12-29, branch `c/ai-535-rank2` from 416e932a. Numbers: the twelve rows of [the proposal](ai-301-rank2-proposal.md), approved 2026-12-29.

## Rules (both simulations)

- A hero of level 3 spends a point on a learned skill of the twelve. Order: `LearnSkill` with target = skill id + 100. A plain repeated learn is still refused.
- State: bit `slot + 3` of the existing learned bits. No `.qtn` change and no codegen. An older save or room state reads as rank 1; a stray rank bit is dropped on load.
- Timed skills in ticks at 20 Hz: Banner Plant 105 (5.25 s), Quickdraw 110 (5.5 s), Spotter's Flare 140, Caltrop Line 140.
- Reach, cooldown and other effects are unchanged. Signatures and other skills have no rank 2.
- Computer: Normal and Hard take rank 2 after all kit skills are learned (so at level 5). Easy does not.

## Screen

There is no in-match skill points page, and a tap on a learned active skill already casts. Chosen without a new element:

- A skill that can take rank 2 shows the gold plus. Hold 0.5 s: "Rank 2: ... Keep holding." Hold 1.3 s: taken. Letting go in between does nothing. A tap casts as before.
- After such a cast the line says "Hold it for rank 2." A tap on a passive or cooling skill shows its Rank 2 line.
- At rank 2 the button has a gold "II".
- The HERO SKILLS menu page adds the Rank 2 line to the rows that have one (Flare, Caltrops, Fire Pot, Pace Breaker).

## Shared files (for the AI-527 merge)

`FirstMatchKits.cs`: class made `partial`; `Clean` and `Points` read the rank bits; `TryLearn` forwards rank orders; the changed numbers go through `Value` / `DurationOf`. New rules are in `FirstMatchKits.Rank2.cs` and `WorldKits.Rank2.cs`. The campaign's record of learned skills by key (`CampaignStore`) reads bits 0 to 2 only, so it does not carry rank 2 to the next mission.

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
