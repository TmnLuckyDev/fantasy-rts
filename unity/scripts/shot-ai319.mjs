#!/usr/bin/env node
// AI-319: 412x915 captures for the seat colours and the occlusion silhouette (dev build only: ?seat=player,opponent and ?cshow=1 are developer switches).
//   node unity/scripts/shot-ai319.mjs http://127.0.0.1:4251/ out-dir [--wait 10] [--only orc|hvo|mirror|orcmirror|occl0]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' }, only: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
const scenes = [
  ['orc', '?art=atlas&seat=orc,human&cshow=1'], ['hvo', '?art=atlas&seat=human,orc&cshow=1'], ['mirror', '?art=atlas&seat=human,human&cshow=1'],
  ['orcmirror', '?art=atlas&seat=orc,orc&cshow=1'], ['occl0', '?art=atlas&seat=human,orc&cshow=1&occl=0'],
  ['orc-default', '?seat=orc,human&cshow=1'], ['hvo-default', '?seat=human,orc&cshow=1'],
].filter(s => !values.only || s[0] === values.only);
for (const [label, query] of scenes) {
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
