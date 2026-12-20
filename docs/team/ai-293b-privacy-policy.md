# AI-293b: Privacy policy and store data-safety drafts (Ash & Iron v1)

Role: Game Marketing. Date: 2026-12-20. DRAFT ONLY. Not published, not legal advice. Inputs: `ai-293-store-release-plan.md` (sections 1, 4, 5, 8, 9b) and `ai-256-pvp-information-policy.md` (D-256-01).

Legend: **[PLACEHOLDER]** = user fills in; never filled by an agent. **verify** = I could not confirm it from repo docs or an official page. Recommend a lawyer or a privacy-template service review before hosting.

## v1 facts this draft assumes (from the assignment and AI-293)

- Free. No accounts, no in-app purchases, no ads, no chat, no ranked.
- Opponent search is by room code only (friend matches), relayed through Photon (Exit Games) Quantum servers, EU region.
- Photon sees IP addresses and gameplay inputs. Photon also assigns a connection/user id (AI-293 section 4: "an IP address and a user id"; verify exact fields).
- Save data is stored locally on the device.
- No analytics or crash SDK yet (AI-293 decision 9 still open; Section C marks the placeholder).
- Planned Android manifest permissions: INTERNET and ACCESS_NETWORK_STATE only (AI-293 section 9b). No location, storage, camera, microphone, contacts, advertising id.
- Not child-directed; target age 13+ or 16+ is still a user decision (AI-293 decision 7).
- Open: whether a player display name exists in v1 (assumed NO below; if yes, the policy and forms change; verify with the build).

---

# PART 1. Privacy policy (ready-to-host text)

Everything between the horizontal rules below is the page text. Convert to HTML for the Render static site (a separate small change, not made here).

---

# Ash & Iron Privacy Policy

**Effective date:** [EFFECTIVE DATE]
**Last updated:** [EFFECTIVE DATE]

This policy explains what information the game Ash & Iron (the "game") handles, why, and what choices you have. It is written to be short and plain. If anything is unclear, write to us at [CONTACT EMAIL].

## 1. Who is responsible

The controller of your information is [DEVELOPER NAME], [DEVELOPER ADDRESS OR COUNTRY], contact: [CONTACT EMAIL]. [If required where you are based, add: representative or data protection contact: PLACEHOLDER.]

## 2. The short version

- You do not need an account. We do not ask for your name, email, phone number or location.
- The game has no ads, no purchases, and no chat in this version.
- If you play an online friend match, your connection goes through servers run by our service provider, Photon (Exit Games). They see your IP address and your game inputs while the match runs.
- Your saved progress and settings stay on your device.
- We do not sell your information and we do not use it for advertising or tracking.

## 3. What information is handled

**a) Online friend matches (room codes).** When you create or join a room, your device connects to Photon Quantum servers in the EU region. To make the match work, this service receives and processes:
- your IP address and technical connection data (such as a connection or user identifier assigned by the service, timing and region);
- the room code you create or enter;
- your game inputs (the orders you give during the match, for example moving or building), which are shared with your opponent so both devices run the same match;
- the game version, so only compatible versions play together.

We do not receive a copy of this data in a database of our own. The data is processed by Photon to run the match. [VERIFY: whether Photon dashboards give us any personal data (for example IP addresses in logs) and for how long Photon keeps connection logs; link Photon's own privacy policy and data-processing terms here: PLACEHOLDER URL.]

**b) Data stored on your device.** The game saves progress, settings and similar information in local storage on your device. We cannot see it. Deleting the app or its data removes it.

**c) Store and platform data.** Google Play and the Apple App Store handle your download, payments (none in this game), and their own statistics and crash reports under their own privacy policies. We may see aggregated, anonymous figures from them, such as installs and crash counts.

**d) Contacting us.** If you email us, we receive your email address and your message, and we use them only to reply and to improve the game.

**e) Not collected.** We do not collect your precise or approximate location, contacts, photos, files, microphone or camera data, advertising identifier, or payment information. The game requests only network access.

