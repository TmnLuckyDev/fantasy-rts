#!/usr/bin/env node
// AI-339: 412x915 captures of the seven Elf buildings (dev build only: ?seat=, ?bshow= and ?cshow= are developer switches).
//   node unity/scripts/shot-elf-buildings.mjs http://127.0.0.1:4262/ out-dir [--wait 10]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
for (const [label, query] of [['bshow-elf', '?art=atlas&seat=elf,human&bshow=1'], ['bshow-elf-states', '?art=atlas&seat=elf,human&bshow=2'], ['elf-base', '?art=atlas&seat=elf,human'], ['elf-silhouette', '?art=atlas&seat=elf,human&cshow=1'], ['human-bshow', '?art=atlas&seat=human,elf&bshow=1']]) {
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
