// AI-376 captures: node ai376-shots.mjs <base> <outdir> <name> <query> [waitMs] [clicks]   (clicks: "x,y;x,y" in CSS px after PLAY)
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { geo } from './menu-geometry.mjs';
const [base, out, name, query, wait, clicks] = process.argv.slice(2);
mkdirSync(out, { recursive: true });
const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const ctx = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
const page = await ctx.newPage();
page.on('console', m => { if (/AI376|Exception|error CS/i.test(m.text()) && !/ReadPixels/.test(m.text())) console.log(m.text().slice(0, 220)); });
await page.goto(base + query, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
await page.waitForTimeout(400);
await page.mouse.click(...geo(412, 915).noSave.play);
await page.waitForTimeout(Number(wait ?? 5000));
for (const c of (clicks ?? '').split(';').filter(Boolean)) { const [x, y] = c.split(',').map(Number); await page.mouse.click(x, y); await page.waitForTimeout(700); }
await page.screenshot({ path: `${out}/${name}.png` });
await page.waitForTimeout(7000);
await browser.close();
