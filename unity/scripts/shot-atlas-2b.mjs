#!/usr/bin/env node
// AI-302b phase 2b: ?art=atlas captures at 412x915: 40-unit fight, 4-unit overlap crop, 5 s frame sequence (+ webm video). Grayscale is made from the fight png by the caller.
//   node unity/scripts/shot-atlas-2b.mjs http://127.0.0.1:4258/ out-dir [--wait 25]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(`${out}/seq`, { recursive: true });
const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true, recordVideo: { dir: out, size: { width: 412, height: 915 } } });
const page = await context.newPage();
page.on('console', m => { if (/error/i.test(m.type())) console.log('console', m.text()); });
await page.goto(`${base}?d20=1&foot=1&art=atlas`, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
await page.waitForTimeout(Number(values.wait ?? 25) * 1000);
await page.screenshot({ path: `${out}/atlas-412x915-fight40.png` });
await page.screenshot({ path: `${out}/atlas-412x915-overlap4.png`, clip: { x: 150, y: 400, width: 112, height: 112 } });
const t0 = Date.now();
for (let i = 0; i < 20; i++) { await page.screenshot({ path: `${out}/seq/f${String(i).padStart(2, '0')}.png` }); const wait = (i + 1) * 250 - (Date.now() - t0); if (wait > 0) await page.waitForTimeout(wait); }
await context.close(); await browser.close();
