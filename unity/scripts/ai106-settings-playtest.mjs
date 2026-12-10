#!/usr/bin/env node
// AI-106 played checks for the match settings screen (mouse). Usage (from the unity/ directory):
//   node scripts/ai106-settings-playtest.mjs <port> [width height] [--quick]
// Fresh profile. 3) an invalid value shows its message, then RESET. 1) cap 50 and gold 200 (plus wood and stone for five Farms),
// SAVE, PLAY: the HUD shows bank 200 and, after five Farms, POP n/50. 2) reload, change the preference back to the defaults,
// RESUME: the saved match keeps cap 50. --quick runs 3) only (layout check on a phone viewport).
import { chromium } from 'playwright';
import fs from 'node:fs/promises';
import { readWebMatch } from './read-web-match.mjs';
import { geo } from './menu-geometry.mjs';

const args = process.argv.slice(2).filter(a => !a.startsWith('--')), quick = process.argv.includes('--quick');
const [port, w, h] = [args[0] ?? '4202', Number(args[1] ?? 1440), Number(args[2] ?? 900)];
const OUT = 'Logs/ai106/'; await fs.mkdir(OUT, { recursive: true });
const g = geo(w, h), sg = g.settings;
const COS = Math.cos(68 * Math.PI / 180), SIN = Math.sin(68 * Math.PI / 180), ppu = h / 2 / 12.8;
const toScreen = (wx, wz) => [w / 2 + (wx - 5) * ppu, h / 2 - ((0 - 28) * COS + (wz - 2.1) * SIN) * ppu];
function hud() {
  const sc = Math.min(w / 420, h / 740), W = w / sc, H = h / sc, CH = Math.max(48, 48 / sc), SH = Math.max(62, CH);
  const by = H - (8 + SH + 4 + 2 * CH + 4 + 12), sy = by + 8, uy = sy + SH + 4, ly = uy + CH + 4, cw = W - 16, w4 = (cw - 12) / 4, w3 = (cw - 8) / 3;
  const p = (x, y) => [x * sc, y * sc], selR = W - 8 - 96 - 4;
  return { slot4: i => p(8 + (i % 4) * (w4 + 4) + w4 / 2, (i < 4 ? uy : ly) + CH / 2), slot3: i => p(8 + i * (w3 + 4) + w3 / 2, ly + CH / 2), x: p(selR - CH / 2, sy + SH / 2) };
}
const hg = hud();
const browser = await chromium.launch({ headless: true, args: process.env.GFX === 'gpu' ? ['--use-angle=d3d11', '--ignore-gpu-blocklist', '--enable-gpu'] : [] });
const page = await (await browser.newContext({ viewport: { width: w, height: h }, deviceScaleFactor: 1 })).newPage();
const logs = [], errs = [];
page.on('console', m => { const t = m.text().trim(); if (/AI\d\d\d_/.test(t)) logs.push(t); if (m.type() === 'error') errs.push(t); });
page.on('pageerror', e => errs.push(e.message));
const results = {};
const check = (ok, label, detail) => { results[label] = !!ok; console.log((ok ? 'PASS ' : 'FAIL ') + label + (detail !== undefined ? ' ' + JSON.stringify(detail).slice(0, 400) : '')); if (!ok) process.exitCode = 1; };
const load = async () => { await page.goto(`http://127.0.0.1:${port}/`, { waitUntil: 'domcontentloaded' }); await page.locator('#unity-loading-container').waitFor({ state: 'hidden', timeout: 90000 }); await page.waitForTimeout(4000); };
const shot = n => page.screenshot({ path: `${OUT}${n}-${w}x${h}.png` });
const click = async (p, ms = 400) => { await page.mouse.click(p[0], p[1]); await page.waitForTimeout(ms); };
const mark = () => logs.length;
const waitLog = async (re, from = 0, ms = 5000) => { const end = Date.now() + ms; while (Date.now() < end) { const hit = logs.slice(from).find(l => re.test(l)); if (hit) return hit; await page.waitForTimeout(60); } return null; };
const fieldValue = field => { const l = [...logs].reverse().find(x => x.startsWith('AI106_SETTINGS action=step field=' + field + ' ')); return l ? Number(/value=(\d+)/.exec(l)[1]) : null; };
const lastStep = field => [...logs].reverse().find(x => x.startsWith('AI106_SETTINGS action=step field=' + field + ' ')) ?? '';
// Tap a stepper until the logged value is `target` (each tap is one small step).
async function tapTo(row, dir, field, target, max = 80) {
  const p = dir < 0 ? sg.rows[row].minus : sg.rows[row].plus;
  for (let i = 0; i < max; i++) { if (fieldValue(field) === target) return true; const m = mark(); await page.mouse.click(p[0], p[1]); await waitLog(new RegExp('action=step field=' + field + ' '), m, 1500); }
  return fieldValue(field) === target;
}
// Long press (steps of 100) until pred(value), then release.
async function holdUntil(row, dir, field, pred, ms = 8000) {
  const p = dir < 0 ? sg.rows[row].minus : sg.rows[row].plus; await page.mouse.move(p[0], p[1]); await page.mouse.down();
  const end = Date.now() + ms; while (Date.now() < end && !pred(fieldValue(field) ?? -1)) await page.waitForTimeout(40);
  await page.mouse.up(); await page.waitForTimeout(300); return fieldValue(field);
}
const lastHud = from => [...logs.slice(from)].reverse().find(l => l.startsWith('AI106_HUD')) ?? '';

