// AI-270: phone screenshots (412x915 and 360x640) of the online menu, the confirmation and each result text, through the developer showcase ?backend=quantum&olshow=<...>
// (a local Quantum session shown as an online match; no game servers, no AppId). Run from the repository root:
//   node unity/scripts/shot-ai270.mjs http://127.0.0.1:4260/
import { chromium } from 'playwright';
import fs from 'node:fs';
import { geo } from './menu-geometry.mjs';

const url = process.argv[2] ?? 'http://127.0.0.1:4260/';
const root = '.tmp/ai-270-shots';
const browser = await chromium.launch({ headless: true });
let failed = 0;
for (const [VW, VH] of [[412, 915], [360, 640]]) {
  const out = `${root}/${VW}x${VH}`, G = geo(VW, VH), scale = Math.min(VW / 420, VH / 740), ctl = Math.max(48, 48 / scale);
  const MENU = [(8 + (ctl + 12) / 2) * scale, (6 + ctl / 2) * scale];
  fs.mkdirSync(out, { recursive: true });
  for (const show of ['menu', 'won', 'left', 'lost', 'hall']) {
  const ctx = await browser.newContext({ viewport: { width: VW, height: VH }, deviceScaleFactor: 1 });
  const page = await ctx.newPage(), logs = [];
  page.on('console', m => logs.push(m.type() + ' ' + m.text()));
  page.on('pageerror', e => logs.push('pageerror ' + e));
  const shot = n => page.screenshot({ path: `${out}/${n}.png` });
  const click = async (p, wait = 800) => { await page.mouse.click(p[0], p[1]); await page.waitForTimeout(wait); };
  await page.goto(`${url}?backend=quantum&olshow=${show}`);
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 120000 });
  await page.waitForTimeout(4000);
  await click(G.noSave.play, 6000);
  if (show === 'menu') {
    await shot('1-match-opponent-line');
    await click(MENU, 1000); await shot('2-menu');
    await page.waitForTimeout(5000); await shot('2b-menu-5s-later');
    const at = () => { const all = logs.map(l => /AI270_MENU_UI top=(\d+),(\d+) bottom=(\d+),(\d+)/.exec(l)).filter(Boolean); const m = all[all.length - 1]; return m ? { top: [+m[1], +m[2]], bottom: [+m[3], +m[4]] } : null; };
    const menu = at();
    if (!menu) { failed++; console.log('no menu log'); }
    else {
      await click(menu.bottom); await shot('3-confirm');
      await click(menu.top, 2500); await shot('4-result-you-surrendered');
      console.log(logs.filter(l => /AI270_(SURRENDER|OUTCOME)/.test(l)).join('\n'));
    }
  } else await shot(`5-result-${show}`);
  const errors = logs.filter(l => /^(error|pageerror) /.test(l) && !/ReadPixels|GL_|WebGL: INVALID|Audio context/.test(l));
  if (errors.length) { failed++; console.log(show + ' console errors: ' + errors.slice(0, 5).join(' | ')); }
  fs.writeFileSync(`${out}/${show}-console.txt`, logs.join('\n'));
  await ctx.close();
  }
}
await browser.close();
console.log('AI270_SHOTS failed=' + failed);
