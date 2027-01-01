# AI-595 · No talk page with one lonely word

Codex owns the card. Implementation and stand-in checks are complete. The coordinator owns the Unity gate. Dependencies are the existing campaign HUD paginator, save offsets and campaign inventory.

The talk HUD and talk scenes share the same paginator. It keeps the greedy page count, moves words to give the last page up to a three-word minimum where they fit, and favors a nearby punctuation break when the receiving page fits. Pages use the original text so saved offsets resume at the first unread word. The cache and its invalidation triggers are unchanged. The campaign HUD fixture covers a lone word, a comma break and resume offsets across spaces.

Windows, .NET SDK 5.0.401. The stand-in applies two-line word wrap with character widths of 0.27 em for narrow glyphs, 0.82 em for wide glyphs, 0.54 em otherwise and 0.30 em for spaces. It compiled the before/after pagination methods and the fixture assertions. All 344 inventory rows passed at five usable text widths, including 135 spoken rows. The check verified the page count, every page's fit, source text and offsets while repaginating on each tap. An already oversized single word still stays whole. Below are the counts of one-word final pages on split lines.

| Text width | 14 px spoken | 18 px spoken | 14 px all | 18 px all |
| --- | ---: | ---: | ---: | ---: |
| 124 px | 36 → 0 | 32 → 0 | 47 → 0 | 50 → 0 |
| 132 px | 38 → 0 | 33 → 0 | 48 → 0 | 49 → 0 |
| 168 px | 6 → 0 | 38 → 0 | 9 → 0 | 48 → 0 |
| 220 px | 0 → 0 | 6 → 0 | 0 → 0 | 9 → 0 |
| 320 px | 0 → 0 | 0 → 0 | 0 → 0 | 0 → 0 |

Across each width and size, the 344 rows used 1,228–1,426 fit calls versus 1,255 before. Skirmish hash changes expected: none. Pagination is presentation code and the deterministic inputs are unchanged. Unity hash pins remain to be verified.

**Next action:** Run the coordinator’s Unity 6000.6.5f1 `RunOpeningEconomy` gate and verify `campaign_balanced_pages=1` and the existing skirmish hash pins. In the Unity playtest, verify that real font metrics on a narrow portrait viewport keep both surfaces within two lines and that saving mid-talk resumes at the first unread word in both text sizes.
