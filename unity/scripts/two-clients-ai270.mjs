// AI-270: two browser contexts (412x915, DPR 1) play a room-code match against each other over the real game servers. Needs a Web build whose server hands out
// photon-config.json (the public site does); this script reads no AppId. Run it from the repository root (playwright):
//   node unity/scripts/two-clients-ai270.mjs <url> [both|surrender|leave|offline|fog]
// It plays one room match per scenario and writes screenshots, console lines and <scenario>-summary.json to .tmp/ai-270-live/:
//   surrender  menu does not pause, the confirmation, B surrenders: both see the result on the same tick
//   stats      both gather for 45 s, then B surrenders: the result page shows the numbers
//   both       A and B surrender at the same moment: a draw on both (or the first one wins the race; the summary says which)
//   leave      B closes its page: A gets "opponent left"
//   offline    B goes offline: B gets "connection lost" (NO RESULT), A gets "opponent left"
//   fog        AI-251: screenshots of scouting, hidden units and the minimap on both sides (checked by eye)
import { chromium } from 'playwright';
import fs from 'node:fs';
import { geo } from './menu-geometry.mjs';

const url = process.argv[2] ?? 'https://ash-and-iron-unity.onrender.com/';
const only = process.argv[3];
const out = '.tmp/ai-270-live';
fs.mkdirSync(out, { recursive: true });
const VW = 412, VH = 915, G = geo(VW, VH);
// HUD points at 412x915 (scale .981): MENU, then the bottom row and a ground point as in the AI-253a driver.
// AI-460 places at 412x915: control row y 887, lower order row y 833.
const ALL_IDLE = [47, 887], MENU = [37, 30], IDLE = [32, 833], GOLD = [54, 833], ARMY = [179, 833], MOVE = [257, 833], GROUND = [120, 640], MINIMAP = [380, 750];
const noise = /ReadPixels|persistentDataPath|GLES|EXT_|GL_|Physics::|OPENGL|Input Manager|UnloadTime|Audio context|WebGL: INVALID|GPU stall/;

async function match(browser, name, run) {
  const mk = async side => {
    const ctx = await browser.newContext({ viewport: { width: VW, height: VH }, deviceScaleFactor: 1 });
    await ctx.addInitScript(() => {
      Object.defineProperty(navigator, 'share', { value: undefined });
      Object.defineProperty(navigator, 'clipboard', {
        value: { writeText: async text => { window.__testRoomInvite = text; } }
      });
    });
    const page = await ctx.newPage(), logs = [];
    page.on('console', m => logs.push({ type: m.type(), text: m.text() }));
    page.on('pageerror', e => logs.push({ type: 'pageerror', text: String(e) }));
    return { side, ctx, page, logs };
  };
  const A = await mk('A'), B = await mk('B'), summary = { scenario: name, steps: [] };
  const step = s => { summary.steps.push(s); console.log(name + ': ' + s); };
  const find = (c, re) => { for (const l of c.logs) { const m = re.exec(l.text); if (m) return m; } return null; };
  const waitFor = async (c, re, ms, what) => {
    const end = Date.now() + ms;
    while (Date.now() < end) { const m = find(c, re); if (m) return m; await c.page.waitForTimeout(200); }
    throw new Error(c.side + ' timed out waiting for ' + what);
  };
  const shot = (c, n) => c.page.screenshot({ path: `${out}/${name}-${c.side}-${n}.png` });
  const click = async (c, p, wait = 700) => { await c.page.mouse.click(p[0], p[1]); await c.page.waitForTimeout(wait); };
  const openMenu = async c => {
    await click(c, MENU, 900);
    const m = await waitFor(c, /AI270_MENU_UI top=(\d+),(\d+) bottom=(\d+),(\d+)/, 10000, 'the menu');
    return { top: [+m[1], +m[2]], bottom: [+m[3], +m[4]] };
  };
  const outcome = c => waitFor(c, /AI270_OUTCOME result=(\w+) reason=(\w+) tick=(\d+)/, 40000, 'the outcome').then(m => ({ result: m[1], reason: m[2], tick: +m[3] }));
  try {
    for (const c of [A, B]) await c.page.goto(url);
    for (const c of [A, B]) await c.page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 120000 });
    await A.page.waitForTimeout(4000);
    await click(A, G.noSave.online); await click(A, G.online.menu.create);
    await waitFor(A, /AI253A_ROOM joined/, 60000, 'A in the room');
    await click(A, G.online.room.copy);
    const copied = await A.page.waitForFunction(() => window.__testRoomInvite);
    const code = new URL(await copied.jsonValue()).hash.match(/^#room=([A-HJ-KM-NP-Z2-9]{5})$/)?.[1];
    if (!code) throw new Error('The host did not copy a valid room invite.');
    await click(B, G.noSave.online); await click(B, G.online.menu.join);
    for (const ch of code) await click(B, G.online.join.keys[ch], 250);
    await click(B, G.online.join.go);
    for (const c of [A, B]) await waitFor(c, /AI253A_ROOM_PHASE phase=Lobby/, 60000, 'two players');
    await click(A, G.online.room.ready, 1500); await click(B, G.online.room.ready, 500);
    for (const c of [A, B]) await waitFor(c, /AI253A_LAUNCH slot=\d ok=1/, 60000, 'the launch');
    summary.launch = { A: find(A, /AI253A_LAUNCH .*/)[0], B: find(B, /AI253A_LAUNCH .*/)[0] };
    await A.page.waitForTimeout(3000); await shot(A, '1-start'); await shot(B, '1-start');
    step('both in the match');
    await run({ A, B, summary, step, shot, click, openMenu, outcome, waitFor });
    const sums = c => new Map(c.logs.map(l => /AI253A_CHECKSUM slot=\d tick=(\d+) value=(\w+)/.exec(l.text)).filter(Boolean).map(m => [m[1], m[2]]));
    const a = sums(A), b = sums(B);
    summary.checksums = { common: [...a.keys()].filter(t => b.has(t)).length, differing: [...a].filter(([t, v]) => b.has(t) && b.get(t) !== v).length };
  } catch (e) { summary.error = String(e); step('ERROR ' + e); try { await shot(A, 'error'); await shot(B, 'error'); } catch {} }
  for (const c of [A, B]) {
    summary['errors' + c.side] = c.logs.filter(l => /^(error|pageerror)$/.test(l.type) && !noise.test(l.text)).map(l => l.text.slice(0, 200));
    fs.writeFileSync(`${out}/${name}-${c.side}-console.txt`, c.logs.filter(l => /AI253A|AI270|AI250B|AI087|AI077|error/i.test(l.type + l.text)).map(l => l.type + ' ' + l.text).join('\n'));
    await c.ctx.close();
  }
  fs.writeFileSync(`${out}/${name}-summary.json`, JSON.stringify(summary, null, 2));
  console.log(JSON.stringify(summary, null, 2));
}

