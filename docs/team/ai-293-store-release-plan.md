# AI-293: App Store and Google Play release plan

Role: Game Architect. Date: 2026-12-20. Docs only. No code, no account login, `C:\projects\_sdk\` not opened. Inputs: checkpoint top entries, [AI-256 PvP information policy](ai-256-pvp-information-policy.md), user decisions D-256-01 (v1 unranked, room-code friend matches; ranked later).

Legend: **Fact** = from repo docs. **Recommend** = my proposal. **Verify** = store or vendor policy I could not confirm as current; check the official page before acting. All prices are from memory unless cited; treat them as verify.

## Recommendation

1. Ship **Android first** (Google Play internal, then closed, then production). It needs no Mac, and a Windows-only dev machine can produce the AAB. iOS follows once a cloud Mac build path is proven.
2. Launch v1 as **free, unranked, room-code friend matches, no accounts, no IAP, no ads**. This removes account-deletion, payments, ads-disclosure and most privacy surface. Add cosmetics-only IAP in a later release.
3. Stay on the **100 CCU Photon plan** for the closed test and soft launch. Raise only when measured peak nears ~70.
4. Do the store-independent work now (privacy policy, version handshake, safe areas, crash reporting decision), because it is cheap and blocks every submission.

## 1. Accounts and costs the user must create

| Item | Cost (verify) | Notes |
|---|---|---|
| Google Play Console developer account | one-time about 25 USD | Identity verification required. Personal accounts created after Nov 2023 have had a closed-test requirement (about 12 testers for 14 days) before production: **verify current numbers**. Organization accounts need a D-U-N-S number: verify. |
| Apple Developer Program | about 99 USD/year | Individual or Organization (org needs D-U-N-S). Needed for TestFlight and App Store. |
| Mac or cloud Mac for iOS | Unity Build Automation (priced per build minute or plan: verify), Xcode Cloud (included hours with the Apple program: verify), or a rented Mac in the cloud | Unity iOS build outputs an Xcode project; Xcode on macOS must archive and sign it. |
| Photon (Quantum) | 100 CCU launch plan free (AI-256 S3, dated 2026-12-07); 200 CCU 8 USD/mo; Gaming Circle seat 125 USD/mo Single | Quantum dev seat terms still an open question (AI-230 decision 5). |
| Privacy policy hosting | 0 USD | A static page on the existing Render Static Site is enough. |
| Support email and website | domain cost only | Both stores require a support contact. |
| Optional: crash reporting (Firebase Crashlytics, Sentry, Unity Cloud Diagnostics) | free tiers | Affects privacy forms; decide in section 8. |

Recommend: use one dedicated studio email for both consoles, with 2FA, not a personal address.

## 2. Build pipeline

**Android (Fact: Pixel 3, Android 12 is the baseline device)**
- Unity builds an **AAB** for Play (APK only for local sideload tests). Enable Play App Signing; Unity uses an **upload key**, Google holds the app signing key.
- Keystore storage (Recommend): create the upload keystore once; keep two encrypted copies offline (password manager vault plus an encrypted USB or cloud vault) with the passwords stored separately. **Never commit** the keystore or passwords to git, not even a private repo, and never to `unity/` or CI logs. In CI, inject as secret variables or a secure file. If the upload key is lost, Play support can reset it, but only because Play App Signing is on; do not skip it.
- Pipeline: first manual local AAB build from the Unity editor on this PC (proves the path), then a CI job (GitHub Actions with a Unity license secret, or Unity Build Automation) once the manual path is green.
- Target API level: Play requires a recent target API each year: **verify the current required level** before the first upload and set it explicitly.
- Play also requires **16 KB page size** support for new apps targeting recent Android versions (verify date and applicability). Unity 6000.x and the Quantum native/managed code must be checked: Quantum is mostly managed, but any native plugin (Photon transport) must be aligned. Verify against Unity 6000.6 release notes.

**iOS**
- Needs macOS + Xcode. Options: (a) Unity Build Automation (cloud Mac, signing credentials uploaded to Unity's dashboard), (b) Xcode Cloud, (c) rented Mac, (d) borrowed Mac. Recommend (a) or (b); decide after Android is in internal testing.
- Signing: Apple Distribution certificate + provisioning profile + App Store Connect API key. Store these in the CI secret store; the API key (.p8) cannot be re-downloaded, so keep an encrypted backup.
- Bundle ID and Android package name should match one reverse-DNS string, chosen once (cannot change after publishing). User decision.
- Apple Silicon only matters for the build Mac; the game ships ARM64.

## 3. Unity player settings to decide

| Setting | Recommend | Reason |
|---|---|---|
| Scripting backend | IL2CPP on both | Required for ARM64 on Android; required on iOS; better runtime speed. Quantum sim is C#, so IL2CPP build time and the generated-code size need one measurement. |
| Android architecture | ARM64 only (drop ARMv7) | Play requires 64-bit; Pixel 3 is ARM64; smaller AAB. Excludes very old 32-bit-only phones, which is acceptable for an RTS. Decision for user: confirm. |
| Android min SDK | API 26 (Android 8.0) as a starting point, or 28 | Check what Unity 6000.6 supports as minimum (verify). Higher min means fewer test devices to support. Pixel 3 runs Android 12 so is covered. |
| Android target SDK | Latest required by Play (verify) | Policy-driven. |
| iOS min version | iOS 15 or 16 (verify what Unity 6000.6 supports) | Choose by Unity minimum and analytics of who plays; no data yet. |
| Orientation | Portrait locked (Fact: portrait RTS direction) | Disable auto-rotation to landscape, so tablets also get portrait. Provide iPad behavior decision: ship iPhone-only first (Recommend) to avoid iPad screenshot and layout requirements. |
| Safe areas | Apply `Screen.safeArea` in the IMGUI HUD; test notch, punch-hole, gesture bar, Android cutout mode "short edges" | Fact: HUD is IMGUI, so safe-area handling is manual. This needs a card (AI-293c). |
| Graphics | Keep built-in renderer (Fact); Vulkan with GLES3 fallback on Android (verify stability on target devices) | Pixel 3 supports Vulkan. |
| Stripping and size | Managed stripping Medium; check IL2CPP does not strip Quantum reflection-used types (link.xml) | A frequent release-only crash source: build and play a release build, not only editor. |
| App size | AAB under 150 MB base (Play limit, verify) | Web build is ~15 MB, so far inside it. |
| Splash and icons | Original Ash & Iron art only, adaptive icon (Android), no alpha icon (iOS) | Unity splash removal is a licensing question: verify per Unity plan. |
| Incremental GC / frame pacing | Enable Android frame pacing (Swappy) | Smoother 30/60 fps on phones. |

## 4. Quantum / Photon production needs

- **CCU scaling (Fact, AI-256):** 100 CCU free launch plan, 200 CCU 8 USD/mo, 500 CCU 125 USD/mo, 1,000 CCU 250 USD/mo. One app, games only, 0.3 TB/month. The launch plan cannot be returned to once you move to paid. Recommend: stay at 100 until a closed test peak shows ~70; set an alert (Photon dashboard) at 70 percent. Room-code matches are 2 players, so 100 CCU is about 50 concurrent matches. An open store listing can exceed this in a viral day; define behavior at capacity (friendly "servers busy" screen, no crash). Add to AI-293g.
- **Separate dev and production apps:** one app id for dev (20 CCU) and one for production, so tests do not eat production CCU. Note "one app per account" on the 100 CCU launch plan: verify whether a second dev app is still allowed. The AppId must stay out of the repo (Fact: local PhotonServerSettings only; checkpoint says Claude checks AppId hygiene on every commit). For store builds, inject via build-time config, not a committed asset.
- **Regions:** pin to a small set (EU, US East, Asia, maybe South America) and let the client best-region ping pick; for room-code matches both players must use the **same region**, so the room code should encode or look up the region (e.g. a region character in the code). Verify behavior against Quantum 3.1 lobby APIs. Cross-region play adds latency; Quantum handles input delay but feel suffers above about 150 ms round trip (inferred).
- **Version handshake (required before any public build):** Quantum needs identical sim code, asset DB and config on all peers, or desync. Recommend a three-part check at room join: (1) app version string and build number, (2) sim/rules version hash (derived from Simulation + Quantum config checksum), (3) map and ruleset id. On mismatch: refuse join with "Update required" and a store link; never start. Use the Photon app version field (separates matchmaking pools per version) plus an in-room check. Policy: a version is supported for N days after a release, then the force-update screen applies. Old versions must not share a pool with new ones. Both stores update gradually, so expect days of mixed versions at every release; staged rollout interacts with this (verify: use Photon AppVersion pooling so each version only matches itself, and communicate it).
- **Cheat surface (Fact, AI-256):** every client holds full state, so maphack and bots are possible; fog filtering is impossible in deterministic lockstep. Store text must not promise fair-play security or rankings. Ship friendly-only, sim-side command validation, command-log recorder (AI-246), report button. Ranked is a separate gate. A modified client cannot change another player's simulation but can desync itself; handle a desync as "match ended, no result".
- **Disconnects and background:** mobile OS backgrounding drops connections. Define reconnect window (rejoin within X seconds) and a loss rule for room-code friendly matches (simply end as abandoned). Needs a design decision and a test on real phones.
- **Data:** Photon processes IP addresses and a user id. It must appear in the privacy policy; Photon has its own GDPR documentation (verify).
- **Authority (Fact):** online authority via Node/`ws` remains the project's later phase; Quantum here only relays inputs. The web test host on Render Static Site (branch `web-build`) is separate from store release.

## 5. Store requirements

Common:
- **Privacy policy URL** (both stores), hosted on a stable public URL; states data collected (Photon connection/IP, device id if any, crash data if any), purpose, retention, contact, children statement, deletion contact. Draft under AI-293b.
- **Support URL/email**, marketing text, short description, long description, keywords (Apple), category (Games > Strategy).
- **Age rating questionnaires:** Apple (new rating questionnaire since 2025, verify exact version and deadlines) and Google IARC. Expected content: fantasy violence among units, no gambling, no user-generated text if chat is absent. **Decision:** no free-text chat in v1 (avoids moderation, UGC policy and report/block obligations; if chat or player names appear, UGC rules apply: verify). Room codes and fixed emotes only.
- **Screenshots:** Apple needs sizes for the current largest iPhone class (and iPad only if iPad supported); Google needs phone screenshots plus a feature graphic (1024x500) and 512x512 icon. Exact pixel sizes: verify in the consoles at submission time. All screenshots must be in-game original art, no Warcraft III assets or references in text or metadata.
- **Trademark and content:** the Warcraft III reference is readability-only. Do not use "Warcraft", "Orc"-style Blizzard-specific names or terms in store text; "Orc" itself is generic fantasy but avoid lookalike unit names and keywords (verify with a quick IP review; user decision).

Google Play:
- **Data safety form** (declare Photon IP/device data, crash logs if used, no ads, no data sold).
- **Content rating (IARC)**, **target audience** (choose 13+ or 16+ to avoid Families Policy; do not target children), **ads declaration** (No ads), **app access** (no login needed), government/financial/health declarations (No).
- Closed-test requirement for new personal accounts (verify).
- Account deletion: only needed **if the app lets users create accounts**; v1 has none (Recommend: keep it so). If Photon uses a device-bound anonymous id only, state that.

Apple:
- **App Privacy "nutrition labels"** in App Store Connect; **App Tracking Transparency** not needed if no tracking (no ads, no cross-app ids). Apple's required-reason API declarations and **PrivacyInfo.xcprivacy** manifests for the app and third-party SDKs (Unity and Photon): verify Unity 6000.6 and Photon ship manifests.
- **Export compliance** (encryption): standard HTTPS/WebSocket usage normally qualifies for the exempt answer: verify and set `ITSAppUsesNonExemptEncryption` accordingly.
- **Account deletion in-app** is required **if accounts can be created in the app** (verify): v1 has none.
- **Sign in with Apple** is only required if third-party social login is offered: avoid social login in v1.
- App Review requires a working app without hardware beyond a phone; for a PvP app **supply a demo path** (offline vs AI skirmish, which already exists) so the reviewer can see the game without an opponent. Include review notes on room codes.
- Apple 4.2 minimum functionality and 2.1 completeness: crash-free, no placeholder art.
- **IAP (later):** cosmetics-only; product rules say no pay-to-win. Both stores take 15 to 30 percent (verify the current small-business tiers). Purchases must never touch the sim (Fact: entitlements isolated from deterministic rules). Loot-box-style randomized paid items are disallowed by our rules and subject to odds disclosure in both stores: avoid.
- **No ad breaks** (product rule): the "Contains ads" answer is No.

## 6. Testing channels

| Channel | Use | Notes |
|---|---|---|
| Local APK sideload | first device smoke on Pixel 3 | AI-011 stays Blocked until a physical Pixel 3 exists. |
| Play Internal testing | up to 100 testers (verify), available within minutes to hours | First real store pipeline test; needs the privacy policy URL only for later tracks. |
| Play Closed testing | meets the new-account production gate if applicable; also the 100 CCU load test | Track installs over days. |
| Play Open testing | optional soft-launch | Public listing. |
| TestFlight internal | up to 100 internal members (verify), no review for internal | Needs an Apple account and a Mac or cloud build. |
| TestFlight external | public link, needs Beta App Review, up to 10,000 testers (verify) | Good for the external playtest in `START-HER.md`. |
| Web build on Render Static Site (`web-build` branch) | design and friend playtests, no store account | Fact: Quantum relays inputs, sim on clients. Not a store substitute; touch, safe-area and performance differ. |

Pre-release gates for any public track: AI-006 gates, version handshake working across two different build numbers, a two-device (or two-instance) room-code match, a forced-desync test, a background-and-return test, and a release (stripped IL2CPP) build played start to finish.

## 7. Performance budgets on low-end phones

Fact baseline: Pixel 3 (Pixel 3 class, Android 12) per AI-014/AI-019; Fact from checkpoint: AI-248a nav at 1,000 units p95 about 3 ms in the editor (editor only, not a phone figure). Budget values below are proposals so Playtester and Reviewer compute the same pass/fail; **the binding table lives in AI-014/AI-019 and MAALEPLAN.md; align, do not fork**.

| Metric | Proposed pass line on Pixel 3, release IL2CPP build |
|---|---|
| Frame time | p95 under 33.3 ms (30 fps) over a 5-minute 2-player match; p99 under 50 ms; no frame above 100 ms during battle spikes more than 3 times |
| Sim tick (20 Hz) | p95 under 20 ms per tick including Quantum, measured on device |
| Memory | peak under 1.2 GB resident for the whole app (Android low-memory kill risk), under 600 MB recommended |
| Install size | AAB download under 150 MB; install-on-device under 400 MB |
| Cold start | to main menu under 6 s; join room under 5 s on Wi-Fi (verify with network profile) |
| Battery and heat | 20-minute match drops battery under 12 percent and shows no thermal throttle to under 50 percent of peak frame rate (measure with `dumpsys thermalservice` or equivalent) |
| Network | under 20 KB/s per client average (inferred; Quantum sends inputs only); recover from a 5 s outage or fail cleanly |
| Stability | zero crashes in 10 consecutive 10-minute matches; ANR rate under 0.47 percent and crash rate under 1.09 percent are Play's "bad behavior" thresholds (verify) |

Evidence rule: numbers from the editor or Windows do not count. A physical device, build id, scene, and capture method are required. Until a Pixel 3 is available, mark every on-device row "unverified".

## 8. Decisions only the user can make

1. Platform order: Android first, iOS later (Recommend yes). Is a Mac or cloud-Mac budget available for iOS? Which service?
2. Account holder: personal or organization (D-U-N-S) for each store; which legal name appears as seller; which country and tax profile.
3. Bundle ID and package name (permanent).
4. Final app name, short store name, and a trademark check on "Ash & Iron".
5. Pricing model for v1: free with no IAP (Recommend) versus paid. Later IAP: cosmetics only, confirmed.
6. Minimum devices: Android min API and iOS min version; ARM64-only; iPhone-only versus iPad.
7. Target audience and age rating: 13+ or 16+ (Recommend not child-directed).
8. Chat: none in v1 (Recommend), only fixed emotes and room codes.
9. Crash and analytics SDK: none, or Crashlytics/Unity Diagnostics; this affects privacy forms and data safety answers. Recommend crash reporting only, no behavioral analytics for v1.
10. Privacy policy and support contact: who owns them, which email, which hosting URL.
11. Photon: which plan after launch (stay at 100 CCU, then 200 at 8 USD/month), who pays, and whether a separate dev app is allowed on the launch plan (verify). Gaming Circle seat terms (open from AI-230).
12. Region policy: pin regions for room codes (Recommend yes).
13. Where the upload keystore and Apple API key are stored, and who holds the recovery copy.
14. Soft-launch countries and staged rollout percentage; whether to do a closed test first.
15. Ranked: stays out of v1 (D-256-01); revisit after external playtest (AI-256 decision 2). No ladder wording in store text.
16. Support policy: how long old versions stay supported before force-update.

## 9. Sequenced cards (proposal)

Owner lane in brackets. Effort values are agent-days (inferred). Cards are local labels under AI-293, not new IDs.

| Card | Scope | Owner | Depends on | Acceptance check |
|---|---|---|---|---|
| **AI-293a** User decisions and accounts | Section 8 decisions 1-4, 7, 10, 13; create Google Play Console account first (verification can take days); start Apple Developer enrollment | User | none | Console account verified; bundle id chosen and recorded in this report |
| **AI-293b** Privacy policy and support page | Draft policy (Photon IP, crash data if any, no accounts, no ads), host on Render static site, support email; also in-lobby friendly-match policy text from AI-256 Stage 0 | Claude docs lane + game-marketing review | AI-293a decisions 7-10 | URL loads publicly; text matches Data safety answers; no claim of ranked or fair-play security |
| **AI-293c** Mobile player settings and safe area | IL2CPP, ARM64, min/target SDK, portrait lock, safe-area handling in IMGUI HUD, stripping `link.xml`, Android frame pacing; unity/ only | Codex or Claude Unity lane (one writer on `FirstMatchRuntime.cs` and the scene) | AI-293a decisions 6 | Release IL2CPP Android build starts on an emulator-free check: build succeeds; HUD buttons stay inside the cutout in a simulated safe-area test; Pixel 3 evidence remains pending |
| **AI-293d** Version handshake | App version, sim/ruleset hash, map id compared at join; refuse and show update screen; Photon AppVersion pooling | Claude (needs AppId, local only) | AI-253a room code, AI-246 | Two builds with different hash refuse each other, same hash joins; unit/fixture proof; AI-009 fixtures unchanged |
| **AI-293e** Android AAB pipeline and signing | Manual AAB build, upload keystore, Play App Signing, secrets handling, then CI job; AppId injected at build time | Codex pipeline + user for keystore | AI-293a, AI-293c | AAB produced reproducibly; keystore not in git (grep check); `git status` shows no secrets; uploaded to Play Internal track |
| **AI-293f** Play internal then closed test | Store listing draft, data safety form, IARC rating, content declarations, screenshots, 2-device testers | User + Playtester | AI-293b, AI-293d, AI-293e | Internal build installs from Play on a real device; 14-day closed test running if required (verify); data safety submitted |
| **AI-293g** Production load and failure behavior | Capacity screen at CCU limit, reconnect rule, separate dev/prod Photon apps, CCU alert at 70 percent | Claude + Playtester | AI-293d, AI-253a | Simulated 100 CCU limit shows a clean "busy" message; reconnect test passes on two real phones; dashboard alert configured |
| **AI-293h** Device performance gate | Section 7 budgets measured on the Pixel 3 (AI-011) and one other low/mid phone | Playtester + Reviewer | physical device, AI-293c | Table of measured values with build id and capture method; each row pass/fail computed from section 7 |
| **AI-293i** iOS pipeline | Mac or cloud build path, signing, PrivacyInfo manifests, export compliance, TestFlight internal then external | Codex pipeline + user | AI-293a, AI-293c | TestFlight internal build installs; App Review demo path (offline vs AI) works without an opponent |
| **AI-293j** Store art and review prep | Original screenshots, feature graphic, icon, trailer optional; art review for visual quality (AI-020) and gameplay feel (AI-021) on the same frozen candidate; IP check of names | Art director + RTS expert + game-marketing | candidate freeze | Both specialist gates recorded with owner and retest for each blocker; no third-party art; storefront text reviewed |
| **AI-293k** Production submission | Staged rollout (for example 10 percent first), monitor crashes and CCU for 72 hours, support response plan | User + Reviewer | all above | Release go/no-go checklist signed; rollback plan (halt rollout, bump version, force-update screen) documented |

Critical path: AI-293a, AI-293c, AI-293d, AI-293e, AI-293f. AI-293b can start immediately in parallel. AI-293i waits for the Android path. Nothing here touches Phaser, Node, Capacitor, CI, or `render.yaml`, except hosting the privacy page, which should use the planned Render Static Site and is a separate small change.

## 9b. Concrete Unity player settings (proposed values, unity/ProjectSettings; verify field names in 6000.6.5f1)

| Area | Setting | Proposed value |
|---|---|---|
| Identification | Company / Product / Bundle ID | studio name / Ash & Iron / one reverse-DNS id (permanent), same on both OS |
| Identification | Version / Bundle Version Code (Android) / Build (iOS) | semantic `0.1.0`; integer code incremented by CI on every upload (stores reject repeats) |
| Resolution | Default orientation | Portrait; Portrait Upside Down off; Landscape off |
| Resolution | Android render outside safe area | Off for the HUD; world camera may draw under the cutout, HUD clamps to `Screen.safeArea` |
| Resolution | Target frame rate | 30 on phones (Application.targetFrameRate = 30), 60 only after the AI-293h gate passes; vSync off on mobile |
| Other (Android) | Scripting backend / API level | IL2CPP / .NET Standard 2.1 (or whatever Quantum 3.1 requires: verify) |
| Other (Android) | Target architectures | ARM64 only; ARMv7 off |
| Other (Android) | Min / Target API | min 26 (verify Unity floor), target = Play's required level at submission |
| Other (Android) | Graphics APIs | Vulkan first, OpenGLES3 second; if a device-specific Vulkan bug appears, flip order via Auto Graphics off |
| Other (Android) | Build format | App Bundle (AAB) on; Split Application Binary off (size is small); Custom keystore = upload key from a secure path outside the repo |
| Other (Android) | Optimized frame pacing | On (Swappy) |
| Other (Android) | Install location / internet | Automatic; internet access Require |
| Other (iOS) | Target min iOS | 15 or 16 (Unity floor: verify); Architecture ARM64; Camera/mic usage strings empty because unused (do not request permissions) |
| Other (iOS) | Requires persistent WiFi / hide home indicator | Off / On during a match only |
| Other (both) | Managed Stripping Level | Medium; ship a `link.xml` for Quantum and any reflection-created types |
| Other (both) | IL2CPP Code Generation | Faster runtime (default) for release; try Faster (smaller) builds only if AAB size matters |
| Other (both) | Color space / Auto-graphics | Gamma on low-end if the art pipeline allows (check the AI-265 look first), otherwise Linear with GLES3/Vulkan |
| Quality | Levels | Single mobile level; shadows off or one cascade, anti-aliasing off or 2x, texture quality half on 3 GB or less devices |
| Player | Splash | Original Ash & Iron splash; removing the Unity splash depends on the Unity plan (verify) |
| Player | Strip engine code | On; remove unused modules (physics 3D, cloth, video, vehicles) in Package Manager built-in packages |
| Texture/asset | Compression | ASTC on both platforms; ETC2 fallback is not needed on ARM64 devices that support ASTC (verify minimum device list) |
| Permissions | Android manifest | Only INTERNET and ACCESS_NETWORK_STATE; no ad id, no storage, no location. This keeps the data safety form short |
| Debug | Release build | Development Build off, script debugging off, `Debug.Log` stripped or routed to a ring buffer for the report button |

Check: after settings are applied, build a Development and a Release AAB once and compare size and first-boot time on the same device (AI-293c acceptance).

## 9c. Costed CCU and traffic scaling (Fact: AI-256 section 1 plan table; the page was dated 2026-12-07; verify before purchase)

Assumptions (inferred, replace with measured values from the closed test): a room-code match is 2 players, so 1 match is 2 CCU. A player plays about 2 matches per day of 10 minutes; browsing, lobby and waiting add about 5 minutes. Peak concurrency is about 8 percent of daily active users (DAU) in one region, a typical rule of thumb for small games.

| Plan | Monthly cost | CCU cap | Matches at once (2 per match) | Approx. DAU supported at 8 percent peak | Approx. MAU (DAU/MAU 20 percent) |
|---|---|---|---|---|---|
| Launch (free, one app) | 0 | 100 | 50 | about 1,250 | about 6,000 |
| 200 CCU | 8 USD | 200 | 100 | about 2,500 | about 12,500 |
| 500 CCU | 125 USD | 500 | 250 | about 6,250 | about 31,000 |
| 1,000 CCU | 250 USD | 1,000 | 500 | about 12,500 | about 62,000 |
| 2,000 CCU | 500 USD | 2,000 | 1,000 | about 25,000 | about 125,000 |
| Premium (per peak CCU) | 0.50 per peak CCU, 1,000 minimum | n/a | n/a | from about 2,000 CCU equivalent | n/a |

Traffic: the free tier includes 0.3 TB per month; extra traffic is 0.05 USD per GB in EU/US. Quantum sends inputs only. Planning figure (inferred): 5 KB/s per client during a match, so one 10-minute match is about 3 MB per player, 6 MB per match. 0.3 TB covers about 50,000 matches a month. Overage at 50,000 extra matches is about 15 USD. Traffic is therefore not the binding cost at these scales; CCU is. Measure real KB/s in AI-293g before trusting this.

Other monthly lines:
- Gaming Circle developer seat: 125 USD (Single), 500 (Starter), 1,000 (Pro). Terms unresolved (AI-230 decision 5); recurring cost as long as development continues.
- Render static site for web build and policy page: free tier is enough (verify).
- Optional report/log storage (AI-256 Stage 1): tens of USD at most (inferred).
- Annual: Apple 99 USD; one-time Google 25 USD (verify).

Scaling rules (Recommend):
1. Stay on Launch while measured peak CCU is below 70. Alert at 70 percent of cap.
2. Move to 200 CCU (8 USD) when two peaks above 80 occur in a week. The launch plan cannot be returned to; the 8 USD step is cheap, so the risk is low.
3. Move to 500 CCU (125 USD) only when the 200 plan peaks above 160 and the user has a revenue source or accepts the cost. Note the 125 USD step is a 15x jump: if a spike is a one-off, prefer the capacity screen instead.
4. If concurrent demand requires 2,000 or more, price Premium or Enterprise on request, and re-evaluate ranked (AI-256 stage 3).
5. A launch spike (press, streamer) can exceed any plan in minutes: the capacity screen (AI-293g) is the safeguard, not buying ahead.
6. Run a controlled load test before a public launch: 30 to 50 scripted bots or testers in room-code matches for 30 minutes, record peak CCU, KB/s per client, join time. Photon's published CCU is per concurrently connected client, including lobby and reconnect attempts (verify), so reconnect storms count.

Break-even note for the user: with no IAP and no ads in v1, all of these costs are out of pocket. A 125 USD seat plus the 8 USD plan is about 133 USD per month, so the free launch plan is only free for the CCU line; the seat is the real fixed cost (verify whether it is required once development stops).

## 9d. Realistic sequence with rough effort

Effort is agent-days or user-hours (inferred). Wall time depends on store waits, shown separately. Assumes the currently running Codex/Claude queues continue and AI-253a lands first.

| Order | Card | Effort | Waiting time outside our control | Notes |
|---|---|---|---|---|
| 1 | AI-293a decisions and accounts | user 2 to 3 hours | Google identity verification 1 to several days; Apple enrollment 1 to 7 days (org with D-U-N-S can take weeks: verify) | Start this first, it is the only card with external lead time |
| 1 (parallel) | AI-293b privacy page | 0.5 agent-day | none | Needs decisions 7 to 10 |
| 2 | AI-293c player settings and safe area | 1.5 to 2.5 agent-days | none | Safe-area handling in IMGUI is the biggest part; needs the one-writer rule for `FirstMatchRuntime.cs` |
| 3 | AI-293d version handshake | 1.5 to 3 agent-days | none | After AI-253a and AI-246 |
| 3 (parallel) | AI-293e AAB pipeline and signing | 1 agent-day for manual build; 1 more for CI | none | User hands over the keystore path, not the secret |
| 4 | AI-293g failure behavior and capacity | 1.5 agent-days | none | Needs the AppId policy decision |
| 4 | AI-293h device gate | 1 day with a physical Pixel 3 | device acquisition (unknown) | Blocked until hardware exists |
| 5 | AI-293f internal then closed test | 1 agent-day plus testers | Play review for internal is short; closed-test period 14 days if the new-account rule applies (verify) | Starts the clock on production access |
| 5 (parallel) | AI-293j store art and review prep | 2 to 4 agent-days | none | Must follow the frozen candidate and both specialist gates |
| 6 | AI-293i iOS pipeline | 3 to 5 agent-days | Beta App Review for external TestFlight 1 to 2 days (verify) | Needs a Mac path chosen |
| 7 | AI-293k production submission | 0.5 agent-day | Play review days; App Review 1 to 3 days (verify) | Staged rollout |

Rough calendar if started now (inferred): Android internal build in about 1 to 2 weeks (account verification is the long pole), closed test finishing at about week 4, production Android at about week 5 to 6; iOS TestFlight about week 4 to 6, App Store about week 7 to 8. Total engineering about 15 to 25 agent-days plus art review and playtest time.

Prerequisites outside AI-293: AI-253a, AI-246 and AI-265 must reach the frozen candidate; AI-011 hardware must exist for the performance gate.

## 10. Risks

- Mixed versions during staged rollout cause refused matches: handled by AppVersion pooling plus update screen, but friends on different versions will be confused; the update screen must say so.
- A viral spike over 100 CCU blocks players: reputational risk; capacity message and a quick plan upgrade path (200 CCU is 8 USD/month, verify).
- Maphack in friendly PvP is possible and public; wording must stay honest (AI-256).
- IL2CPP stripping and Quantum reflection can break only in release builds.
- Policy numbers in this doc (Play target API, 16 KB, closed test counts, Apple privacy manifests, fees) change yearly. Re-verify at AI-293f and AI-293i.
- Real device evidence is absent: every performance and thermal claim stays unverified until a Pixel 3 exists (AI-011 Blocked).

### AI-293 / Game Architect
- Status: Done (plan only; nothing built or tested)
- Completed: Store release plan covering accounts and costs, Android and iOS pipelines, signing storage, Unity settings, Quantum/Photon production needs, store requirements, test channels, device budgets, user decisions and cards AI-293a..k.
- Decisions and files changed: Added `docs/team/ai-293-store-release-plan.md` only. No other file edited, no commit. Backlog and checkpoint left for the coordinator. No new IDs allocated. The backlog grep for AI-28x/29x returned no hits in `docs/team/backlog.md`, so I could not confirm the ID is registered there.
- Validation and results: Read checkpoint top entries and AI-256 only. No web checks were run this session, so every price, limit and policy item not taken from AI-256 is marked verify.
- Remaining work or blockers: User decisions in section 8; Pixel 3 availability for budgets; verify store policies at submission time.
- Recommended effort for next assignment: medium for AI-293a/b (decisions and policy text); high for AI-293d (handshake and authority coupling).
- Exact next action: User creates the Google Play Console account and picks the bundle id (AI-293a), while AI-293b drafts the privacy policy.
