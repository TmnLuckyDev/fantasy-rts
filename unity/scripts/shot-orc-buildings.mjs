#!/usr/bin/env node
// AI-328: 412x915 captures of the seven Orc buildings (dev build only: ?seat=, ?bshow= and ?cshow= are developer switches).
//   node unity/scripts/shot-orc-buildings.mjs http://127.0.0.1:4256/ out-dir [--wait 10]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
for (const [label, query] of [['bshow-orc', '?art=atlas&seat=orc,human&bshow=1'], ['bshow-orc-states', '?art=atlas&seat=orc,human&bshow=2'], ['orc-base', '?art=atlas&seat=orc,human'], ['orc-silhouette', '?art=atlas&seat=orc,human&cshow=1'], ['orc-base-default', '?seat=orc,human&bshow=1']]) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
  const page = await context.newPage();
  page.on('console', m => { if (/warn|error|exception/i.test(m.type() + m.text()) && !/ReadPixels|persistentDataPath/.test(m.text())) console.log(label, m.text().slice(0, 200)); });
  await page.goto(`${base}${query}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(4000);
  await page.mouse.click(...geo(412, 915).noSave.play);
  await page.waitForTimeout(Number(values.wait ?? 10) * 1000);
  await page.screenshot({ path: `${out}/${label}-412x915.png` });
  await browser.close();
}
