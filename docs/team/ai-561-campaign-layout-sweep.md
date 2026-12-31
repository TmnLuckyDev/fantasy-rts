# AI-561 · Campaign layout sweep

In progress. Owner Codex. Based on local codex/gathered a3b6e25f, which already contains int/batch7 and the AI-524 rounding fix.

The first .NET sweep reproduced out-of-bounds short pages, small touch targets and a landscape PLAY position change after closing practice. The Runtime patch replaces briefing float convergence with arithmetic, bounds settings repeat catch-up by its existing value limits and fits short pages with intact touch targets. The lab runs the production geometry with Unity stand-ins. Its last full run found four menu bounds failure groups and three isolated wall-clock samples above 1 ms. The menu footer fix is ready for validation.

Unity 6000.6.5f1 WebGL is pending for actual text wrapping, press ownership and overlays. No expected match hashes changed in source.

Next action. Run the Release LayoutLab sweep after the menu footer fix and confirm the failing cases clear.