# AI-006: Independent Unity migration review

**Review status:** Conditional approval of the direction; not approval to claim a playable or parity-complete Unity slice.

**Reviewed:** [AI-002](ai-002-unity-migration-architecture.md), [AI-003](ai-003-mobile-product-direction.md), the current Phaser/Capacitor client, Node simulation/AI, persistence and protocol code, relevant tests, and the recorded performance evidence. Game code and the reviewed documents were left unchanged.

## Executive assessment

Android-first, offline-first Unity is a reasonable product choice, and retaining Node/`ws` as the later online authority is the lowest-disruption online architecture. The documents accurately say that there is no tracked Unity project and do not misrepresent browser, WebView, simulator, or Node benchmark evidence as Unity evidence.

The proposed slice is not yet a testable gameplay contract. The repository proves many rules behind the six named verbs, while the documents specify only feature labels and a few content counts. A Unity implementation could satisfy the prose while materially changing gathering delivery, construction, fog memory, order validation, AI progression, combat, or victory. A frozen rules/fixture manifest, durable-save failure semantics, gesture arbitration criteria, an agreed device matrix, and numeric performance budgets are required before migration acceptance. They are review gates, not reasons to reject Unity.

## Findings

### F-01 — High: gameplay parity is named but not bounded by a rules contract

AI-002 asks for gather/build/recruit/move/attack/destroy-HQ and AI-003 preserves exploration and three resources, but neither identifies which mechanics constitute parity and which may intentionally differ. The reference is more specific: resources are credited after delivery; construction can pause/resume; production consumes resources and population; commands validate ownership, visibility, placement, and targets; fog distinguishes unexplored, explored, and visible; and headquarters destruction ends the match. These behaviors are exercised in [economy.test.ts](../../tests/economy.test.ts), [match.test.ts](../../tests/match.test.ts), [scout-exploration.test.ts](../../tests/scout-exploration.test.ts), and [computer.test.ts](../../tests/computer.test.ts). The reference simulation is fixed at 20 Hz in [match.ts](../../src/server/match.ts), and solo reuses that simulation and its AI in [solo-runtime.ts](../../src/client/solo-runtime.ts).

**Impact:** a visually complete Unity slice could pass the current prose criteria while being a different game; later online integration would then require rule changes or maintain permanent offline/online divergence.

**Required disposition:** before C# gameplay implementation is accepted, freeze a first-slice manifest covering entities, costs/timings, starting state, legal/illegal orders, gathering delivery, construction and recruitment, fog transitions, combat targeting/damage, AI behavior boundary, win/loss, tick/time behavior, and intentional deviations. Back it with cross-runtime scenario fixtures (G-01).

### F-02 — High: save recovery requirements lack atomicity, validation, and a bounded-loss contract

AI-002 correctly calls for versioned, migratable local saves and AI-003 requires restoration of the latest valid checkpoint or an explicit recoverable error. The current reference wraps the local slot with `version: 1` in [solo.ts](../../src/client/solo.ts), checkpoints simulation plus AI state in [solo-runtime.ts](../../src/client/solo-runtime.ts), saves every simulated second and on commands/pause, and catches restore failures. Its browser smoke test covers ordinary pause/reopen only in [offline-mobile.spec.ts](../../tests/offline-mobile.spec.ts); it does not prove atomic writes, truncated/corrupt data recovery, storage exhaustion, schema migration, or a process kill during a write.

**Impact:** a background/kill at the wrong time can lose the only checkpoint or resurrect inconsistent simulation/AI state. “Latest valid” is not testable without defining generations and maximum tolerated progress loss.

**Required disposition:** define an envelope version distinct from gameplay schema version, atomic two-generation commit, checksum or full structural validation, previous-good fallback, migration policy, retention/deletion behavior, and a maximum data-loss interval. Test pause, OS background, force-stop, kill during write, corrupt newest generation, upgrade from the prior supported version, low/no storage, and completed-match saves (G-02/G-03).

### F-03 — High: the reference baseline is not currently green

A local `npm test` run on 2026-12-01 executed 160 tests: 159 passed and `on-disk restart restores both multiplayer seats and a paid training queue` in [socket.test.ts](../../tests/socket.test.ts) failed by timing out waiting for a room message. The same run passed deterministic headquarters victory, serialized solo simulation/AI restoration, economy, exploration, touch-input unit tests, both faction AI economy/victory cases, and socket reconnect coverage.

