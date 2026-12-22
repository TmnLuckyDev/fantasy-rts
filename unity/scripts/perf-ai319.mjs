#!/usr/bin/env node
// AI-319: rAF frame rate of the d20 scene (20 v 20 units) with and without the occlusion silhouettes (?occl=0), software GL, so only the ratio means anything.
//   node unity/scripts/perf-ai319.mjs http://127.0.0.1:4259/
import { chromium } from 'playwright';
import { geo } from './menu-geometry.mjs';
const base = process.argv[2];
for (const q of ['?art=atlas&d20=1&occl=0', '?art=atlas&d20=1', '?art=atlas&d20=1&occl=0', '?art=atlas&d20=1']) {
  const b = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const p = await (await b.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 1, hasTouch: true, isMobile: true })).newPage();
  await p.goto(base + q); await p.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await p.waitForTimeout(4000); await p.mouse.click(...geo(412, 915).noSave.play); await p.waitForTimeout(12000);
  const frames = await p.evaluate(() => new Promise(r => { let n = 0; const t0 = performance.now(); const f = () => { n++; if (performance.now() - t0 < 10000) requestAnimationFrame(f); else r(n); }; requestAnimationFrame(f); }));
  console.log(q, 'frames in 10 s:', frames, 'avg ms:', (10000 / frames).toFixed(1));
  await b.close();
}
