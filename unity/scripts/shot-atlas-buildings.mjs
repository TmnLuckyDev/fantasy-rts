#!/usr/bin/env node
// AI-309b: 412x915 screenshots of the six Human buildings (?art=atlas&bshow=1: complete, damaged and under construction around the Hall), ?art=classic for comparison (AI-402).
//   node unity/scripts/shot-atlas-buildings.mjs http://127.0.0.1:4251/ out-dir [--wait 10] [--dpr 2]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' }, dpr: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
for (const [label, query] of [['classic', '?art=classic&bshow=1'], ['atlas', '?art=atlas&bshow=1'], ['atlas2', '?art=atlas&bshow=2']]) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: Number(values.dpr ?? 2), hasTouch: true, isMobile: true });
  const page = await context.newPage();
  page.on('console', m => { if (/AI302B_ATLAS_LOADED|warn|error/i.test(m.text())) console.log(label, m.text().slice(0, 160)); });
  await page.goto(`${base}${query}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(4000);
  await page.mouse.click(...geo(412, 915).noSave.play);
  await page.waitForTimeout(Number(values.wait ?? 10) * 1000);
  await page.screenshot({ path: `${out}/${label}-412x915-buildings.png` });
  await browser.close();
}
