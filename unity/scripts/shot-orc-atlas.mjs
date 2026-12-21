#!/usr/bin/env node
// AI-313e: 412x915 captures of the six Orc atlas units: the d20 Footman vs Grunt fight, the opening Orc raid (normal match, about t=85 s) and the ?oshow=1 dev lineup (Orc and Human rows, two gathering Peons).
//   node unity/scripts/shot-orc-atlas.mjs http://127.0.0.1:4257/ out-dir [--raid 100] [--dpr 2] [--only fight|raid|show]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { raid: { type: 'string' }, dpr: { type: 'string' }, only: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
const scenes = [
  ['fight', '?d20=1&art=atlas', false, 25],
  ['raid', '?art=atlas', true, Number(values.raid ?? 100)],
  ['showcase', '?art=atlas&oshow=1', true, 12],
  ['showcase-default', '?oshow=1', true, 12],
].filter(s => !values.only || s[0].startsWith(values.only));
for (const [label, query, menu, wait] of scenes) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: Number(values.dpr ?? 2), hasTouch: true, isMobile: true });
  const page = await context.newPage();
  page.on('console', m => { if (/AI302B_ATLAS_LOADED|AI302C|warn|error/i.test(m.text())) console.log(label, m.text().slice(0, 160)); });
  await page.goto(`${base}${query}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(4000);
  if (menu) await page.mouse.click(...geo(412, 915).noSave.play);
  await page.waitForTimeout(wait * 1000);
  await page.screenshot({ path: `${out}/${label}-412x915.png` });
  if (label === 'fight') await page.screenshot({ path: `${out}/${label}-412x915-closeup.png`, clip: { x: 112, y: 330, width: 188, height: 188 } });
  await browser.close();
}
