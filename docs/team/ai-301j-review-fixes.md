# AI-301j: fixes from the independent review of the hero skills

Branch `c/ai-301j-review-fixes` from `int/heroes2` (bcffc05c). Findings: `docs/team/codex-review-20261229.md` (branch `codex/review-29`). All six held. No approved number changed. Room version `ai301j-1`.

1. MENU and pages: any armed order is put down when MENU, HOW TO PLAY, the comfort page, the economy panel or the large map is up. MOVE and ATTACK MOVE stay armed for the large map and the economy panel only.
2. Axe (and Pinning Shot): both rule sets bound the aim before squaring and refuse a target farther than 2.5 cells from the aim, as the preview does. The same wrap in the targeted ferry unload (both simulations) is guarded.
3. Computer Flare: aims at the nearest sector where the enemy has been seen (4 to 16 cells away); no memory, no Flare. The computer's scout still walks to the public start cell (not part of this finding).
4. Fire Pot: the preview refuses an empty blast and a blocked cell with the rules' conditions. In a session match the cue and marker wait until the skill's cooldown starts.
5. Caltrops: the preview takes the real seat. Only the aim on the hero's own cell depended on it. Reach is still measured to the aimed cell, not to the middle of the line.
6. Brace: counts enemy soldiers, not a headquarters.

Parity: new `p1-loadout-skill-34-seat-{0,1}.replay`. The four `p1-kit-standard-*` scripts run unchanged.

Evidence: `quick.sh` with `VerifyAi301jReview`, `VerifyComputerKit`, `VerifyAi301iHeroButtons`: ONE_TEST_OK review_menu review_axe review_pot review_caltrops computer_kit kit_standard kit_buttons kit_aim kit_save kit_layout. OracleRunner runs both new replays.

Not verified: the whole fixture, parity, goldens, an online match, and the changes in a running build (no browser look). The unload guard has no case of its own.

Next action: coordinator runs the whole fixture, parity and the online match.