## 4. [PLACEHOLDER SECTION: crash reports and analytics]

> Delete this section while the game has no crash or analytics SDK. If one is added (AI-293 decision 9, for example Firebase Crashlytics, Unity Cloud Diagnostics or Sentry), you must update this policy and both store forms BEFORE release, and name here: the provider, the data (for example device model, OS version, app version, crash stack trace, an install identifier, IP address), the purpose (fixing crashes), the retention period, and the provider's privacy link. [DEVELOPER TO COMPLETE]

## 5. Why we use the information, and our legal basis (EU and UK)

| Purpose | Legal basis (GDPR Article 6) |
|---|---|
| Connect you to a friend match and run it (IP address, inputs, room code) | Performance of the service you ask for (Art. 6(1)(b)); where that does not apply, our legitimate interest in providing a working game (Art. 6(1)(f)) |
| Keep the network service secure and working, prevent abuse | Legitimate interests (Art. 6(1)(f)) |
| Answer your email and support requests | Legitimate interests (Art. 6(1)(f)), or steps you requested (Art. 6(1)(b)) |
| [Crash reporting, if added] | [PLACEHOLDER: legitimate interests, or consent if the SDK needs it] |

We do not use your information for advertising, profiling, or automated decisions that affect you. [Lawyer to confirm the bases.]

## 6. Who receives information

