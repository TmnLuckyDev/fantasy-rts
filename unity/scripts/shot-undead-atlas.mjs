#!/usr/bin/env node
// AI-364: 412x915 captures of the Undead atlas units and buildings: the ?ushow=1 lineup in Violet (seat 0) and, in a mirror match, Marigold (seat 1), plus a normal Undead match.
//   node unity/scripts/shot-undead-atlas.mjs http://127.0.0.1:4253/ out-dir [--dpr 2] [--only show|seat]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { dpr: { type: 'string' }, only: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
const scenes = [
  ['undead-showcase-units', '?art=atlas&ushow=1&seat=undead,human', 12],
  ['undead-showcase-buildings-violet', '?art=atlas&ushow=b&seat=undead,human', 12],
  ['undead-showcase-buildings-mirror', '?art=atlas&ushow=b&seat=undead,undead', 12],
  ['undead-match', '?art=atlas&seat=undead,human', 30],
].filter(s => !values.only || s[0].includes(values.only));
for (const [label, query, wait] of scenes) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: Number(values.dpr ?? 2), hasTouch: true, isMobile: true });
  const page = await context.newPage();
  page.on('console', m => { if (/AI302B_ATLAS_LOADED|AI302C|warn|error/i.test(m.text())) console.log(label, m.text().slice(0, 160)); });
  await page.goto(`${base}${query}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(4000);
  await page.mouse.click(...geo(412, 915).noSave.play);
  await page.waitForTimeout(wait * 1000);
  if (/show/.test(label)) { for (let i = 0; i < (label.includes('buildings') ? 2 : 1); i++) { await page.mouse.click(156, 709); await page.waitForTimeout(1500); } await page.waitForTimeout(2000); }
  await page.screenshot({ path: `${out}/${label}-412x915.png` });
  await browser.close();
}
