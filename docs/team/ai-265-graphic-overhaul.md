# AI-265 · Unity graphic overhaul

Status: In Progress. Owner: Game Coder with art direction and review. Base: `445d533`, branch `codex/ai-265-graphic-overhaul`.

The audit uses [AI-040](ai-040-wc3-style-baseline.md) for scores and originality criteria, [AI-197](ai-197-art-review-m13.md) for ranked unit and HUD fixes, [AI-177](ai-177-landmark-polish.md) for battlefield landmarks, and [AI-182](ai-182-lobby-and-build-panel-art.md) for the established Ash & Iron framing.

## Audit checkpoint

The baseline is milestone 21, built from `e99349b` using Unity 6000.6.5f1 for WebGL. The live preview on 4220 serves the frozen build in `.tmp/playtest21-20261217/Builds/Web/`. Its served compressed WASM SHA-256 matches the frozen file, `27c27e8d5fd8db210adb1d1c894f592dd75f195bc6485b9d9fb9d40c2721d8a6`. The four files under `Build/` total 7,991,633 bytes.

The capture driver is `.tmp/ai-265/baseline.mjs`, using a new Playwright Chromium Pixel 7 touch context for each scenario. The evidence directory is ignored by Git. Landscape uses the rotated 915 × 412 CSS viewport. The milestone 21 checkpoint records its existing mobile startup pass. No presentation or gameplay files have changed.

Exact next action: finish the First Land and Ashford Classic captures, then capture the selected hero and combat before rating the baseline.
