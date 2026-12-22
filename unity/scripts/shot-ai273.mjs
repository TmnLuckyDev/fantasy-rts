// AI-273 touch walkthrough. usage: node shot-ai273.mjs <url> <outPrefix> <WxH> step...
// steps: wN wait N s, shot, x,y touch tap, dx1,y1,x2,y2 one-finger box drag (touch events via CDP).
import { chromium } from 'playwright';
import { geo } from './menu-geometry.mjs';
const [url, out, size, ...steps] = process.argv.slice(2);
const [W, H] = size.split('x').map(Number);
const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const ctx = await browser.newContext({ viewport: { width: W, height: H }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
const page = await ctx.newPage();
const cdp = await ctx.newCDPSession(page);
await page.goto(url, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
await page.waitForTimeout(4000);
await page.touchscreen.tap(...geo(W, H).noSave.play);
await page.waitForTimeout(8000);
let n = 0;
for (const s of steps) {
  if (s.startsWith('w')) await page.waitForTimeout(Number(s.slice(1)) * 1000);
  else if (s === 'shot') await page.screenshot({ path: `${out}-${n++}.png` });
  else if (s.startsWith('d')) {
    const [a, b, c, d] = s.slice(1).split(',').map(Number);
    const t = (type, x, y) => cdp.send('Input.dispatchTouchEvent', { type, touchPoints: type === 'touchEnd' ? [] : [{ x, y }] });
    await t('touchStart', a, b); for (let i = 1; i <= 8; i++) { await t('touchMove', a + (c - a) * i / 8, b + (d - b) * i / 8); await page.waitForTimeout(40); } await t('touchEnd', c, d); await page.waitForTimeout(600);
  } else { const [x, y] = s.split(',').map(Number); await page.touchscreen.tap(x, y); await page.waitForTimeout(600); }
}
await browser.close();
