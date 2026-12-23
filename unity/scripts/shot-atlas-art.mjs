#!/usr/bin/env node
// AI-302b phase 2: 412x915 screenshots of the 40-Footman fight, ?art=classic and the painted default (AI-402), plus a 4x nearest-neighbour close-up crop.
//   node unity/scripts/shot-atlas-art.mjs http://127.0.0.1:4256/ out-dir [--wait 25] [--dpr 2]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' }, dpr: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
for (const [label, extra] of [['classic', '&art=classic'], ['painted', '']]) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: Number(values.dpr ?? 2), hasTouch: true, isMobile: true });
  const page = await context.newPage();
  await page.goto(`${base}?d20=1&foot=1${extra}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(Number(values.wait ?? 25) * 1000);
  await page.screenshot({ path: `${out}/${label}-412x915-fight40.png` });
  await page.screenshot({ path: `${out}/${label}-412x915-closeup.png`, clip: { x: 112, y: 330, width: 188, height: 188 } });
  await browser.close();
}