await load(); await shot('01-menu');
// ---- 3) invalid value -> message -> RESET ----
let m = mark(); await click(g.noSave.settings, 700);
check(!!(await waitLog(/AI106_SETTINGS action=open cap=500 start=45,55,20/, m)), '3a MATCH SETTINGS opens with the defaults');
await shot('02-settings-open');
const gold0 = await tapTo(1, -1, 'gold', 0);
m = mark(); await click(sg.rows[1].minus, 600);
const bound = await waitLog(/action=step field=gold value=0 message=Starting gold must be 0 to 100000\./, m);
await shot('03-invalid-message');
check(gold0 && !!bound, '3b gold below 0 stays 0 and shows "Starting gold must be 0 to 100000."', lastStep('gold'));
m = mark(); await click(sg.later[7], 600);
const later = await waitLog(/action=later field=progression message=Town Hall tiers arrive in a later update\./, m);
await shot('04-later-toast'); check(!!later, '3c TOWN HALL TIERS toasts its LATER text', later);
m = mark(); await click(sg.reset, 600);
check(!!(await waitLog(/AI106_SETTINGS action=reset cap=500 start=45,55,20/, m)), '3d RESET fills the defaults');
await shot('05-after-reset');
m = mark(); await click(sg.close, 700);
check(!!(await waitLog(/AI106_SETTINGS action=close cap=500 start=45,55,20/, m)), '3e CLOSE returns to the menu with the preference unchanged');

