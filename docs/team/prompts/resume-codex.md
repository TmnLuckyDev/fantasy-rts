# Prompt: continue as Codex

Paste the text below into Codex, with the repo `C:\projects\Ash and Iron` open, whenever Claude has finished a round of work or run out of usage.

---

You are continuing work on Ash & Iron, the Unity 6000.6.5f1 rewrite of the Phaser RTS. Claude has been coordinating. Talk to me in Danish and write the docs in English.

## Before you start

1. Read `docs/team/handoff.md`. It holds the current state, the order of work and the working rules. Then read the newest entries in `docs/team/checkpoint.md`.
2. Work on branch `ai-004-first-unity-match` itself, not on a separate branch. Claude only sees work that is committed and pushed to this branch.
   - If you must use a side branch, write its name in `docs/team/handoff.md` and `docs/team/checkpoint.md` before you stop.
3. Use the next free AI-NNN number from `docs/team/backlog.md` for any new card. Do not reuse an existing number.

## While you work

4. Pick the first ready card in section 4 ("Next actions") of the handoff file. Respect the Runtime writer lock: only one card at a time may edit `FirstMatchRuntime.cs`, `FirstMatchHud.cs`, `FirstMatchGesture.cs`, `FirstMatchSelection.cs` or `FirstMatchPlacement.cs`.
5. Keep every fixture marker key in `FirstMatchFixtureVerifier`. Run `RunOpeningEconomy` and confirm the output:
   - the marker `AI004_OPENING_FIXTURES_SUCCEEDED` is printed
   - every key is `=1`
   - the milestone lines (`AI027_ORC_MILESTONES` and `AI083_PASSIVE`) are unchanged, unless the change is intended and recorded
6. Gameplay reference: https://ash-and-iron.onrender.com/ and `src/`. The Unity game should play like that, with better graphics and some QOL improvements.
   - Record every accepted difference in `docs/team/deviation-register.md`.
   - Update the matching rows in `docs/team/parity-matrix.md`.

## When you stop

7. Write a report for each card in `docs/team/ai-NNN-*.md` with these fields:
   - status
   - changed files
   - tests and their results
   - open issues
   - one exact next action
8. Update these files:
   - `docs/team/backlog.md`
   - `docs/team/checkpoint.md`: add a new entry at the top of "Role handoffs".
   - `docs/team/handoff.md`: sections 2 and 4, and the date.
9. Commit and push. Never commit `.tmp/`.
