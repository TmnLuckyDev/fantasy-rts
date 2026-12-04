# AI-015: Monetization hypotheses and low-cost validation

**Status:** Internal decision support, 2026-12-01. No price, business model, purchase flow, platform eligibility or release plan is approved. No store listing, payment integration, purchase or publication was performed.

## Decision first

**Recommended hypothesis:** a free, substantial demo followed by one **$6.99 USD-equivalent** full-game unlock. The demo must be honestly described, self-contained enough to judge the touch RTS loop, and free of ads or competitive disadvantage. The unlock should grant the complete core game available at launch—not power, faster resources, visibility, queue priority or better matchmaking.

Why test it first: Ash & Iron is an unfamiliar premium-leaning mobile RTS whose control quality and full gather-to-HQ loop are central to value. A playable demo lets a player assess that value before paying and creates a measurable first-match-to-price-interest funnel. This is a hypothesis, not a forecast; implementation complexity, unlock conversion and refund behavior remain unknown.

**Reserve hypothesis:** a **$5.99 USD-equivalent premium base game**. It is simpler to explain and implement and avoids designing a demo boundary, but asks players to buy before personally validating an unfamiliar touch RTS. Reserve it if research shows strong intent at first impression, demo completers feel the free portion is sufficient, or unlock implementation meaningfully threatens save integrity or schedule.

**Do not lead with optional packs.** A self-contained base game may later offer an optional supporter/cosmetic pack or paid solo campaign, provided every cosmetic preserves silhouettes and team readability and solo content does not alter competitive power. Test a **$3.99 supporter/cosmetic** concept and a **$4.99 solo campaign** concept only after the base offer has demand evidence and the content actually exists. Neither is recurring revenue, launch scope or a roadmap promise.

All prices above are research anchors. Local tiers, tax-inclusive display, exchange rates and platform configuration can change the customer price and developer proceeds.

## Model comparison

| Model | Offer to test | Advantages | Main risk / measurement | Current decision |
| --- | --- | --- | --- | --- |
| Demo + full unlock | First playable segment free; one $6.99 unlock for the complete core game | Proves touch controls before payment; supports a clean conversion funnel; no ad dependency | Demo may satisfy demand without conversion; requires durable entitlement/save behavior. Measure first-match completion, price-page clicks and stated reasons | **Recommended hypothesis** |
| Premium entry | Complete base game at $5.99 once | Clearest promise; lower entitlement/design complexity; each install is paid | High friction before players trust a new mobile RTS. Measure purchase intent after truthful footage and after hands-on play | **Reserve** |
| Base game + optional support/cosmetics/solo content | Standalone base game; later $3.99 supporter/cosmetic or $4.99 solo campaign | Lets satisfied players buy more without pay-to-win; solo content can fund authored breadth | Small audience may not support asset/content cost; cosmetics can damage battlefield readability; can feel like withheld content | **Later test only** |

No model may sell combat strength, resource speed, information, wait reduction, matchmaking treatment or competitive outcomes. No ad breaks or ads as access requirements.

## Unit contribution scenarios

### Formula and boundaries

For one $6.99 unlock:

`unit contribution = price × (1 − indirect-tax deduction) × (1 − refund/chargeback rate) × (1 − platform fee) − variable operating cost − CAC per purchaser`

“Tax” here means consumer VAT/GST/sales-tax amounts deducted from the displayed customer price by the marketplace where applicable. Apple defines proceeds as customer price minus applicable taxes and commission; Google documents tax-inclusive markets and cases where it deducts/remits tax. **Corporate income tax, payroll, withholding, foreign-exchange effects and recoverable input VAT are excluded** because the seller entity and country are not confirmed; obtain accounting advice before a financial commitment.

Platform fee is scenario-based. Google’s official schedule accessed 2026-12-01 shows, for affected regions and new installs, 10% on the first $1M of annual earnings plus a 5% billing fee; program and install status can produce other rates, while remaining markets retain a 15% tier for enrolled developers and 30% above the threshold. Apple states 30% normally or 15% when enrolled and eligible for its Small Business Program. Actual contracts, enrollment, storefront mix and Play Console/App Store Connect reports must replace the range before launch.

