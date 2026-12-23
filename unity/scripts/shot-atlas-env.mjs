#!/usr/bin/env node
// AI-312d: 412x915 captures of the atlas props and the unit/building depth sort (?art=atlas&bshow=1 needs a development build: ASH_DEV_BUILD=1 when building).
//   node unity/scripts/shot-atlas-env.mjs http://127.0.0.1:4252/ out-dir [--wait 10] [--dpr 2]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' }, dpr: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
// label, query, wheel steps (positive deltaY = zoom out), pan drags
const shots = [['base', '?art=atlas&bshow=1', 0], ['wide', '?art=atlas&bshow=1', 5], ['sort-after', '?art=atlas&bshow=1', 0], ['sort-before', '?art=atlas&bshow=1&ysort=0', 0], ['classic', '?art=classic&bshow=1', 0]];
for (const [label, query, wheel] of shots) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: Number(values.dpr ?? 2), hasTouch: true, isMobile: true });
  const page = await context.newPage();
  page.on('console', m => { if (/AI312D|warn|error/i.test(m.text())) console.log(label, m.text().slice(0, 200)); });
  await page.goto(`${base}${query}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(4000);
  await page.mouse.click(...geo(412, 915).noSave.play);
  await page.waitForTimeout(Number(values.wait ?? 10) * 1000);
  for (let i = 0; i < wheel; i++) { await page.mouse.move(206, 300); await page.mouse.wheel(0, 120); await page.waitForTimeout(250); }
  if (wheel) await page.waitForTimeout(1500);
  await page.screenshot({ path: `${out}/${label}-412x915.png` });
  await browser.close();
}
