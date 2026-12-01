# AI-007: Mobile audience positioning and internal store-page brief

**Status:** Internal draft based on the verified Phaser prototype and the proposed Unity direction. It is not approved store copy and does not describe a shipping Unity product.

## Positioning boundary

Ash & Iron's current playable reference is a Phaser/TypeScript RTS with a broad feature set. The recommended first Unity slice is narrower: one offline, portrait, Human-versus-Orc land match on Android that preserves the gather, build, recruit, explore, command and defeat-the-headquarters loop. No Unity gameplay build, device result, release platform, date, business model or store listing is established by the reviewed evidence.

Use the language below for internal concept testing only. Before publication, replace every proposed claim with evidence from the release candidate and an approved product decision.

## Audience hypothesis

### Primary audience to test

Players who enjoy the decisions and battlefield momentum of real-time strategy but want a focused match they can understand and control on a phone. They value building an economy, turning resources into an army, scouting hidden territory and breaking an enemy base more than they value a large launch roster or dense PC-style controls.

This is a hypothesis, not a researched audience segment. Test it with players who have mobile strategy experience and players familiar with traditional RTS games; record whether the full worker-to-army loop is the draw, whether portrait play feels natural, and which commands create friction.

### Secondary audience to explore later

- Players attracted to readable Human-versus-Orc battlefield fantasy and strong faction silhouettes.
- Time-conscious strategy players who may prefer a self-contained solo match. No match-duration promise can be made; the proposed 10–15 minute target is only an unvalidated study hypothesis.
- Existing prototype players interested in a touch-first Unity interpretation. Do not promise prototype feature parity, account continuity or migration.

## Player promise

**Working promise:** Build a warband from the ground up: gather three resources, establish production, recruit troops, uncover the battlefield, command the fight and bring down the enemy headquarters—all through a readable, touch-first mobile battle.

Why this is supportable as a direction: every verb in the loop exists in the source-verified prototype, and preserving the complete loop is an explicit requirement for the proposed Unity slice. It becomes a product claim only after the Unity release candidate demonstrates the loop on the supported device set.

## Differentiators to validate

1. **The whole RTS arc, not only combat.** The player begins with workers and resources, builds production, recruits an army, scouts and then attacks. The existing prototype verifies this structure; Unity must independently prove it.
2. **Phone-scale strategic readability.** The direction prioritizes portrait composition, distinct silhouettes, visible orders and contextual touch actions instead of reproducing a dense desktop HUD. This is a design intention pending device evidence.
3. **A focused faction clash.** Human versus Orc gives the first slice an immediately legible rivalry while containing production scope. Broader faction support exists in the prototype but is not part of the proposed Unity slice.
4. **A decisive battlefield objective.** Destroying the opposing headquarters provides a clear end state. Headquarters destruction is verified as the Classic-mode victory condition in the prototype.
5. **A self-contained solo starting point.** The proposed slice deliberately begins with one offline match and one AI opponent before considering multiplayer. Offline Unity behavior, save/resume and availability still require implementation and validation.

Avoid positioning the project as a feature-complete PC RTS, a fast-match game, a competitive multiplayer title or a finished offline mobile release until the relevant evidence exists.

## Provisional store pitch

### Short pitch for internal testing

Gather gold, wood and stone. Build your foothold, recruit your warband and explore a battlefield hidden by fog. Then command the Human–Orc clash and destroy the enemy headquarters in a focused real-time strategy battle designed for touch.

### Short description candidates

- Gather. Build. Recruit. Command. Break the enemy headquarters.
- Grow a frontier camp into an army in a focused touch-first RTS battle.

These lines describe the intended first slice. They must not be submitted to a store until the named verbs, factions, fog, headquarters outcome and touch experience are present and verified in the release candidate. Do not add “available now,” “Android,” “offline,” “portrait,” a match duration, performance language, or multiplayer/iOS language without the evidence listed below.

## Screenshot and creative brief

The creative sequence should tell one match story at phone scale. Capture only the release candidate, with representative gameplay state and no composited feature that the player cannot reproduce.

| Asset | Intended message | Required scene and proof |
| --- | --- | --- |
| 1. Economy opening | “Start with workers and a plan.” | Portrait gameplay showing a selected worker, readable gold/wood/stone totals and visible gathering feedback. Verify the shown resource change in the same build. |
| 2. Establish the base | “Turn resources into production.” | Valid building placement or a completed economy/production structure, with cost and command feedback legible at delivered image size. |
| 3. Raise the warband | “Recruit units for a clear role.” | Human units leaving a production building; selection, faction and unit roles must remain distinguishable without relying on color alone. |
| 4. Reveal the field | “Explore before you commit.” | A move or scout order crossing a clear visible/fog boundary. Confirm the capture reflects actual visibility rules. |
| 5. Command the clash | “Make the decisive order.” | Human and Orc forces in a readable engagement with selection and order feedback visible, not a staged cinematic camera unavailable in play. |
| 6. Defeat the headquarters | “Finish what you built toward.” | Enemy headquarters under attack or the verified match-result state. Avoid implying campaign progression, rewards or rematch features unless implemented. |

Creative rules:

- Use an actual portrait capture frame and reserve store text outside essential HUD and safe-area regions.
- Keep one clear subject per image. Make workers, troops, structures, factions, selected state and targets readable at store-thumbnail size.
- Use faction marks, shape and value contrast in addition to color. Do not paint over unclear gameplay to simulate legibility.
- Treat the hand-painted tactical-map look as a proposed direction until approved. Placeholder art is suitable for internal composition tests, not public store imagery.
- Do not show additional races, heroes, abilities, upgrades, formations, naval play, other maps, multiplayer, matchmaking, iOS devices or social features merely because related systems exist in the Phaser prototype.
- A trailer, if later commissioned, should demonstrate a continuous causal chain—worker delivery, construction, recruitment, exploration, order and headquarters result—from one identified build. Do not imply a duration through editing.

## Claim-evidence gate

| Potential claim | Exact evidence required before use |
| --- | --- |
| Playable Unity game / “real gameplay” | Identified Unity release-candidate build; captured end-to-end session; build provenance recorded; each depicted action reproducible from a clean install. |
| Android support or availability | Approved supported Android OS/device matrix; signed store-target build installed and launched on the minimum device; required store track/listing live or scheduled with owner approval. |
| Offline play | On the release candidate, enable airplane mode before cold launch, start and complete the intended match without network access; document any first-run or entitlement dependency. |
| Portrait / touch-first controls | Physical-device evidence on every supported aspect-ratio class: safe areas and system bars clear, the complete loop uses touch only, and gesture-conflict cases pass the approved test matrix. |
| Gather/build/recruit/explore/command/defeat-HQ loop | Reproducible test record from one release-candidate session showing resource delivery, valid construction and cost, recruitment and spawn, fog reveal, move/attack order, and correct headquarters result. Include visible error feedback for relevant rejected actions. |
| Human versus Orc | Approved names and depiction; both factions present in the release candidate; product owner confirms this matchup is in release scope. |
| Solo AI opponent | Repeatable evidence that the shipped AI gathers/acts, builds or fights as designed and can reach valid win/loss states; approved difficulty wording. Never claim “smart,” “adaptive” or difficulty breadth without specific tests. |
| Save, pause or resume | Background/foreground and force-stop/relaunch cases pass on the supported device matrix; checkpoint contents and corrupt-save recovery are verified. |
| Performance, responsiveness or smooth play | Approved thresholds plus release-candidate measurements on the named minimum physical device: frame-time percentiles, peak memory, thermal/touch observations and a representative battle load. Avoid subjective superlatives. |
| Match duration | At least the proposed 12-session study is completed and reported, then an owner approves wording supported by the observed distribution. Do not turn the 10–15 minute hypothesis into a claim. |
| Art style or final visuals | Art direction approved; store captures use final or explicitly representative release assets; visual identity and rights clearance recorded. |
| iOS support | Product approval, a signed iOS build produced in a named macOS/Xcode environment, supported-device testing completed, and store status confirmed. “Later iOS” is planning context, not public copy. |
| Multiplayer / online play | Approved release scope; authoritative protocol, command validation, per-side visibility, seat recovery and interruption cases pass; live service readiness and availability are confirmed. “Considered later” is not a roadmap promise. |
| Release date, preorder, store availability or regions | Written owner approval plus platform-console evidence for the exact date, track, territories and listing state. |
| Price, ads, in-app purchases or other monetization | Approved business model, implemented purchase/ad behavior where applicable, platform configuration, disclosure and compliance review. No monetization assumption is currently supported. |
| Accessibility | Each named feature verified in the release candidate against an approved test case. Current direction supports non-color cues, but no broad accessibility claim has been established. |
| Feature parity with the Phaser prototype | A signed parity matrix and release-candidate verification for every feature named. The first Unity slice is intentionally narrower, so avoid this claim. |

## Open confirmations before external use

- Final art direction, title treatment, logo and visual identity.
- Initial release platforms, minimum devices/OS versions and whether Android-first becomes a public commitment.
- Whether offline play, save/resume and the Human-versus-Orc matchup are approved release scope rather than slice recommendations.
- Final content breadth, AI behavior, onboarding and accessibility commitments.
- Match-duration wording, if any, after observed-session evidence.
- iOS and multiplayer scope, sequencing and whether either should be mentioned publicly.
- Release window, territories, age/content rating, privacy disclosures, store availability and localization.
- Pricing, premium/free status, advertising, in-app purchases and all other monetization.
- Rights clearance and approval for every captured asset, audio element and store creative.

## Checkpoint

- **Assignment:** AI-007 / Game Marketing
- **Status:** Draft complete; internal only and pending product approval plus Unity evidence.
- **Completed:** Audience hypothesis, working player promise, evidence-qualified differentiators, provisional store pitch, six-frame creative brief, claim-evidence gate and open-confirmation list.
- **Files and decisions:** Created `docs/team/ai-007-mobile-positioning.md` only. Positioned the complete worker-to-army loop as the central promise; treated Android-first, portrait, offline, Human-versus-Orc, touch design, art, match length, iOS and multiplayer as proposed or unverified where appropriate.
- **Validation and results:** Cross-checked wording against `ai-001-current-game-audit.md` and `ai-003-mobile-product-direction.md`. No Unity build, physical-device session, player research, store-console review or external publication was performed.
- **Remaining work / blockers:** Product owner confirmation and the exact release-candidate evidence in the claim-evidence gate are required before store or campaign use. Art direction, supported platforms, dates, monetization and store availability remain open.
- **Exact next action:** After the first approved Unity release candidate completes AI-005 validation, Marketing should reconcile its recorded build/device evidence against the claim-evidence gate and convert only passing rows into reviewed store copy.
