#!/usr/bin/env node
// AI-336: 412x915 captures of the Dwarf atlas units: the ?dshow=1 lineup (Dwarf row, heroes, Delver beside Vesha / Peasant / Peon, two gathering Delvers), a Dwarf player in a normal match (?seat=dwarf,human)
// and a Delver / Vesha close crop of the lineup.
//   node unity/scripts/shot-elf-atlas.mjs http://127.0.0.1:4253/ out-dir [--dpr 2] [--only show|seat]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { dpr: { type: 'string' }, only: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
const scenes = [
  ['elf-showcase', '?art=atlas&eshow=1', 12],
  ['elf-showcase-seat', '?art=atlas&eshow=1&seat=elf,human', 12],
  ['elf-match', '?art=atlas&seat=elf,human', 30],
  ['dwarf-bshow', '?art=atlas&seat=dwarf,human&bshow=1', 14],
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
  await page.screenshot({ path: `${out}/${label}-412x915.png` });
  await browser.close();
}