**Impact:** without triage and a pinned green reference revision, migration comparisons can confuse an existing regression or flaky integration test with Unity drift. This does not block Unity project scaffolding or offline prototyping, because the failure is in server restart recovery, but it blocks declaring the reference baseline frozen for parity and blocks online migration acceptance.

**Required disposition:** reproduce and classify the failure; pin a commit whose required parity suite is green, recording any explicitly quarantined unrelated test with owner and expiry (G-00).

### F-04 — Medium: touch direction is sensible, but simultaneous gesture behavior has no acceptance oracle

AI-003 specifies tap selection, contextual commands, optional one-finger pan, two-finger pan/pinch, cancellation, 48 dp frequent controls, and accidental-command testing. Existing reference tests already encode useful arbitration behavior—pinch/pan consumes both fingers through release, one-finger camera mode does not issue orders, and stale pointers reset—in [input.test.ts](../../tests/input.test.ts). The proposal does not define drag slop, long-press behavior, second-finger transitions, capture loss, UI-over-world priority, or a numeric accidental-command threshold.

**Impact:** controls can technically expose every action yet remain unreliable on a phone, especially when a second finger arrives during selection or a gesture ends outside the battlefield.

**Required disposition:** adopt a gesture state table and device tests for tap, pan, pinch, second-finger add/remove, cancellation/interruption, UI occlusion, edge/system gestures, and rapid repeated commands. Record command logs and require zero unintended gameplay commands in the scripted suite; set the observed-user accidental-command threshold before release sign-off (G-04).

### F-05 — Medium: performance criterion cannot pass or fail until devices and budgets are fixed

AI-003 appropriately avoids inventing numeric Unity results, but “no essential action becomes unavailable or unreadable” is subjective. Existing measurements in [performance/README.md](../performance/README.md) are Node simulation and browser-oriented workloads and explicitly are not physical-phone, rendering, thermal, or long-session evidence.

**Impact:** performance work has no completion boundary, and a five-minute run can miss thermal throttling, save spikes, garbage-collection stalls, and long-session memory growth.

**Required disposition:** before optimization acceptance, approve the minimum device/OS matrix and representative unit-count scenario, then set frame-time percentile, worst hitch, memory ceiling/growth, startup/resume, save duration, battery/thermal, and touch-to-feedback budgets from the first instrumented build. Run at least a 20-minute sustained scenario plus the five-minute dense battle (G-05).

### F-06 — Medium: portrait-only is a product choice, but lifecycle behavior under non-portrait and OS interruption still needs definition

Portrait-first, Android-first, one map, human-vs-orc, limited roster, and deferred online/naval/heroes are legitimate scope choices, not defects. However, the current Android wrapper requests portrait and the existing docs acknowledge that Android can override orientation on large screens ([mobile-app.md](../mobile-app.md), [AndroidManifest.xml](../../android/app/src/main/AndroidManifest.xml)). The Unity brief does not specify behavior on rotation/configuration change, split-screen/resizing, phone calls, audio focus loss, permission/system dialogs, low-memory recreation, or resume after process death.

**Impact:** the approved portrait flow may clip, restart, advance while hidden, or overwrite a valid save on real devices.

**Required disposition:** explicitly support or reject large-screen/multi-window configurations and test the lifecycle matrix in G-03. Unsupported configurations must fail gracefully rather than corrupting or silently restarting a match.

### F-07 — Medium: later online reuse is sound, but compatibility work must precede the Unity adapter

AI-002 correctly observes that [protocol.ts](../../src/shared/protocol.ts) is a TypeScript union rather than a version-negotiated schema. The server currently owns validation, visibility, outcomes, room lifecycle, and recovery; preserving this boundary is supported by [architecture.md](../architecture.md) and the socket tests. Full snapshot first, optional deltas later, is the correct sequence.

**Impact:** implementing DTOs ad hoc in C# would create silent enum/default/null drift and could expose information or accept commands differently from the browser client.

**Required disposition:** online work remains outside the first slice. Before it begins, publish versioned canonical JSON fixtures for every in-scope message, limits and unknown-field behavior, incompatible-version errors, visibility fixtures, and reconnect/full-snapshot recovery tests (G-07).

## True blockers versus product choices

### Blockers to acceptance

- **Before gameplay-parity sign-off:** G-00 green pinned reference and G-01 frozen executable parity manifest.
- **Before save/lifecycle sign-off:** G-02 and G-03, including destructive interruption and fallback tests on a physical Android device.
- **Before touch sign-off:** G-04 on the minimum physical device; emulator/mouse evidence is insufficient.
- **Before performance sign-off:** an approved minimum device and numeric budgets under G-05.
- **Before online implementation/sign-off:** G-07 contract/version fixtures. This is not a blocker to the offline slice.
- **Before iOS sign-off:** Mac/Xcode/signing access and an approved iPhone matrix. This is not a blocker to Android-first work.

