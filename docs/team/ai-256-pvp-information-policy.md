# AI-256: PvP information policy spike (Quantum 3)

Role: Game Architect. Date: 2026-12-18. Docs only, no code, no account login, `C:\projects\_sdk\` not opened. Depends on AI-253 in the AI-230 card table, but this spike is done early as a decision input.

## Recommendation

1. **Ship friendly and casual PvP only (option a)**, with plain policy text, for v1 and the 100 CCU launch plan. No ranking, no prizes, no ladder.
2. **Do not spend on fog filtering.** Full fog filtering is incompatible with deterministic lockstep/rollback: every client must hold the full frame. Photon's own page says fog-of-war-like secrets in client-controlled state "are easily hackable" (verified, source 1).
3. **Cheap hardening that ships with v1:** sim-side command validation on all clients (already in AI-236/AI-222 rule 2), a command-log recorder (AI-246), a report button that stores the log, and optional command-rate limits and delayed-effect rules for a few sensitive commands (option c, small).
4. **Ranked is a separate later gate.** It needs post-match replay audit (option b/e) on hosting we control, plus a Gaming Circle seat and a plan decision. It cannot be made maphack-proof on Public Cloud; ranked would be "audited and reportable", not "secure". Real prevention (server-side sim or server-authoritative view) is Enterprise Cloud only and priced on request.
5. **Run one measured follow-up (AI-256b, below) only if the user wants ranked.** Until then record the decision and move on.

## 1. What the sources say

Verified (fetched 2026-12-18):

- **S1 Cheat protection**, https://doc.photonengine.com/quantum/current/manual/cheat-protection
  - Quantum gives every client the data needed to run the simulation, so secrets are hard to protect; "client-controlled secrets used in a card game and Fog Of War-like features are easily hackable".
  - Determinism means only input is exchanged, so a modified client generally cannot change another player's simulation.
  - Server-side simulation is the strongest option but "often not practical or cost-effective"; a Custom Quantum Server runs the sim on Photon Enterprise servers.
  - Checksum detection is **not recommended for live cheat detection**: expensive, and it stops the sim for all clients at once.
  - Replays: "the session can be resimulated using the captured input stream" in a non-Unity runner, as a verification step. A Game Result Webhook lets the result be checked when the room closes.
  - Advice: add protections incrementally; going live without a custom server can succeed; 100% cheat-proof is "utopian".
- **S2 Quantum intro**, https://doc.photonengine.com/quantum/current/getting-started/quantum-intro
  - Clients exchange only input. Photon runs an authoritative, game-agnostic server component (clock sync, input latency management) that "can be extended" to customer-hosted back ends, including an authoritative "referee" simulation. The page does not describe how. A Server Plugin SDK page is linked but I could not fetch it (a guessed URL returned 404).
- **S3 Pricing**, https://ai.photonengine.com/pricing.md (redirect from the public pricing page; page dated 2026-12-07)
  - Quantum uses the Fusion and Quantum column. Public Cloud: 20 CCU free (dev only), **100 CCU free (launch, one app per account, games only, 0.3 TB/month)**, 200 CCU $8/mo, 500 $125, 1,000 $250, 2,000 $500. Extra traffic $0.05/GB EU/US.
  - Premium Cloud: $0.50 per monthly peak CCU, minimum $1,000/month.
  - **Enterprise Cloud** (2,000 CCU minimum, price on request): dedicated clusters and "server-authoritative logic via plugins". Custom server plugins appear only here.
  - Quantum development needs a Gaming Circle developer seat: Single $125, Starter $500, Pro $1,000 per month. (Terms were never resolved, see AI-230 decision 5.)

Not verified: how to write or host a Quantum server plugin, whether any plugin or custom runner is available below Enterprise, replay file format and size, whether a self-hosted non-Unity session runner is licensed to us without a plugin, and whether the 100 CCU launch plan permits a webhook. These need Photon support or the seat's SDK docs. All latency, size and CPU figures below are **inferred** estimates.

Repo facts: AI-230 section 4 rule 5 already states "every client holds both fog grids and full state, so maphack is possible" and sets friendly-only (open decision 4). AI-215 Q-19/Q-20 limit fog to view-side filtering. AI-214 documents the alternative route where the Node server filters snapshots per player (`Match.view`), which really prevents maphack but is not the Quantum path.

## 2. Options

Scale used: effort in card-days of a Claude or Codex agent (inferred); phone impact relative to the Quantum baseline already accepted in AI-215.

| Option | Cost | Effort | Latency | Anti-cheat strength | Phone impact |
|---|---|---|---|---|---|
| **a. Friendly-only + policy text** | $0 beyond the 100 CCU free plan | 0.5 day (text in lobby, store listing, terms) | none | None technical. Maphack and bots are possible; social enforcement only (block, report). Honest and appropriate for a free playtest. | none |
| **b. Server-side replay verification (post-match)** | Hosting for a small non-Unity runner of the sim (a VPS or CI job, low tens of USD/month, inferred), plus possibly a plugin or Enterprise if we want live ingestion. Replay capture can also be done client-side and uploaded, but then clients can lie. | 5 to 10 days (inferred): headless sim runner, replay upload, determinism diff. AI-246 already builds the replayer and checksum diff. | none in play; verdict minutes after match | Detects **desync, tampered results and impossible commands** (foreign ids, resources not owned, build on unexplored cell). Does **not** detect maphack or bots: a map-hacker issues legal commands. | none (small upload) |
| **c. Delayed or rejected sensitive commands** | $0 | 2 to 4 days, in the sim | adds up to a few ticks (e.g. 2 to 6 ticks, 100 to 300 ms) to chosen orders only | Weak and narrow: rate caps (commands per tick per seat), reject orders against never-seen targets, block attack orders on enemy ids not currently or previously visible to that seat. The last rule is the useful one: it reduces blind-fire maphack use but a hacker can still see everything and macro around it. It runs in the shared sim, so it is deterministic and identical on all clients. | negligible CPU; a visible input delay on affected orders may hurt feel (needs AI-021 view) |
| **d. Fog filtering compatible with deterministic sim** | n/a | n/a | n/a | **Not compatible in general.** Lockstep/rollback requires every client to simulate the full frame, so the hidden state exists in memory and is readable (S1, S2). Options that look like filtering: (i) view-side fog only (already planned; cosmetic against a hacker); (ii) obfuscation or encryption of memory (arms race, unsupported, inferred); (iii) a server-authoritative simulation where clients receive a filtered view, which is **not lockstep**: that is the AI-214 Node-server route or a Quantum Custom Server on Enterprise where the client is a view only (inferred from S1/S2, details unverified). | (iii) would remove client sim cost, a gain on phones | 
| **e. Ranked with replay audits and reports** | Option b hosting + moderation time + Gaming Circle seat | 10 to 20 days (inferred) incl. report flow, storage, audit tooling, ban policy, ladder | verdict after match | Deters, not prevents. Catches tamper and impossible commands; maphack only via statistical or manual review (reaction to unseen units, scouting patterns). Photon itself calls 100% proof "utopian". | none |

Notes: option (c) must run inside the shared sim so desync is impossible; it belongs to a skirmish or PvP ruleset, not AI-009 fixtures (those stay stable). Quantum's own live checksum cheat detection is not recommended (S1), so do not use it as anti-cheat.

## 3. Staged policy

- **Stage 0 (v1, AI-253 ships):** friendly and casual only. Lobby text: "Friendly matches. Anything that gives you information you cannot see in game is cheating and not allowed; we cannot fully prevent it. Report abuse." No ranks, ladder, prizes, rewards that depend on wins. Purchases never touch power or visibility (product rule).
- **Stage 1 (with AI-246, small):** every PvP match writes its command log locally; sim-side rejection counters (already in AI-236) logged; a report button attaches the log to a report (storage needs a place: a user decision, see below). Optional option-(c) rate caps and "attack only ids this seat has seen".
- **Stage 2 (ranked gate, only after user approves):** headless replay verifier (option b), upload of both clients' logs and checksums, mismatch means no rating, repeated mismatch means flag. Report queue, manual review, visible ladder disclaimer ("audited, not guaranteed"). Gate: the audit runs on the AI-246 replay of at least 20 recorded matches, equals live checksums, and flags a planted tamper.
- **Stage 3 (competitive with real prevention):** decide between (i) Quantum Custom Server on Enterprise Cloud (price on request, 2,000 CCU minimum, unverified feasibility) and (ii) the AI-214 Node server-authoritative route for ranked only, with a view-only client. Both are large re-architectures of the online path and would be a new AI-230-level decision. Do not start before ranked demand is evidenced by playtest data.

## 4. User decisions needed

| # | Decision | Recommendation | Cost |
|---|---|---|---|
| 1 | Accept friendly-only for v1 and approve the policy text (Stage 0) | Yes | $0 |
| 2 | Is ranked in scope in the next 6 months? | No, revisit after an external playtest | n/a |
| 3 | Where to store reports and logs (Stage 1) | A small cloud bucket or the existing Render service; choose later | Low, tens of USD/month at most (inferred) |
| 4 | If ranked: approve replay-audit hosting (Stage 2) | Defer; budget a small VPS or CI worker | Roughly $10 to $50/month plus the dev seat $125/month Single (S3) |
| 5 | Plan tier at launch | Stay on the 100 CCU free launch plan (one app, games only, 0.3 TB/month, cannot return to it from paid). Move to 200 CCU at $8/month only when peaks near 100 | $0, then $8/month |
| 6 | Enterprise Cloud inquiry for server-authoritative plugins | Do not ask yet; ask only after decision 2 turns yes | Price on request; 2,000 CCU minimum implies a high floor (inferred, likely well above Premium's $1,000/month minimum) |
| 7 | Gaming Circle developer seat terms | Already open (AI-230 decision 5); needed before AI-253 ships | $125/month Single |

## 5. Follow-up card (not built here)

**AI-256b (proposed, medium, only if decision 2 is yes): replay-audit prototype.** Owner: Codex lane X after AI-246. Steps: record 20 scripted two-seat matches (including AI-221/AI-222 scripts), replay them in a headless non-Unity process, compare checksums per tick, plant three tampers (forged id, edited resource, dropped command), measure replay speed, file size per minute and CPU per match. Acceptance: tamper detected from its tick in 3 of 3, honest runs equal in 20 of 20, replay at least 20x real time (target, inferred), size per 10-minute match recorded. Also record whether Photon support confirms a non-Unity runner license and plugin availability (ask by email, no login). Gate for the user: go or no-go on ranked.

A second optional measurement: option-(c) "attack only seen ids" in the shared sim, with a gameplay-feel review by game-rts-gameplay-expert (AI-021) to check it does not break normal attack-move into fog.

## 6. Risks and flags

- Business (game-marketing flag): friendly-only is a valid launch, but a ranked promise made before Stage 2 is shipped is a credibility risk. Avoid ladder language in store text.
- Build cost: Stage 0 and 1 are small. Stage 2 depends on AI-246. Stage 3 is a re-architecture.
- Authority rule: online authority stays the Node/`ws` route for a later phase per project architecture; this spike does not change that. Deterministic rules stay isolated from presentation and purchase entitlements.

## Not verified

No Unity run, no build, no SDK or account contact. Plugin details, replay format, and cost beyond the public pricing page are unverified. Time and cost figures marked inferred are estimates.

### AI-256 / Game Architect
- Status: Done
- Completed: Options a to e with cost, effort, latency, strength and phone impact; staged policy; user decisions; follow-up card AI-256b.
- Decisions and files changed: only `docs/team/ai-256-pvp-information-policy.md` (uncommitted).
- Validation and results: read AI-230 (section 4, card table, open decisions), AI-215 and AI-214 greps; fetched Photon cheat-protection, quantum-intro and pricing pages. Plugin SDK and guessed doc URLs returned 404 and are marked unverified. No code run.
- Remaining work or blockers: user decisions in section 4; plugin feasibility needs Photon support or the seat docs.
- Recommended effort for next assignment: low to medium.
- Exact next action: coordinator records decision 1 (friendly-only v1) and adds a lobby policy-text line to AI-253's scope; defer AI-256b until the user decides on ranked.

## User decision (2026-12-18): D-256-01, v1 PvP scope

- v1 ships **unranked matches only**. There is no ladder, rating or prizes; the policy text from this document applies.
- **Friend matches by room code:** a player creates a room and sends its code to a friend, who joins with the code. This is the only way to find an opponent in v1.
- **Later, not in v1:** ranked play and matchmaking (searching for an opponent). They wait for the ranked gate in this document (replay audit and the related hosting decision).
- Consequence for AI-253: the session card's first slice is create room, show and copy the code, join by code, ready and start, opponent left, result. Quick match and ranked are out of its first slice.
