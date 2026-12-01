# Team checkpoint

This index records the latest resumable handoff for each role. The coordinator keeps it in sync with the [backlog](backlog.md). Each owner preserves detailed checkpoints in the linked assignment report.

## Current snapshot

- **Updated** 2026-12-01.
- **User decisions** Start the Unity project in this repo and use an eight-year-old Android phone as the baseline. The team selected the 2018 Google Pixel 3 with stock Android 12. Physical access remains pending.
- **Working direction** Offline portrait Human-versus-Orc on Android, with the current Phaser game as the gameplay reference. Retain Node authority for the recommended later online phase.
- **Latest result** AI-012 created `unity/`, compiled the startup scene and produced an ARM64 Android smoke APK. The manifest confirms portrait and minimum API 31. The AI-009 rules and TypeScript scenario checks are complete.
- **Next action** Resume AI-004 with the opening economy, construction and recruitment fixtures in AI-009. The smoke APK can be used to verify installation once a Pixel 3 is available.

## Role handoffs

| Role | Latest checkpoint | Exact next action |
| --- | --- | --- |
| Game Architect | [AI-009 fixed match rules](ai-009-first-slice-rules.md#checkpoint) | Give AI-004 the Start through Recruitment checks as its first automated gameplay fixtures. |
| Game Reviewer | [AI-006 migration review](ai-006-migration-review.md#hand-off-checkpoint) | Review AI-004 against the gameplay parity, save, lifecycle and mobile gates when a playable build is available. |
| Game Coder | [AI-012 Unity bootstrap](ai-012-unity-bootstrap.md) | Start AI-004 by porting the initial state, worker delivery, construction and production checks into executable Unity rules fixtures. |
| Game Playtester | [AI-005 validation matrix](ai-005-mobile-validation.md#handoff-checkpoint) | Once a playable Android APK exists, run emulator smoke cases E-01 through E-03. Run physical acceptance under AI-011 on the Pixel 3. |
| Game Marketing | [AI-007 internal brief](ai-007-mobile-positioning.md) | Revisit the draft claims and screenshot list when a playable Unity build can supply evidence. |

## Handoff template

### AI-NNN / Agent Name

- **Status** In Progress, Blocked or Done.
- **Completed** What exists and where it is.
- **Decisions and files changed** What the next owner should know.
- **Validation and results** Commands, results and environment.
- **Remaining work or blockers** What the assignment still needs.
- **Exact next action** One step the next owner can perform.

### AI-002 / Game Architect

- Status: Done. Architecture recommendation recorded.
- Completed: Compared plausible migration architectures and documented Android-first native validation, iOS parity, the existing Phaser browser path, the Node/`ws` online boundary, protocol work, offline saves/reconnect, risks and the proposed offline phone slice.
- Decisions and files changed: [AI-002 architecture record](ai-002-unity-migration-architecture.md); [backlog](backlog.md) records acceptance evidence and keeps AI-004 blocked.
- Validation and results: Read `docs/architecture.md`, `docs/mobile-app.md`, package metadata and the relevant protocol, networking, solo-runtime and lifecycle source/tests. Editor diagnostics reported no errors in the new Markdown. No Unity/toolchain, build, automated gameplay or device check was run.
- Remaining work / blockers: The Android build and device checks are tracked in AI-012 and AI-011. Public platforms and the online integration phase remain future decisions.
- Exact next action: Use the narrow offline architecture for AI-004 once AI-009 and AI-012 hand off.

### AI-003 / Game Architect

- Status: Done. Product direction recorded.
- Completed: Recorded the core loop, Keep/Simplify/Defer/Revisit matrix, portrait/touch and visual direction, evidence-qualified match-length guidance, and observable slice acceptance criteria.
- Decisions and files changed: [AI-003 product direction](ai-003-mobile-product-direction.md); [backlog](backlog.md) records acceptance evidence and approval-dependent choices.
- Validation and results: Existing docs and touch/lifecycle code/tests were inspected; editor diagnostics reported no errors in the new Markdown. No player study, Unity build, physical-device, performance or playtest check was run. The proposed 10-15 minute duration is only a hypothesis to test with at least 12 observed sessions.
- Remaining work / blockers: Validate touch, readability, art direction and match duration on a playable build. The match-duration hypothesis remains provisional.
- Exact next action: Use AI-009's fixed first match and the AI-005 validation cases for the Android prototype.