| Scenario | Indirect-tax deduction | Platform fee | Refunds / chargebacks | Variable ops per purchaser | CAC per purchaser | Contribution per $6.99 buyer | $50,000 fixed-cost break-even |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Weak | 25% | 30% | 10% | $0.50 | $6.00 | **−$3.20** | None; each acquired purchase loses money |
| Base | 20% | 20% | 5% | $0.25 | $2.00 | **$2.00** | **25,002 buyers** |
| Strong | 0% | 15% | 2% | $0.10 | $0.00 | **$5.72** | **8,738 buyers** |

Calculations use full precision before rounding. The strong case means a storefront mix where consumer tax is added outside the modeled list price or does not reduce this normalized price; it does **not** mean tax disappears. Refund, operating-cost and CAC rates are planning hypotheses with no Ash & Iron history. “CAC per purchaser” is acquisition spend divided by attributed purchasers, not cost per install. Organic acquisition is not free overall; staff/community labor belongs in fixed cost if measured.

Break-even is `recoverable fixed cost ÷ positive unit contribution`, rounded up. The $50,000 fixed-cost example is illustrative, not an Ash & Iron budget. With zero or negative unit contribution, sales volume cannot recover fixed cost under that scenario. For any approved budget, substitute its total attributable development, art, QA, localization, compliance, store, support and launch costs.

### Comparable offer economics

The table below applies the same tax, fee and refund scenarios to every offer. Unlock and premium entry retain the illustrative **$50,000** attributable base-game budget. Optional products are incremental: the supporter/cosmetic concept uses a **$10,000** art, implementation, QA and support budget; the solo campaign uses a **$30,000** design, content, art, implementation, localization, QA and support budget. These are planning assumptions, not approved Ash & Iron budgets.

For unlock and premium entry, weak/base/strong variable ops are $0.50/$0.25/$0.10 and purchaser CAC is $6.00/$2.00/$0.00. Optional offers assume marketing to existing owners rather than acquiring a new base-game buyer. Supporter-pack incremental ops plus attributable promotion are $0.25 + $1.00 / $0.15 + $0.35 / $0.10 + $0.00; campaign values are $0.50 + $1.50 / $0.30 + $0.50 / $0.15 + $0.00. Attach-rate hypotheses are 3%/10%/20% for the supporter pack and 2%/8%/15% for the campaign. “Owners needed” divides required add-on buyers by attach rate and does not count the contribution from their base-game purchase.

| Offer and price | Weak contribution; break-even | Base contribution; break-even | Strong contribution; break-even |
| --- | ---: | ---: | ---: |
| Demo + $6.99 unlock; $50k base budget | **-$3.20**; none | **$2.00**; 25,002 buyers | **$5.72**; 8,738 buyers |
| $5.99 premium entry; $50k base budget | **-$3.67**; none | **$1.39**; 35,922 buyers | **$4.89**; 10,226 buyers |
| $3.99 supporter/cosmetic; $10k incremental budget | **$0.64**; 15,742 buyers / 524,734 owners at 3% attach | **$1.93**; 5,193 buyers / 51,930 owners at 10% | **$3.22**; 3,103 buyers / 15,515 owners at 20% |
| $4.99 solo campaign; $30k incremental budget | **$0.36**; 83,852 buyers / 4,192,600 owners at 2% attach | **$2.23**; 13,430 buyers / 167,875 owners at 8% | **$4.01**; 7,488 buyers / 49,920 owners at 15% |

The optional-content rows demonstrate why they remain later tests: even positive transaction contribution can require an implausibly large owner base when incremental content cost and attach rate are included. Do not combine add-on receipts with the base model until an observed owner cohort supports the attach assumption. Recalculate from an approved scope budget before any production decision.

## Cheapest truthful willingness-to-pay test

### Internal pitch and test artifact

