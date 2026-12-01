# Ash & Iron backlog

Search by the stable `AI-NNN` assignment ID. Statuses are Backlog, Ready, In Progress, Blocked and Done. Open an ID below for its deliverable, evidence and next step. See [checkpoints](checkpoint.md) to resume an assignment.

| ID | Priority | Assignment | Assigned to | Status | Depends on |
| --- | --- | --- | --- | --- | --- |
| [AI-001](#ai-001-current-game-and-migration-baseline) | P0 | Audit current game and Unity/mobile migration baseline | Game Architect | Done | — |
| [AI-002](#ai-002-unity-migration-architecture) | P0 | Define Unity targets, runtime boundaries and migration phases | Game Architect | Done | AI-001 |
| [AI-003](#ai-003-mobile-game-direction-and-gameplay-scope) | P0 | Define visual direction, core-loop parity and slice acceptance | Game Architect | Done | AI-001 |
| [AI-004](#ai-004-first-unity-mobile-vertical-slice) | P0 | Implement the first playable Unity mobile vertical slice | Game Coder | Ready | AI-009, AI-012 |
| [AI-005](#ai-005-mobile-validation-plan) | P1 | Create the mobile test matrix and run the prototype baseline | Game Playtester | Done | AI-002, AI-003 |
| [AI-006](#ai-006-migration-review-gates) | P1 | Review the proposed architecture and define migration review gates | Game Reviewer | Done | AI-002, AI-003 |
| [AI-007](#ai-007-mobile-positioning-brief) | P2 | Draft mobile audience positioning and an internal store-page brief | Game Marketing | Done | AI-003 |
| [AI-008](#ai-008-unity-toolchain-preflight) | P0 | Verify the local Unity editor and Android build toolchain | Game Coder | Done | AI-002 |
| [AI-009](#ai-009-fixed-first-match-rules) | P0 | Specify the first playable match and its gameplay parity scenarios | Game Architect | Done | AI-001, AI-003, AI-006 |
| [AI-010](#ai-010-prototype-restart-recovery-on-windows) | P1 | Diagnose the multiplayer server restart test timeout on Windows | Game Coder | Ready | AI-006 |
| [AI-011](#ai-011-physical-android-acceptance) | P1 | Validate the Unity slice on real Android hardware | Game Playtester | Blocked | AI-004, AI-005, physical Pixel 3 |
| [AI-012](#ai-012-unity-project-bootstrap) | P0 | Create the Unity project and verify its Android smoke build | Game Coder | Done | AI-008 preflight |
| [AI-013](#ai-013-mobile-visual-and-touch-polish) | P1 | Polish the first Unity map, units and touch HUD | Game Coder | Backlog | AI-003, AI-004, AI-005 |

## Task details

### AI-001: Current game and migration baseline

**Deliverable** [Current game and Unity migration audit](ai-001-current-game-audit.md).

**Evidence** The Architect verified the current RTS loop, five races across two opposing sides, six maps, Phaser/Capacitor packaging, mobile controls, offline saves, and Node authority. The audit recommends one offline portrait Android skirmish and records local Unity editor and module inventory, plus the checks still needed.

### AI-002: Unity migration architecture

**Deliverable:** [Unity migration architecture](ai-002-unity-migration-architecture.md).

**Evidence** The decision record compares three runtime options and recommends Android first, followed by iOS parity. It retains Phaser as the browser reference and Node/`ws` as the recommended authority for the later online phase. The record covers offline save, protocol compatibility and reconnect sequencing. AI-008 owns toolchain validation.

### AI-003: Mobile game direction and gameplay scope

**Deliverable:** [Mobile product and gameplay direction](ai-003-mobile-product-direction.md).

**Evidence** The brief defines what to keep, simplify or defer, and proposes portrait controls, an illustrated tactical-map look and observable acceptance checks. The 10–15 minute match-length estimate is a playtest hypothesis.

### AI-004: First Unity mobile vertical slice

**Next action** In `unity/`, use AI-009's Start through Recruitment checks to implement the first C# simulation fixtures. Then connect the match to touch controls and the startup flow.

**Acceptance** Build and launch an offline portrait Android match with touch-first controls, a Human player and an Orc AI on one land map. Demonstrate gathering, building, recruitment, exploration, issuing orders, HQ destruction and save/reopen. Run the rules and lifecycle checks from AI-005, AI-006 and AI-009. AI-011 tracks physical-device acceptance.

### AI-005: Mobile validation plan

**Deliverable** [Mobile validation matrix and prototype results](ai-005-mobile-validation.md).

**Evidence** `npm run build` passed. The existing offline solo pause/resume and reopen flow passed in Playwright's emulated Pixel 7 Chromium and iPhone 14 WebKit profiles. The matrix specifies emulator smoke cases and physical Pixel 3 acceptance.

### AI-006: Migration review gates

**Deliverable** [Independent Unity migration review](ai-006-migration-review.md).

**Evidence** The Reviewer checked the proposed offline-first migration against code and tests, then defined gameplay parity, save integrity, lifecycle, touch, device performance and later online/iOS gates. The review found a prototype restart test timeout, now tracked as AI-010.

### AI-007: Mobile positioning brief

**Deliverable** [Mobile positioning and internal store-page brief](ai-007-mobile-positioning.md).

**Evidence** Marketing drafted an audience hypothesis, player promise, creative brief and provisional copy. The brief records the evidence needed to substantiate Unity features, platform availability, monetization and launch claims.

### AI-008: Unity toolchain preflight

**Deliverable** [Unity and Android toolchain preflight](ai-008-unity-toolchain.md).

**Evidence** Unity 6000.6.5f1 created a scratch project in batch mode. The installed Android toolchain compiled the smoke scene and reached Gradle `assembleDebug` before the preflight timebox expired. ADB found zero connected devices. AI-012 owns the longer APK build.

### AI-009: Fixed first-match rules

**Deliverable** [First playable match rules and scenarios](ai-009-first-slice-rules.md).

**Evidence** The Architect specified the fixed land map, Human and Orc initial state, economy, AI milestones, combat, victory, persistence and differences from the TypeScript prototype. A seeded TypeScript run passed resource delivery, construction pause and resume, recruitment, fog, hidden-target rejection and timed melee damage. AI-004 owns the Unity fixtures.

### AI-010: Prototype restart recovery on Windows

**Evidence** The Reviewer recorded 159/160 tests passing. The coordinator reproduced `No matching room message` with `node --disable-warning=ExperimentalWarning --test --test-name-pattern 'on-disk restart restores both multiplayer seats' tests/socket.test.ts` on Windows with Node v24.18.1. A separate child-process probe confirmed that the test's `kill('SIGTERM')` bypasses the Windows shutdown callback. The server relies on that callback to flush the final save before the five-second autosave interval. A portable controlled shutdown should be the first verification. [Node child process documentation](https://nodejs.org/download/release/latest-v24.x/docs/api/child_process.html#subprocesskillsignal)

**Acceptance** Identify whether the failing path is in the host test harness or game persistence, validate both seats and the reserved queue after a controlled restart, and record the check on Windows and CI. Offline Unity work can proceed while this is investigated.

### AI-011: Physical Android acceptance

**Start condition** Obtain an AI-004 build, the AI-005 test matrix and a physical Google Pixel 3 (2018) on Android 12. The user set an eight-year-old phone as the baseline. This model has a Snapdragon 845 and 4 GB RAM. [Google device specifications](https://support.google.com/pixelphone/answer/16043605?hl=en) · [Google factory image catalog](https://developers.google.com/android/images#blueline)

**Acceptance** Run the touch, readability, offline, save, lifecycle and performance cases from AI-005. Retain the build ID, device/OS, measurements and repro steps for failures.

### AI-012: Unity project bootstrap

**Deliverable** A new Unity 6000.6.5f1 project in this repo under `unity/`, with a minimal startup scene and repeatable portrait Android smoke-build entry point. Keep generated caches and build outputs outside version control.

**Evidence** Unity's batch import, C# compile and debug APK build passed. Android package tools verified the launchable activity, portrait orientation, ARM64 ABI, minimum API 31 and target API 36. The Reviewer verified the registered scene, asset metadata, package lock and generated-file exclusions. Device install and launch are pending. [Bootstrap checkpoint](ai-012-unity-bootstrap.md) · [Build instructions](../../unity/README.md)

**Acceptance** Import and compile the project in batch mode. Build a debug APK with ARM64 Android support and record where it can be found or how to rebuild it. Leave install and physical launch pending when a device is unavailable. AI-004 owns the game mechanics and presentation.

### AI-013: Mobile visual and touch polish

**Deliverable** Refine the first land map, faction and unit silhouettes, selection and order feedback, and portrait HUD using the visual direction in AI-003. Validate the direction with labeled screenshots from actual gameplay before producing the full asset set.

**Acceptance** On the Pixel 3, players can recognize units, buildings and faction identity from shape and icons, read orders and affordability at default text scale, and reach frequent controls in portrait. Use AI-005 for touch targets, safe areas and performance measurements. Link gameplay screenshots and measurement results.
