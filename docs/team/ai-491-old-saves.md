# AI-491 — Old saved matches

**In progress.** Owner: Codex. Base: `int/heroes2` at `bcffc05c`. Public release: `f9a027c3`, confirmed in the release checkpoint. Style compatibility is tested separately on `c/ai-136-styles` at `faa149f2`.

The AI-480 interim build saved halls with up to 2,250 HP. Before the fix, 13 of its 15 saves loaded with at least one hall above the current 2,000 HP maximum. The loader now caps only over-limit halls. It preserves current and legacy HP within range.

Three stored saves exercise queues, groups, rallies, damage, hero skill timers, a wall upgrade, research and an embarked group member. The headless Editor fixture passed with `old_saves=1`. The historical matrix is running from archives under `.tmp/ai-491-scratch` with .NET 5.0.401.

**Next action:** collect all three matrix logs and record the per-reader totals and any remaining failures.