Use this 20-second internal pitch: **“Ash & Iron is a touch-first fantasy RTS: gather, build, recruit, explore and defeat the enemy headquarters in a complete solo match. We are testing a substantial free demo with one $6.99 full-game unlock; no ads, subscriptions or paid competitive advantages. This is pricing research, not an offer for sale.”** Replace “complete” or the price if the tested build or cell cannot support it.

Build one private, non-indexed research page or local prototype with randomized price cells: **$4.99, $6.99 and $9.99 full unlock**. Every cell gets identical factual copy and actual captured footage from the updated art-matched build. The primary button says **“I’d consider this price”**, not “Buy,” and opens a disclosure: “Pricing research only—nothing is for sale and no payment will be taken.” Record consent before analytics; collect no payment details.

Use the same participant pool and acquisition source across cells. Do not use fake scarcity, discounts, countdowns, fabricated ratings, store badges, platform logos or “coming soon.” Do not infer demand from clicks bought from unrelated audiences.

### Minimum sequence

1. Recruit 15–30 target-fit participants cheaply from existing opt-in contacts or moderated community/research channels. Record source; do not purchase ads in this assignment.
2. Show one 30-second continuous, labeled capture from one identified art-matched build: gather and deliver, place a building, recruit, explore, issue a combat order, and show the headquarters result. Then allow one complete first match where a playable build is available.
3. Randomly show one price cell. Capture page view, CTA click, confidence (definitely/probably/unsure/probably not/definitely not), prior RTS/mobile purchase behavior and reason.
4. Conduct a five-minute interview immediately after the first match: “What did you think you were buying?”, “What makes that price feel worth or not worth it?”, “Which part would you miss if it were absent?”, and “Would you prefer a free demo plus unlock or paying once before download, and why?” Ask the price question before discussing alternatives.
5. Report raw counts and participant/source notes, not a conversion forecast. With this small convenience sample, use the result to reject confusing offers and choose the next test—not to estimate market size.

**Decision rule for the next round:** advance a price only if at least 60% of match completers in its cell select definitely/probably, at least half correctly describe a one-time full-game purchase, and no repeated concern suggests pay-to-win, withheld core content or misleading scope. This threshold is a precommitted research gate, not evidence that the game will sell. If fewer than five match completers see a cell, make no price decision.

Report completed sessions per cell and allow for participant drop-off. Three positive responses out of five can justify a follow-up test. Use a larger sample before choosing a launch price. [Independent review](ai-017-independent-round-review.md)

The demo model additionally needs two funnel measures: first-match completion and disclosed-price CTA clicks among completers. A click is intent, not a purchase. Premium intent should be tested from footage before play and again after play to quantify the trust gap.

## Exact claims, footage and screenshot requirements

Use original Ash & Iron branding and assets only. Warcraft III may guide internal readability discussions but must not appear in public-facing test creative, copy, UI, characters, maps, icons, audio or comparative claims.

Before a frame enters the WTP page, retain:

- Build ID/commit, Unity editor version, capture device/emulator and date.
- One continuous source recording that reproduces every excerpt; label editor/emulator footage and never present it as physical-device evidence.
- Actual portrait gameplay showing worker selection and delivery, building placement, recruitment, exploration/fog, a move or attack order, Human/Orc recognition and the headquarters result. Only show steps implemented in that build.
- Legible current HUD, team colors plus non-color faction cues, selection state and command feedback at the normal gameplay camera. No cinematic angle or painted-over feedback unavailable to players.
- A disclosure next to incomplete visuals: “Development build; visuals and content may change.” Placeholder art cannot support a final-art claim.
- Written verification against AI-007’s claim-evidence gate. Do not claim Android availability, offline completion, save/resume, Pixel 3 performance, match duration, multiplayer, iOS, final art or store release until its exact evidence exists.
- An offer panel that states exactly what is hypothetical: price, demo boundary, full-unlock contents, supporter cosmetics or solo-campaign scope. Never depict unbuilt optional content as included.

The private page needs exactly these four current-build images; each must show the normal portrait camera and visible HUD, without mockups or paint-over:

