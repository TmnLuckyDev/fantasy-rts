# AI-095b: Orc art part 2 and AI-130 building art

Owner: Game Coder. Staging `.tmp/ai095b-unity-20261211`. One `RunOpeningEconomy` run: exit 0, 402 keys (401 + `art_every_playable_kind`), pins unchanged. No Web build.

## Done
- `FirstMatchKindArt.RaceOf(unit, state)` reads the seats block (F-093-05). `AshAndIronPresentation` keeps the last state seen in `ObserveCombat` and passes it. Without a state it answers the seat default.
- Orc-only kinds carry `FixedRace` (Grunt, War Barracks, Cleaver, Spearman, Hunting Grounds, Boar Farm), so they never take the Human tint.
- New painted, original art (code-painted pixel sprites, team ramp): Cleaver, Spearman, Hunting Grounds, Boar Farm, Blacksmith / War Forge, Guard Tower / Watch Tower. No "?" remains for any kind in the races table.
- `IsStructure` (Presentation and the CombatFx list) and the sort order read `FirstMatchRaces.Of(kind)`: Hunting Grounds, Boar Farm and the four AI-130 kinds are structures; HQ 5, buildings 6, units 10.
- The HP bar max uses `FirstMatchProgression.MaxHp(seats, unit)` (Hunting Grounds 490, Vitality for units).
- Key `art_every_playable_kind`: every kind has non-placeholder art, structure flags follow the table, an Orc seat's Scout draws Orc art. The old unknown-kind fixture now uses "Mystery Kind" (Cleaver is no longer unknown).

## Left for the coordinator (Runtime lock; not edited)
- POP square colour: `FirstMatchRuntime.cs:966` `foodIconTexture=Solid(new Color(.35f,.57f,.72f))` is blue; draw it from the player's race (`RaceOf(state, PlayerTeam)`) at `:742`.
- `FirstMatchCombatFx.MaxHp` (:306, not my list) still has the name chain, so Hunting Grounds, Smithy and Tower use 96 for the burn threshold; use `FirstMatchRaces.SpawnHp`. Also `UsesMeleeSwing` (Cleaver), the weapon at :300 and the tint at :537 (AI-093 step 4 section 4 items 7-9, 11).
- The art was not viewed in a render; the playtester should look at it (Orc match, 420x740).
