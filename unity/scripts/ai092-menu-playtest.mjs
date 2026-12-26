#!/usr/bin/env node
// AI-092 playtester script. Usage (from the unity/ directory): node scripts/ai092-menu-playtest.mjs <port> [width height] [--result]
// Fresh profile: menu -> tap the Orc card (selects since AI-093 step 4) and back to Human -> PLAY -> reload (save) -> menu shows RESUME ->
// NEW MATCH asks "Replace your saved match?" -> Esc keeps the save -> double tap RESUME resumes once.
// With --result it also waits for the passive-raid defeat (about 4 minutes), screenshots the result and presses BACK TO MENU.
import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import { readWebMatch } from './read-web-match.mjs';
import { geo } from './menu-geometry.mjs';

const args = process.argv.slice(2).filter(a => !a.startsWith('--'));
const [port, w, h] = [args[0] ?? '4191', Number(args[1] ?? 420), Number(args[2] ?? 740)], result = process.argv.includes('--result');
const OUT = 'Logs/ai092/'; await fs.mkdir(OUT, { recursive: true });
const g = geo(w, h), browser = await chromium.launch({ headless: true });
const page = await (await browser.newContext({ viewport: { width: w, height: h }, deviceScaleFactor: 1 })).newPage();
const logs = [], errs = [];
page.on('console', m => { const t = m.text(); if (/AI0\d\d_/.test(t)) logs.push(t.trim()); if (m.type() === 'error') errs.push(t); });
page.on('pageerror', e => errs.push(e.message));
const load = async () => { await page.goto(`http://127.0.0.1:${port}/`, { waitUntil: 'domcontentloaded' }); await page.locator('#unity-loading-container').waitFor({ state: 'hidden', timeout: 60000 }); await page.waitForTimeout(4000); };
const shot = n => page.screenshot({ path: `${OUT}${n}-${w}x${h}.png` });
const click = async p => { await page.mouse.click(...p); await page.waitForTimeout(400); };
const waitFor = async (text, ms = 5000) => { const end = Date.now() + ms; while (Date.now() < end) { if (logs.some(l => l.includes(text))) return true; await page.waitForTimeout(100); } return false; };
const check = (ok, label) => { console.log((ok ? 'PASS ' : 'FAIL ') + label); if (!ok) process.exitCode = 1; };
await load(); await shot('menu');
await click(g.orc); await shot('menu-orc-selected'); check(await waitFor('AI093_SETUP action=player value=orc') && !logs.some(l => l.includes('AI092_SETUP action=play ')), 'the Orc card selects and does not start a match');
await click(g.human); check(await waitFor('AI093_SETUP action=player value=human'), 'the Human card selects again');
await click(g.difficulty.normal); // AI-457: a new player starts on Easy; this script assumes Normal
await click(g.noSave.play); await page.waitForTimeout(6000); const before = await page.evaluate(readWebMatch); check(before?.tick > 0, 'PLAY starts a match');
await page.reload(); await load(); await shot('menu-with-save');
await click(g.withSave.play); await shot('confirm'); await page.keyboard.press('Escape'); await page.waitForTimeout(400); await shot('confirm-cancelled');
await page.mouse.click(...g.withSave.resume); await page.mouse.click(...g.withSave.resume); await page.waitForTimeout(1500);
const after = await page.evaluate(readWebMatch); check(after?.tick >= before.tick, 'RESUME continues the saved match (tick ' + before.tick + ' -> ' + after?.tick + ')');
check(logs.filter(l => l.includes('action=resume')).length === 1, 'double tap RESUME resumes once'); check(logs.some(l => l.includes('action=keep-save')), 'Esc cancelled the replace dialog and kept the save'); await shot('resumed');
if (result) {
  let s = null; const end = Date.now() + 900000;
  while (Date.now() < end) { try { s = await page.evaluate(readWebMatch); } catch {} if (s?.outcome) break; await page.waitForTimeout(2000); }
  await page.waitForTimeout(1500); await shot('result'); check(!!s?.outcome, 'match reached an outcome: ' + s?.outcome);
  await click(g.result.menu); await shot('menu-after-result');
}
check(errs.length === 0, 'no page errors ' + JSON.stringify(errs.slice(0, 2))); console.log(JSON.stringify(logs)); await browser.close();
