# AI-503c · Guards against close troops

**In progress.** Owner Codex. Based on AI-503b at `c274b01d`. Both Unity simulations and the RECRUIT line now use one shared table. The focused editor regression checks every attacker and target role, the rounding and the room fingerprint.

A balanced 320-fight sample per setting on flat ground put Pikeman at 41.3% → 59.7% (+5%), Cleaver at 22.8% → 60.0% (+15%), Hammerguard at 38.4% → 61.3% (+15%) and Thorn Guard at 1.6% → 56.6% (+35%) against close troops. Ghoul won 16.3% at +35%. The Abomination replacement is being tested.

The first paired panel with 120 games is complete. Further paired panels and the larger-army check are pending. Four scripted cases across five offsets averaged absolute time changes of 16.14–24.53 seconds, with every outcome preserved. The online simulation compile passed on Windows with .NET SDK 5.0.401. The coordinator owns Unity 6000.6.5f1 editor and build checks.

**Next action.** Read the completed `c-fine` arena shards to determine whether Abomination has a bonus within the 55–65% band.