### Product choices requiring approval, not technical blockers

- Android-first sequencing; portrait-only first slice; iOS later.
- Keeping Phaser/Capacitor as the browser reference and deferring Unity WebGL.
- One land map, human-vs-orc, a limited roster, illustrated tactical-map hypothesis, and deferral of naval, heroes, upgrades, formations, templates, online, and full race parity.
- The 10–15 minute match-length study hypothesis and 12-session sample.
- Reusing Node/`ws` online authority rather than rewriting the backend.

## Scoped migration review gates

| Gate | Evidence required to pass |
| --- | --- |
| **G-00 Reference baseline** | Pin source revision, Unity/editor version, build settings, device/OS versions, and slice manifest revision. Required TypeScript parity tests pass; any quarantine is unrelated, documented, owned, and time-bounded. |
| **G-01 Gameplay parity** | Canonical seeded scenarios run in TypeScript and Unity. Compare initial state, accepted/rejected intents, state at named checkpoints, resources after delivery/spend, building/recruit completion, fog 0/1/2 transitions, combat casualties/HP, AI milestones, and HQ result. Exact equality is required for discrete rules; numeric tolerances and every intentional deviation are approved in advance. Fresh and save/resume runs reach the same result. |
| **G-02 Save integrity** | Versioned envelope and schema; atomic current/previous generations; full validation; prior-good fallback; migration from the prior supported schema. Automated tests cover normal save, corrupt/truncated newest save, kill during commit, storage failure, unknown/newer schema, and completed match. No silent blank-match replacement. Maximum progress loss is specified and met. |
| **G-03 Lifecycle** | On the minimum physical Android phone, verify Home/background/foreground, screen lock, phone/audio interruption, system dialog, configuration/resizing policy, force-stop, OS process kill, and cold reopen. Simulation does not advance while paused; each transition preserves the latest committed valid state; audio/input restore once; repeated transitions do not duplicate timers or commands. |
| **G-04 Touch/readability** | Every core-loop action completes without mouse/keyboard/hover. Scripted gesture matrix produces zero unintended gameplay commands. Frequent targets are at least approved 48 dp including spacing; safe areas and default text scale do not obscure/truncate essential state. Selection, target, affordability/error, order acceptance, threat, faction, and fog state are distinguishable without color alone. Test with system gesture and three-button navigation where supported. |
| **G-05 Performance** | Approved minimum device, release-like build, fixed dense-battle fixture and telemetry artifact. Budgets cover p50/p95/p99 frame time and worst hitch, memory peak/growth, startup, background resume, checkpoint duration, touch-to-visible-feedback, thermal state, and battery drain. Pass a cold five-minute dense battle and a sustained 20-minute run without control loss, unreadable state, crash, or budget breach. |
| **G-06 Offline packaging** | Install release-like APK, enable airplane mode before launch, cold-start and complete the loop. No runtime asset/network dependency, analytics/auth failure, or backend wait blocks play. Upgrade preserves a supported save; uninstall/clear-data behavior is documented. |
| **G-07 Online contract (later phase)** | Version negotiation and canonical JSON fixtures validate Node and C# serializers; malformed/oversize/unknown messages fail as specified; Unity sends intent only; Node remains authoritative for ownership, bounds, fog, damage and outcomes. Full snapshot/reconnect/seat-token recovery passes before delta transport is enabled; browser clients remain compatible. |
| **G-08 iOS parity (later phase)** | Repeat G-02 through G-06 on the approved physical iPhone/iOS matrix, plus safe-area, interruption, process-reclamation, audio, signing and upgrade checks. Android success is not accepted as iOS evidence. |

## Hand-off checkpoint

The Architect can proceed with reversible Unity project/bootstrap work and a throwaway interaction prototype. Before committing the C# simulation design, Product/Architecture should approve the slice manifest and intentional deviations; QA should pin G-00 and turn representative TypeScript cases into G-01 fixtures. Persistence should be designed with G-02 before the first production save is emitted, not added after gameplay. Device procurement/selection should happen early enough to establish G-03 through G-05 budgets.

**Review conclusion:** approve the recommended direction conditionally. Do not label the Unity slice gameplay-parity, save-safe, touch-ready, performant, or platform-ready until its corresponding gate passes with retained evidence.