if (!quick) {
  // ---- 1) cap 50, gold 200 -> SAVE -> PLAY -> HUD bank and limit ----
  m = mark(); await click(g.noSave.settings, 700); await waitLog(/action=open/, m);
  const capOk = await tapTo(0, -1, 'populationCap', 50);
  const goldOk = await tapTo(1, 1, 'gold', 200);
  const wood = await holdUntil(2, 1, 'wood', v => v >= 400), stone = await holdUntil(3, 1, 'stone', v => v >= 120);
  await shot('06-settings-custom');
  check(capOk && goldOk && wood >= 400 && stone >= 120, '1a steppers set cap 50, gold 200 (long press: wood ' + wood + ', stone ' + stone + ')');
  m = mark(); await click(sg.save, 700);
  const saved = await waitLog(/AI106_SETTINGS action=save cap=50 start=200,/, m);
  await shot('07-menu-custom'); check(!!saved, '1b SAVE stores cap 50 / gold 200', saved);
  m = mark(); await click(g.noSave.play, 800);
  const hud0 = await waitLog(/AI106_HUD tick=\d+ pop=5\/10 cap=50 bank=200,/, m, 30000);
  await page.waitForTimeout(800); await shot('08-hud-start');
  check(!!hud0, '1c the HUD starts at gold 200, POP 5/10 under cap 50', hud0);
  let s = await (async () => { const end = Date.now() + 20000; while (Date.now() < end) { const x = await page.evaluate(readWebMatch).catch(() => null); if (x) return x; await page.waitForTimeout(500); } return null; })();
  check(s?.settings?.populationCap === 50 && s.settings.starting[0] === 200, '1d the save carries cap 50 and start gold 200', s?.settings);
  // Five Farms, one at a time (WORKERS -> BUILD -> FARM -> a free cell), each waited until Ready.
  const cells = [[9, 9], [9, 16], [8, 6], [10, 13], [11, 8], [11, 17], [7, 18], [12, 11], [12, 14], [6, 9], [13, 9], [13, 16], [7, 13], [12, 6], [13, 19]];
  let farms = 0;
  for (let k = 0; k < 5; k++) {
    await click(hg.x, 300); await click(hg.slot3(1), 500); await click(hg.slot4(7), 600); m = mark(); await click(hg.slot3(1), 600);
    if (!(await waitLog(/AI075_PLACE_BEGIN kind=Farm/, m, 3000))) { console.log('no Farm placement', logs.slice(m)); break; }
    let placed = false;
    while (cells.length && !placed) { const [cx, cy] = cells.shift(); const pt = toScreen(cx, cy); await page.mouse.move(pt[0], pt[1]); await page.waitForTimeout(300); const mm = mark(); await click(pt, 600); placed = /reason=ok/.test(await waitLog(/AI075_PLACE kind=Farm/, mm, 1500) ?? ''); }
    if (!placed) break;
    const end = Date.now() + 60000; while (Date.now() < end) { const x = await page.evaluate(readWebMatch).catch(() => null); if (x && x.buildings.filter(b => b.team === 0 && b.kind === 'Farm' && b.order === 'Ready').length >= k + 1) { s = x; break; } await page.waitForTimeout(1000); }
    farms = s.buildings.filter(b => b.team === 0 && b.kind === 'Farm' && b.order === 'Ready').length; if (farms < k + 1) break;
  }
  await click(hg.x, 300); await page.waitForTimeout(1500); await shot('09-hud-five-farms');
  const hud5 = lastHud(0);
  check(farms === 5 && /pop=\d+\/50 cap=50/.test(hud5), '1e five Farms (housing 60): the HUD limit is 50', { farms, hud5 });
  // ---- 2) saved match keeps its settings after the preference changes ----
  const end2 = Date.now() + 15000; let saveState = null; while (Date.now() < end2) { saveState = await page.evaluate(readWebMatch).catch(() => null); if (saveState?.buildings.filter(b => b.team === 0 && b.kind === 'Farm' && b.order === 'Ready').length === farms) break; await page.waitForTimeout(500); }
  await page.reload(); await load(); await shot('10-menu-with-save');
  m = mark(); await click(g.withSave.settings, 700); await waitLog(/action=open/, m);
  m = mark(); await click(sg.reset, 500); await click(sg.save, 700);
  check(!!(await waitLog(/AI106_SETTINGS action=save cap=500 start=45,55,20/, m)), '2a the preference is changed back to the defaults');
  await shot('11-menu-defaults');
  m = mark(); await click(g.withSave.resume, 1500);
  const resumed = await waitLog(/AI106_HUD tick=\d+ pop=\d+\/\d+ cap=\d+/, m, 10000);
  await shot('12-resumed');
  check(/action=resume/.test(logs.slice(m).join('\n')) && /pop=\d+\/50 cap=50/.test(resumed ?? ''), '2b RESUME keeps the saved cap 50 (HUD)', resumed);
  await page.waitForTimeout(2500); const after = await page.evaluate(readWebMatch).catch(() => null);
  check(after?.settings?.populationCap === 50 && after.settings.starting[0] === 200 && after.tick >= (saveState?.tick ?? 0), '2c the save still carries cap 50 / gold 200 after the preference change', { tick: after?.tick, settings: after?.settings });
}
check(errs.length === 0, 'no page errors', errs.slice(0, 3));
await fs.writeFile(`${OUT}result-${w}x${h}${quick ? '-quick' : ''}.json`, JSON.stringify({ results, logs: logs.filter(l => !/AI087_CARD/.test(l)) }, null, 2));
console.log('RESULT ' + (Object.values(results).every(Boolean) ? 'PASS' : 'FAIL') + ' ' + Object.values(results).filter(Boolean).length + '/' + Object.keys(results).length);
await browser.close();
