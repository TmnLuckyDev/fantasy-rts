#!/usr/bin/env node
// AI-368: 412x915 captures of Dwarf and Elf workers gathering and a destroyed Elf Circle (dev build only).
//   node unity/scripts/shot-ai368.mjs http://127.0.0.1:4260/ out-dir [--wait 12] [--only dwarf|elf|rubble]
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { parseArgs } from 'node:util';
import { geo } from './menu-geometry.mjs';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { wait: { type: 'string' }, only: { type: 'string' }, what: { type: 'string' }, wx: { type: 'string' }, wy: { type: 'string' }, shots: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
const scenes = [['dwarf', '?art=atlas&seat=dwarf,human'], ['elf', '?art=atlas&seat=elf,human'], ['rubble', '?art=atlas&seat=elf,human&bshow=3']].filter(s => !values.only || s[0] === values.only);
for (const [label, query] of scenes) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 2, hasTouch: true, isMobile: true });
  const page = await context.newPage();
  page.on('console', m => { if (/warn|error|exception/i.test(m.type() + m.text()) && !/ReadPixels|persistentDataPath/.test(m.text())) console.log(label, m.text().slice(0, 200)); });
  await page.goto(`${base}${query}`, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  await page.waitForTimeout(4000);
  await page.mouse.click(...geo(412, 915).noSave.play);
  await page.waitForTimeout(Number(values.wait ?? 12) * 1000);
  if (label === 'rubble') { for (let i = 0; i < 2; i++) { await page.screenshot({ path: `${out}/${label}-${i}-412x915.png` }); await page.waitForTimeout(1500); } }
  else { // select one idle worker (tap at --wx --wy), press Gold or Wood, then a burst of shots while it works
    const what = values.what ?? 'wood';
    await page.mouse.click(Number(values.wx ?? 175), Number(values.wy ?? 535)); await page.waitForTimeout(800); await page.screenshot({ path: `${out}/${label}-${what}-sel.png` });
    await page.mouse.click(what === 'wood' ? 156 : 56, 884);
    for (let i = 0; i < 10; i++) { await page.waitForTimeout(1000); await page.screenshot({ path: `${out}/${label}-${what}-b${i}.png` }); }
  }
  await browser.close();
}
