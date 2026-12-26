#!/usr/bin/env node
// Check the browser loader. The playtest covers gameplay in the canvas.
//   node unity/scripts/check-web.mjs http://127.0.0.1:4174/ [--mobile] [--out dir]
// Check the plain link, the one players get: it draws the painted art (AI-402). Add ?art=classic only to compare with the old art.
import { chromium, devices } from 'playwright';
import fs from 'node:fs/promises';
import { parseArgs } from 'node:util';
import { readWebMatch } from './read-web-match.mjs';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({
  allowPositionals: true,
  options: { mobile: { type: 'boolean' }, out: { type: 'string' } },
});
const url = positionals[0] ?? 'http://127.0.0.1:4174/';
const mobile = values.mobile;
const out = values.out ?? 'unity/Logs/ai018-web';
await fs.mkdir(out, { recursive: true });

const browser = await chromium.launch({ headless: true });
const context = await browser.newContext(mobile ? { ...devices['Pixel 7'] } : { viewport: { width: 1440, height: 900 } });
const page = await context.newPage();
const consoleErrors = [], pageErrors = [], failedRequests = [], wasm = [];
page.on('console', m => { if (m.type() === 'error' || m.type() === 'warning') consoleErrors.push({ type: m.type(), text: m.text() }); });
page.on('pageerror', e => pageErrors.push(String(e)));
page.on('dialog', async dialog => {
  pageErrors.push(dialog.message());
  await dialog.dismiss();
});
page.on('requestfailed', r => failedRequests.push({ url: r.url(), error: r.failure()?.errorText ?? 'unknown' }));
page.on('response', r => { if (r.url().includes('.wasm')) wasm.push({ url: r.url(), status: r.status(), contentType: r.headers()['content-type'] ?? '' }); });

const started = Date.now();
let navigationError = null;
let matchTick = null;
try {
  await page.goto(url, { timeout: 30000 });
  // The Unity template assigns the handler only after createUnityInstance resolves.
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, {
    timeout: 45000,
  });
  // AI-092: a match starts from the menu. Press PLAY (no saved match in a fresh profile) before waiting for the first tick.
  const vp = page.viewportSize() ?? { width: 1440, height: 900 };
  await page.waitForTimeout(4000);
  await page.mouse.click(...geo(vp.width, vp.height).difficulty.normal); // AI-457: a new player starts on Easy; this script assumes Normal
  await page.waitForTimeout(500);
  await page.mouse.click(...geo(vp.width, vp.height).noSave.play);
  const deadline = Date.now() + 45000;
  while (matchTick === null && Date.now() < deadline) {
    matchTick = (await page.evaluate(readWebMatch))?.tick ?? null;
    if (matchTick === null) await page.waitForTimeout(250);
  }
  if (matchTick === null) throw new Error('The first match did not produce a saved simulation tick.');
} catch (error) {
  navigationError = String(error);
}
const canvases = await page.locator('canvas').count();
await page.screenshot({ path: `${out}/${mobile ? 'mobile' : 'desktop'}-startup.png`, fullPage: true });
const report = { url, profile: mobile ? 'Pixel 7 emulation' : 'desktop Chromium 1440x900', elapsedMs: Date.now() - started, canvases, matchTick, wasm, consoleErrors, pageErrors, failedRequests, navigationError };
const reportPath = `${out}/${mobile ? 'mobile' : 'desktop'}-startup.json`;
await fs.writeFile(reportPath, JSON.stringify(report, null, 2));
await browser.close();
const loadedWasm = wasm.some(r => r.status === 200 && (r.contentType.startsWith('application/wasm') || r.url.endsWith('.unityweb'))); // AI-292: decompression fallback serves .unityweb as octet-stream
const failed = navigationError || matchTick === null || pageErrors.length || failedRequests.length || canvases === 0 || !loadedWasm ||
  consoleErrors.some(message => message.type === 'error');
console.log(`${report.profile}: ${failed ? 'FAIL' : 'PASS'} in ${report.elapsedMs} ms. Report: ${reportPath}`);
if (failed) process.exitCode = 1;
