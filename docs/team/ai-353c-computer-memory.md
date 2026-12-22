# AI-353c report: the computer's last-seen memory

### AI-353c / Game Coder (2026-12-22)
- Status: Done on branch c/ai-353c-memory.
- The computer records what it sees per 6x6 sector (defence, seenAt, structures) at the start of every Think, overwrites seen sectors (also with 0), keeps unseen ones, and turns version 1 on lazily. A sector counts as seen when its centre is in the computer's sight or any player unit or building in it is seen.
- `SeenDefence` is now live sight plus the aged memory of unseen sectors (`stored x (MemoryTicks - age) / MemoryTicks`, long maths, on read only). MemoryTicks: Easy 600, Normal 1800, Hard 3600. AI-350 margin, HoldTicks and AI-373 thresholds are unchanged.
- Walk-out on Normal (12 Footmen shown, then out of sight at tick 1500): the old gate launched at 1500, the memory gate at 2640 (HoldTicks fallback 3900). Easy: walk-out at 2100, launch 2600; remembered 576 at +580, 0 at +600.
- Fixture `computer_memory=1` (`VerifyComputerMemory`, `AI353C_COMPUTER_MEMORY`). Pins: `ai-353c-pins-new.txt` (611 lines): AI373_BEFORE normal and AI221_REPLAY changed, one new line.
- Next: AI-353d (soft-target choice) and AI-353e (scouting).
