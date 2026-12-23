# AI-404: the Easy computer no longer stockpiles an army

Branch `c/ai-404-easy-army-cap` (origin/main 72bc89ba, with AI-393, merged in). Offline computer only. Not pushed.

## Checkpoint 2026-12-23 (Game Coder)

### Rule
- Easy home cap **10** (`Plan.HomeCap`): no soldier is ordered while living fighters not on a Raid, plus building queues, number 10 or more (home guard 3 + wave 5 + margin 2). Losses and departed waves are replaced. Waves, wave timing and workers are unchanged.
- **Elites:** Easy trains them as before; they count toward the cap.
- **Heroes:** Easy trains a hero **only when the match's starting gold already pays for it** (default start 300, hero 460, so none in a default match; a rich custom start, as in AI-264, still gets one, and it counts toward the cap). Before the cap the computer's gold went to soldiers, so on the default start it had no saved gold for a hero. With the cap it banks gold, and a hero bought from that makes late attacks lose (table below). A plain "no hero" was tried and fails the AI-264 fixture.
- Normal and Hard: no cap, unchanged.

### Measurement
Scripts from AI-390, plus `Passive` (the average script's economy and defence, never attacks) and a late attack (Passive economy, army stopped at 20, attacks at a set time with 16+ whatever it sees). Five start offsets. Standalone dotnet run of the Simulation sources; the same runs are in `-executeMethod FirstMatchFixtureVerifier.RunEasyCurve` (`AI404_MATRIX`, `AI404_LATE`; the batch entry itself was not run in Unity).

Living computer fighters per minute (median of five offsets; `-` = the match was over). "before" is the merged base without this change.

| Min | before new | before avg | before passive | after new | after avg | after passive | normal passive | hard passive |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 10 | 10 | 10 | 10 | 10 | 10 | 11 | 11 |
| 2 | 14 | 14 | 14 | 13 | 13 | 13 | 8 | 9 |
| 3 | 13 | 13 | 13 | 10 | 10 | 10 | 9 | 7 |
| 4 | 14 | 13 | 13 | 11 | 10 | 10 | 11 | 20 |
| 5 | 17 | 17 | 17 | 11 | 10 | 10 | 11 | 21 |
| 6 | 18 | - | 17 | 11 | - | 10 | 11 | - |
| 7 | 23 | - | 20 | 13 | - | 13 | 11 | - |
| 8 | 24 | - | 20 | 11 | - | 10 | 10 | - |
| 9 | 27 | - | 20 | 11 | - | 10 | 18 | - |
| 10 | 32 | - | 25 | 11 | - | 10 | 17 | - |
| 11 | 35 | - | 25 | 10 | - | 10 | 15 | - |
| 12 | 40 | - | 30 | 13 | - | 14 | 13 | - |
| 13 | 43 | - | 28 | 10 | - | 10 | 11 | - |
| 14 | 45 | - | 28 | 10 | - | 10 | 10 | - |
| 15 | 50 | - | 33 | 10 | - | 10 | 10 | - |
| 16 | 53 | - | 32 | 10 | - | 10 | 11 | - |
| 17 | 58 | - | 37 | 13 | - | 14 | 12 | - |
| 18 | 61 | - | 37 | 10 | - | 10 | 12 | - |
| 19 | 63 | - | 36 | 10 | - | 10 | 12 | - |
| 20 | 68 | - | 41 | 10 | - | 10 | 12 | - |
| 21 | 71 | - | 40 | 10 | - | 10 | 15 | - |
| 22 | 75 | - | 46 | 12 | - | 14 | 13 | - |
| 23 | 78 | - | 44 | 10 | - | 10 | 14 | - |
| 24 | 81 | - | 44 | 10 | - | 10 | 13 | - |
| 25 | 85 | - | 48 | 10 | - | 10 | 14 | - |

Largest value in any run: Easy 88 before, 14 after; Normal passive 20; Hard passive 29. A player who never dies (Hall restored, raiders removed, 25 minutes) gives Normal at most 16 and Hard 25, so Normal and Hard do not grow without limit and no cap is proposed.

### Choosing the number and the hero/elite rule
Late attacks with 20 fighters, won of 5 (8 / 12 / 20 minutes):

| Variant | New still holds at 20 min or longer | Average won | Late attacks |
| --- | --- | --- | --- |
| Before (no cap) | 5/5 (25 min) | 5/5 | 0 / 0 / 0 (held) |
| Cap 10, hero and elites | 0/5 (lost at 11-13 min) | 5/5 | 2 / 0 / 0 |
| Cap 12, hero and elites | 0/5 (lost at 9.5-23 min) | 5/5 | not run |
| Cap 10, hero, no elites | 0/5 (lost at 8-10 min) | 5/5 | 4 / 0 / 0 |
| **Cap 10, elites, hero only from starting gold (chosen; no hero on the default start)** | **5/5 (25 min)** | **5/5** | **5 / 5 / 4 (+1 still holding)** |

"hero and elites" means trained from saved gold. Cap 10 with hero and elites does pass the two fixture lines (`AI390_EASY_NEW` is measured to 8 minutes), but fails the card's late-attack requirement. A later hero start cannot pass the 20-minute attack. Caps 8, 10 and 12 without hero or elites also passed everything (every late attack won, 5 of 5).

Late attack wins take time at 12 and 20 minutes: the attack goes in at 14400 / 24000 ticks and wins between 15377 and 28046 / 25161 and 30385.

### Fixtures and pins
- `easy_army_cap=1` (`VerifyEasyArmyCap`): one match, the player stays home 20 minutes and then attacks. The computer's peak is at most cap + one wave (15), it still fills the cap and sends 10+ waves, and the attack wins.
- Pins: `ai-404-pins-new.txt`.

### Final run (commit 69886f4f, Unity 6000.6.5f1 batch, exit 0)
- `AI004_OPENING_FIXTURES_SUCCEEDED` with `easy_curve=1`, `easy_army_cap=1`, `computer_pathfinder=1`.
- `AI390_EASY_NEW` held 5 of 5 (army peak 10). `AI390_EASY_AVERAGE` won 3 of 3 at 6934/7107/7068, army 26 (before: 7133/7071/7052, army 24-26).
- Pins against `pins-current.txt` (688 lines, now 689): `AI353F_CURVE` easy (army at 5 / 8 min 22 / 36 to 15 / 15), `AI353F_DETERMINISM` easy hash, `AI390_EASY_NEW` and `AI390_EASY_AVERAGE` raider counts and ends, new `AI404_EASY_ARMY`. Two `AI302B_ATLAS_LOADED` lines differ only in load milliseconds. No Normal or Hard value moved.

### Not verified
No person, device or Web build has played this. `RunEasyCurve` was not run in Unity.

### Next action
game-playtester: one Easy match on Ashford Classic on a Web build that contains this branch, building up for 10 minutes and then attacking.
