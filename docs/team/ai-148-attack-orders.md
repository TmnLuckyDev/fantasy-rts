# AI-148 + AI-146: attack orders, target marker, clipped texts (2026-12-11)

Status: Done (fixtures green, 405 keys = 404 + crowded_tap_attack; AI130/AI135 pin lines identical to ai130-land.log). No Web build.

- Crowded tap (F-2): `FirstMatchPointer.CrowdedEnemy`. When the selection has a combat unit and the own unit under the tap is in the selection, the tap or right click means the visible enemy unit there, else the enemy building. An own unit outside the selection still selects. Armed ATTACK also accepts an enemy building and no longer answers "That is your unit" when the army stands on one.
- Enemy worker (F-4): the pointer path already sends Attack through `Resolve`; covered by the key. The texts "That target cannot be attacked." and the fog text stay Simulation-only: the Runtime filters fogged targets, and surfacing a fogged enemy would leak hidden information. Left as is on purpose.
- Marker: `FirstMatchCombatFx.SetAttackTarget` draws 8 pooled ground quads as red corner brackets on the footprint (units .6, buildings 1.2, Hall 1.8 cells). It pulses for 1 s after the order, then stays at alpha .3 while a selected unit has order Attack on it (`FirstMatchPointer.AttackTargetOf`).
- Clipped texts (AI-146): `FitLabel` shrinks the selection panel lines to 9 pt; line 1 drops " #id" if it still does not fit.
- Map toggle (AI-162 follow-up): `FirstMatchSetup.Maps = FirstMatchMaps.Selectable` (six maps); the old two-map fixture now steps all six.
- Extras: POP square is red (orcDotTexture) for an Orc player; `FirstMatchCombatFx.MaxHp` falls back to `FirstMatchRaces.SpawnHp`.
- Next: physical touch pass on a crowded barracks attack, and a 360 px look at the HUNTING GROUNDS panel.
