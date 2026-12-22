// AI-376: four clipped frames of the hammering worker (left foundation), tiled by the caller. node ai376-hammer.mjs <base> <outdir> <name> <query>
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { geo } from './menu-geometry.mjs';
const [base, out, name, query] = process.argv.slice(2);
mkdirSync(out, { recursive: true });
const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const ctx = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
const page = await ctx.newPage();
await page.goto(base + query, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
await page.waitForTimeout(400);
await page.mouse.click(...geo(412, 915).noSave.play);
await page.waitForTimeout(6000);
for (let i = 0; i < 6; i++) { await page.screenshot({ path: `${out}/${name}-${i}.png`, clip: { x: 0, y: 380, width: 150, height: 110 } }); await page.waitForTimeout(110); }
await browser.close();