- **Photon / Exit Games GmbH** (online play service, EU region): processes connection and match data on our behalf. [VERIFY company name, address and role as processor; PLACEHOLDER link to Photon's privacy policy.]
- **Your opponent:** receives your in-match inputs and the room code you shared with them. They do not receive your IP address from us. [VERIFY: Quantum is relayed through servers, not peer to peer; confirm opponents cannot see each other's IP.]
- **Hosting provider for this page and website:** [PLACEHOLDER, for example Render] may log visits to this page (IP address, time) under its own policy.
- **Google or Apple**, for app distribution, under their own policies.
- Authorities, only if the law requires it.

We do not sell personal information and do not share it for advertising.

## 7. International transfers

We choose the EU region for online play. Photon, our own contact, and the store companies may process data in other countries. Where data leaves the EU or UK, we rely on the safeguards the provider offers, such as standard contractual clauses. [VERIFY with Photon's data-processing terms.]

## 8. How long we keep information

- **Match and connection data at Photon:** kept only as long as needed to run the match and for short-lived technical logs. [VERIFY Photon's retention period and state it as a number of days: PLACEHOLDER.]
- **Room codes and match inputs:** not stored by us after the match ends. [VERIFY. Note: AI-256 Stage 1 plans a local command log and a report button that would upload a match log; if that ships, add a section describing report data and its retention BEFORE release.]
- **Local save data:** stays on your device until you delete the app or its data.
- **Emails to us:** [PLACEHOLDER, for example up to 12 months after the conversation ends].

## 9. Your rights

If GDPR or UK GDPR applies to you, you may ask us for access to, correction of, deletion of, or a copy of your information, and you may object to or ask us to restrict how we use it. You can also complain to your local data protection authority. Because we have no accounts and do not keep a profile of you, we usually cannot identify you from an IP address alone; to use these rights, write to [CONTACT EMAIL] and tell us roughly when you played so we can check. We will reply within one month. Some of your data sits with Photon; we will pass your request on or point you to them.

Residents of some US states (for example California) have similar rights to know, delete and correct, and to opt out of sale or sharing. We do not sell or share personal information as those laws define them. [Lawyer to confirm.]

## 10. Children

Ash & Iron is not directed to children and is intended for people aged [13 / 16: PLACEHOLDER, match the store age rating decision] and over. We do not knowingly collect personal information from younger children. If you believe a child has used online play, contact [CONTACT EMAIL] and we will help with the deletion request through the service provider. [Check local age of digital consent: 13 to 16 in the EU depending on country.]

## 11. Security

Online match traffic is sent over the Photon service. [VERIFY and state whether the connection is encrypted in transit: do not claim it until confirmed.] No online service is perfectly secure, and in a friend match, game state is shared between the two devices to run the match, so modified clients can see information the game normally hides. See the game's friendly-match rules.

## 12. Changes

We will post changes on this page with a new effective date. If we add accounts, purchases, ads, chat, analytics or crash reporting, we will update this policy before that version is released.

## 13. Contact

[DEVELOPER NAME]
[CONTACT EMAIL]
[POSTAL ADDRESS OR COUNTRY, if required]

---

## Policy review notes (not part of the hosted page)

- Controller identity: personal accounts may require showing a real name or address on the policy and store listing (Apple and Google trader/DSA rules for EU distribution: verify). User decision AI-293 #2.
- The policy must not claim "fair play", "secure" or "ranked" features (AI-256, AI-293). Section 11 deliberately tells the truth about maphack in lockstep.
- Keep the text identical in claims to Parts 2 and 3. Re-check at every release that adds a feature.
- Account deletion: not applicable while there are no accounts. If a Photon user id is stable per install, there is still nothing for us to delete in our own systems (verify).
- Game name caveat: trademark check on "Ash & Iron" is user decision AI-293 #4.

---

# PART 2. Google Play Data safety form: draft answers

Form basis: Google Play Console > App content > Data safety. Exact wording of questions changes; verify against the live form. Principle (verify): data that leaves the device is "collected" even if processed by a service provider; "shared" excludes transfers to a service provider that processes it on your behalf only. Ephemeral-processing exemption (data processed in memory and not stored) may cover game inputs, but do not rely on it without verification.

| Question | Draft answer | Status |
|---|---|---|
| Does the app collect or share any of the required user data types? | Yes (online play sends IP and match data off the device) | verify: conservative answer. If Google accepts the ephemeral exemption, answer might be No, but Photon keeps connection logs. |
| Is all collected data encrypted in transit? | Leave undecided until confirmed | verify: confirm Quantum/Photon transport uses encrypted transport (DTLS or WSS) in the actual build before answering Yes. |
| Do you provide a way to request data deletion? | Yes, by email to [CONTACT EMAIL], no accounts to delete | verify: the form asks for a deletion URL only if there are accounts; confirm the flow for no-account apps. |
| Is data shared with third parties? | No (Photon acts as service provider/processor) | verify: depends on Photon's data processing terms. |
| Does the app contain ads? | No | Fact (AI-293 and product rule) |
| Account creation | No accounts; app access: no login needed | Fact |
| Data used for tracking/advertising | No | Fact |
| Target audience | 13+ or 16+; not designed for children; no Families Policy | user decision #7 |

Data types, per category (collected = yes only where listed):

| Google data type | Collected? | Purpose | Optional? | Notes |
|---|---|---|---|---|
| Location (approximate or precise) | No | | | The IP address is not location data for this form; do not claim location. verify: Google says IP-derived location counts only if you use it. We pick the Photon region, not by location. |
| Personal info (name, email, user ids, address, phone) | No | | | Support email is optional and outside the app. If a display name is added later: change to Yes. |
| Financial info | No | | | No IAP in v1 |
| Health and fitness, messages, photos, audio, files, calendar, contacts | No | | | No chat in v1 |
| Web browsing, search | No | | | |
| App info and performance (crash logs, diagnostics, other performance data) | No for now; Yes if a crash SDK is added | App functionality, Analytics | | Placeholder: update before release if decision #9 adds crash reporting |
| Device or other IDs | Yes (Photon connection/user id), verify | App functionality | No (required for online play; online play itself is optional) | verify: whether Photon's id counts as a device id. The game does not read the advertising ID. |
| App activity (in-app actions, other actions) | Yes: game inputs transmitted to Photon and the opponent, verify | App functionality | Required for online play | verify: whether to choose "In-app actions" or "Other user-generated content". Not stored by us (verify Photon retention). |
| Network information: IP address | Not a listed category on every form revision | App functionality | | verify: current form has no explicit IP type; Google guidance puts IP under "Device or other IDs" in some help text. Check the live form and the Play data safety help page. |

Linked to user identity? No accounts, so not linked to a name or account; verify how the form treats a Photon id.

---

# PART 3. Apple App Privacy labels: draft answers

Form basis: App Store Connect > App Privacy. Question wording and category names change; verify against the live form.

| Question | Draft answer | Status |
|---|---|---|
| Do you or your third-party partners collect data from this app? | Yes (online play service receives IP address and match data) | verify; conservative. Apple counts third-party SDK collection. |
| Data used to track you (ATT)? | No. No tracking, no ads, no data broker sharing. App Tracking Transparency prompt not needed. | Fact (no ads, no cross-app ids); verify nothing in Unity or Photon libraries tracks. |
| Contact info, health, financial, location, sensitive info, contacts, user content, search/browsing history, purchases | Not collected | Fact for v1; user content: none (no chat, no uploads) |
| Identifiers | Possibly "Device ID" if the Photon user id counts | verify. Probable answer: Yes, Device ID, not linked to identity, used for App Functionality, not for tracking. |
| Usage data: Product Interaction | Possibly Yes (game inputs sent to the service) | verify; if answered Yes: App Functionality, not linked to identity, not used for tracking. |
| Diagnostics: Crash Data / Performance Data | No now; Yes if a crash SDK is added (Apple crash reports collected by Apple itself are not yours) | placeholder, tied to decision #9 |
| Other data types | No | |
| Is collected data linked to the user's identity? | No (no accounts) | verify with how Photon user id is treated |
| Privacy policy URL | [PRIVACY POLICY URL] | placeholder |
| Account deletion in-app | Not applicable: no accounts | Fact (verify) |
| Age rating | Questionnaire: fantasy violence; no gambling; no user-generated content; no chat | verify against the current questionnaire |

Also for Apple (not labels but linked): `PrivacyInfo.xcprivacy` manifests from Unity and Photon SDKs and "required reason API" declarations (verify they ship; AI-293 section 5); export compliance `ITSAppUsesNonExemptEncryption` (verify).

---

# Open questions for the user

1. Legal name, address or country, and email shown on the policy: personal or organization (AI-293 decision #2 and #10). Does your store account require a public address (EU trader rules)?
2. Target age: 13+ or 16+? (policy section 10).
3. Crash reporting: none, or Crashlytics / Unity Diagnostics? This changes policy section 4 and both forms (decision #9).
4. Is there any player name or text field in v1? Assumed no.
5. Will AI-256 Stage 1 (report button that uploads a match log) ship in v1? If yes, it adds a data category, a storage location and a retention rule (AI-256 decision #3).
6. Someone must confirm, from Photon's own documents or support (no account login was used here): the exact fields Photon processes, IP log retention, encryption in transit, whether opponents can see each other's IP, and its processor and transfer terms (DPA). Link them in sections 3, 6, 7, 8, 11.
7. Where to host the page (Render static site, separate small change) and its final URL.
8. Whether a lawyer or template service reviews this before submission.

### AI-293b / Game Marketing
- Status: Draft done, unpublished; waiting on user decisions and Photon fact checks.
- Draft: `c:\projects\Ash and Iron\docs\team\ai-293b-privacy-policy.md`
- Claims needing evidence: encrypted in transit → confirm Quantum transport in the release build; no IP exposure to opponent → Photon docs or two-device test; Photon retention and DPA/transfer basis → Photon privacy/GDPR documents; no analytics/crash SDK → final package and manifest review at release (Android permissions only INTERNET and ACCESS_NETWORK_STATE); no player name field → check the build; form category choices (IP, Device ID, App activity) → live Google and Apple forms; local-only saves → confirm no cloud sync in the build.
- Exact next action: user answers open questions 1 to 5 and 8; then verify Photon facts (question 6), fill placeholders, and re-check the form answers on the live Play Console and App Store Connect before hosting.
