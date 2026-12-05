# Deviation register: Unity against the Phaser reference

This register lists every accepted difference between the Unity build and the TypeScript/Phaser reference. Each row gives the deviation, who accepted it, and the condition that reopens it. The full wording is in the source document named in each row. If a source document and this register disagree, the source document wins. Update this register in the same commit as any new deviation.

| ID | Deviation | Source | Accepted by | Reopen when |
|---|---|---|---|---|
| AI-074 sight | The Scout's sight is 9 cells. Phaser's is 13, so this is scaled down to match the Unity Footman's sight of 5 | [ai-074](ai-074-scout-explore.md) | Coder; the RTS expert has still to confirm | Parity playtest (AI-096) |
| F-076-03 | Units on Advance (attack-move) do not answer the CallDefenders response. Phaser `advance` would answer | [ai-076](ai-076-counterattack.md) | Coordinator, using the AI-082 ruling | AI-021 feel ruling |
| F-076-04 | The radius around a struck structure is a flat 9 cells. Phaser uses 8 cells plus the structure's pixel radius | [ai-076](ai-076-counterattack.md) | Coordinator | AI-021 |
| D-086-01 | Archer damage lands on the strike tick. Phaser's arrow flies for 2–7 ticks first. No balance claim that involves Archers may rest on this | [ai-086](ai-086-ranged-and-orc-defense-decisions.md) | Architect | Any of the five triggers fires, which brings in AI-091 (`missiles`) |
| D-090-01 | A Guard Grunt that is struck keeps its Guard order and does not switch to Defend itself | [ai-086 rulings](ai-086-ranged-and-orc-defense-decisions.md#ai-090-rulings) | Architect | AI-021 feel ruling |
| D-090-02 | After a lethal hit, only units that still see the attacker answer. The fixture `orc_defenders_lethal_hit_unseen` pins this | [ai-086 rulings](ai-086-ranged-and-orc-defense-decisions.md#ai-090-rulings) | Architect, after the delta review | AI-021 finds lone Grunts dying with no answer |
| D-093-01 | The player always holds seat 0 (west), whatever the race. In Phaser, Orc starts in the east | [ai-093](ai-093-race-seat-decisions.md) | Architect | A move to model (B), seats v2 |
| D-093-02 | The computer trains only blade units until AI-091. This amends D-086-01 trigger 2 | [ai-093](ai-093-race-seat-decisions.md) | Architect | AI-091 lands |
| D-093-03 | Every seat gets the small AI-009 start, not Phaser's 300/180/120 | [ai-093](ai-093-race-seat-decisions.md) | Architect | Skirmish ruleset (AI-105/AI-117) |
| D-093-04 | Colour follows race | [ai-093](ai-093-race-seat-decisions.md) | Architect | Mirror-match readability review |
| D-102-01..05 | Save slots and exits: SAVE & QUIT is new, solo has no Surrender, Practice never writes a save, and more | [ai-102](ai-102-save-slots-settings-decisions.md) | Architect | AI-103 journey test |
| D-105-01..03 | Match settings: unsupported settings are greyed out as "LATER", and steppers replace text fields | [ai-102](ai-102-save-slots-settings-decisions.md) | Architect | AI-117, AI-118 and AI-121 |
| AI-089 lunge | A strike lunge and HP bars are shown. Phaser has neither; both are labelled improvements, not parity | [ai-089](ai-089-combat-animations.md) | Coordinator, at the user's request for combat animation | Art review (AI-089) |
| AI-097 cap | Gold and stone deposits have no five-worker cap | [ai-097](ai-097-gather-rate.md) | Coordinator | AI-118 worker caps |