| Asset | Frame requirement | Claim it may support after verification |
| --- | --- | --- |
| Opening battlefield | Human HQ, worker, terrain and Orc-readable threat at comparable gameplay zoom to the Phaser reference | “Touch-first fantasy RTS” and art-match discussion only |
| Economy/build | Selected worker delivering resources or a valid building-placement state with command feedback | “Gather and build” |
| Recruit/command | Legible recruited unit, selection state, destination/attack feedback and non-color faction cues | “Recruit and command” |
| Match result | Actual enemy-HQ destruction and in-build victory result | “Defeat the enemy headquarters in a complete solo match” only after the whole match is reproducibly completed |

Required adjacent copy is limited to: **“Gather, build, recruit, explore and command in a solo fantasy RTS match”** when every verb is verified in the identified build; **“One-time full-game unlock—hypothetical price for research”** for the offer; and **“No ads or paid competitive advantages”** as the intended model, not a released-product fact. The page must also say **“Development build; visuals, content and pricing may change.”** Do not use “premium,” “complete game,” “full campaign,” “mobile optimized,” “runs on Pixel 3,” “available on Android/iOS,” “multiplayer,” a match-duration claim, ratings, awards or release timing until the corresponding evidence exists.

## Sources and uncertainty

Official sources accessed **2026-12-01**:

- [Google Play service fees](https://support.google.com/googleplay/android-developer/answer/112622?hl=en-en): current fee table, eligibility distinctions, 2026 regional rollout, billing fee and remaining-market tiers. The applicable rate depends on storefront, first install/update date, program participation, annual earnings and billing path.
- [Google Play tax rates and VAT](https://support.google.com/googleplay/android-developer/answer/138000?hl=en): tax-inclusive countries and examples where Google deducts and remits GST/VAT. Treatment varies by developer and customer location.
- [Apple Developer membership details](https://developer.apple.com/programs/whats-included): $99 annual membership and 30% digital-goods commission, or 15% for listed programs.
- [Apple App Store Small Business Program](https://developer.apple.com/app-store/small-business-program/): 15% on paid apps and in-app purchases for approved, eligible developers; $1M proceeds qualification and loss/requalification rules.
- [Apple view payments and proceeds](https://developer.apple.com/help/app-store-connect/getting-paid/view-payments-and-proceeds/): proceeds are customer price minus applicable taxes and Apple commission; reports expose taxes and adjustments by country/region.

These sources do not establish Ash & Iron’s enrollment, fee, tax position, refund rate, CAC, price elasticity or operating cost. Google’s fee transition makes any single global rate especially unsafe. Before financial approval, export the actual storefront terms and expected territory mix, obtain tax/accounting review, and replace every scenario input with evidence or an explicitly approved reserve.

## Checkpoint

- **Assignment:** AI-015 / Game Marketing.
- **Status:** Draft complete; internal hypothesis only.
- **Completed:** Compared three permitted model families; retained demo plus $6.99 full unlock with $5.99 premium reserve; modeled comparable weak/base/strong contribution and break-even for base and optional offers with explicit incremental budgets and attach rates; specified a short internal pitch/test and exact current-build claim/screenshot requirements.
- **Files and decisions:** Created `docs/team/ai-015-monetization-hypotheses.md` only. No game, store, payment or campaign files changed.
- **Validation and results:** Recalculated all contribution and rounded-up break-even values from the stated formula; AI-017 independently verified the original unlock math and primary Apple/Google sources. No sales history, participant research, store-console contract, tax advice, purchase, ad spend or publication exists.
- **Remaining work / blockers:** First playable mobile proof, art-matched capture and participant results are pending. Confirm seller entity/territories, platform-program eligibility, actual contracts, approved budgets and support design. Every price, attach, conversion, refund, CAC and cost value remains a hypothesis.
- **Exact next action:** After an art-matched build completes one verified match, capture the four required portrait frames and 30-second continuous sequence from that build, then prepare the private randomized test for approval before recruiting participants.
