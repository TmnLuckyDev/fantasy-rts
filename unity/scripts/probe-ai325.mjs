import { chromium } from 'playwright';
import { geo } from './menu-geometry.mjs';
const [url, out, ...steps] = process.argv.slice(2);
const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const page = await (await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true })).newPage();
await page.goto(url, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
await page.waitForTimeout(4000);
await page.mouse.click(...geo(412, 915).noSave.play);
await page.waitForTimeout(8000);
let n = 0;
for (const s of steps) { if (s.startsWith('w')) await page.waitForTimeout(Number(s.slice(1)) * 1000); else if (s === 'shot') await page.screenshot({ path: `${out}-${n++}.png` }); else { const [x, y] = s.split(',').map(Number); await page.mouse.click(x, y); await page.waitForTimeout(600); } }
await browser.close();