const scenarios = {
  async surrender({ A, B, summary, step, shot, click, openMenu, outcome }) {
    const menu = await openMenu(A); await shot(A, '2-menu');
    // B orders its workers while A's menu stays open: A's clock and B's units must move on.
    await click(B, IDLE); await click(B, GOLD);
    await A.page.waitForTimeout(15000); await shot(A, '3-menu-15s-later'); await shot(B, '3-while-A-in-menu');
    await click(A, menu.top); step('A resumed (compare the clock in 2-menu and 3-menu-15s-later)');
    const b = await openMenu(B);
    await click(B, b.bottom); await shot(B, '4-confirm');
    await click(B, b.bottom); await shot(B, '5-kept-playing'); // KEEP PLAYING sits where SURRENDER was
    await openMenu(B); await click(B, b.bottom); await click(B, b.top, 100);
    summary.A = await outcome(A); summary.B = await outcome(B);
    await A.page.waitForTimeout(1000); await shot(A, '6-result'); await shot(B, '6-result');
    summary.ok = summary.A.result === 'Victory' && summary.B.result === 'Defeat' && summary.A.reason === 'surrender' && summary.B.reason === 'surrender' && summary.A.tick === summary.B.tick;
  },
  // AI-429: both sides send their idle workers out for 45 s, so the result page has numbers; both pages must show the same ones with the columns swapped (by eye).
  async stats({ A, B, summary, shot, click, openMenu, outcome }) {
    for (const c of [A, B]) await click(c, ALL_IDLE);
    await A.page.waitForTimeout(45000); await shot(A, '2-working');
    const b = await openMenu(B); await click(B, b.bottom); await click(B, b.top, 100);
    summary.A = await outcome(A); summary.B = await outcome(B);
    await A.page.waitForTimeout(1000); await shot(A, '6-result'); await shot(B, '6-result');
    summary.ok = 'by eye';
  },
  async both({ A, B, summary, shot, click, openMenu, outcome }) {
    const a = await openMenu(A), b = await openMenu(B);
    await click(A, a.bottom); await click(B, b.bottom);
    await Promise.all([A.page.mouse.click(a.top[0], a.top[1]), B.page.mouse.click(b.top[0], b.top[1])]);
    summary.A = await outcome(A); summary.B = await outcome(B);
    await A.page.waitForTimeout(1000); await shot(A, '6-result'); await shot(B, '6-result');
    // the same tick on the server is a draw; if one command arrived a tick earlier that player loses, and both must agree
    summary.ok = summary.A.tick === summary.B.tick && summary.A.reason === 'surrender' && (summary.A.result === 'Draw') === (summary.B.result === 'Draw');
  },
  async leave({ A, B, summary, shot, outcome }) {
    await B.page.close();
    summary.A = await outcome(A); await A.page.waitForTimeout(1000); await shot(A, '6-result');
    summary.ok = summary.A.result === 'Victory' && summary.A.reason === 'opponent_left';
  },
  async offline({ A, B, summary, shot, outcome }) {
    await B.ctx.setOffline(true); // note: setOffline may not cut an open WebSocket in every Chromium; then switch off the network by hand
    summary.A = await outcome(A); summary.B = await outcome(B);
    await A.page.waitForTimeout(1000); await shot(A, '6-result'); await shot(B, '6-result');
    summary.ok = summary.A.reason === 'opponent_left' && summary.B.reason === 'connection_lost';
  },
  async fog({ A, B, summary, step, shot, click }) {
    // AI-251: each side must show black unexplored land, no enemy before scouting (land and minimap), and the enemy once its own army walks over.
    for (const c of [A, B]) { await shot(c, 'fog-1-before'); await click(c, MINIMAP); await shot(c, 'fog-2-overview-or-jump'); }
    await click(A, ARMY); await click(A, MOVE); await click(A, [VW - 40, 260]); // send A's army toward the far corner
    for (let i = 1; i <= 6; i++) { await A.page.waitForTimeout(10000); await shot(A, `fog-3-scout-${i * 10}s`); await shot(B, `fog-3-other-${i * 10}s`); }
    step('check by eye: B sees A\'s soldiers only inside B\'s sight, A sees B\'s base only once reached, and each minimap agrees; concealed Elves only with a detector');
    summary.ok = 'by eye';
    summary.ground = GROUND;
  },
};

const browser = await chromium.launch({ headless: true });
for (const [name, run] of Object.entries(scenarios)) if (!only || name === only) await match(browser, name, run);
await browser.close();
