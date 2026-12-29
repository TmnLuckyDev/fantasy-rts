// AI-272 coordinator gate for a Web build with online play configured.
// node unity/scripts/two-clients-rematch.mjs <url> [rematch|cancel|leave|both|twice|sheet]
// Two browser contexts at 360x640 and 412x915. Output: .tmp/ai-272-live/.
import { chromium } from 'playwright';
import fs from 'node:fs';
import assert from 'node:assert/strict';
import { geo } from './menu-geometry.mjs';

const url = process.argv[2];
if (!url) throw new Error('Supply the AI-272 Web build URL.');
const only = process.argv[3];
const out = '.tmp/ai-272-live';
fs.mkdirSync(out, { recursive: true });
const MENU = [37, 30];
const noise = /ReadPixels|persistentDataPath|GLES|EXT_|GL_|Physics::|OPENGL|Input Manager|UnloadTime|Audio context|WebGL: INVALID|GPU stall|Game does not exist/; // the last one: the guest of a rematch asks for the new room before it exists and tries again

async function match(browser, name, run) {
  const mk = async side => {
    const viewport = side === 'A' ? { width: 360, height: 640 } : { width: 412, height: 915 };
    const ctx = await browser.newContext({ viewport, deviceScaleFactor: 1, hasTouch: true });
    await ctx.addInitScript(() => {
      Object.defineProperty(navigator, 'share', { value: undefined });
      Object.defineProperty(navigator, 'clipboard', {
        value: { writeText: async text => { window.__testRoomInvite = text; } }
      });
    });
    const page = await ctx.newPage(), logs = [];
    page.on('console', m => logs.push({ type: m.type(), text: m.text() }));
    page.on('pageerror', e => logs.push({ type: 'pageerror', text: String(e) }));
    return { side, ctx, page, logs, geometry: geo(viewport.width, viewport.height) };
  };
  const A = await mk('A'), B = await mk('B'), summary = { scenario: name, steps: [] };
  const step = s => { summary.steps.push(s); console.log(name + ': ' + s); };
  const find = (c, re, since = 0) => { for (const l of c.logs.slice(since)) { const m = re.exec(l.text); if (m) return m; } return null; };
  const waitFor = async (c, re, ms, what, since = 0) => {
    const end = Date.now() + ms;
    while (Date.now() < end) { const m = find(c, re, since); if (m) return m; await c.page.waitForTimeout(200); }
    throw new Error(c.side + ' timed out waiting for ' + what);
  };
  const shot = (c, n) => c.page.screenshot({ path: `${out}/${name}-${c.side}-${n}.png` });
  const click = async (c, p, wait = 700) => { await c.page.mouse.click(p[0], p[1]); await c.page.waitForTimeout(wait); };
  const openMenu = async c => {
    // The game logs the button places once per page, so an earlier line still counts in a later round.
    await click(c, MENU, 900);
    const m = await waitFor(c, /AI270_MENU_UI top=(\d+),(\d+) bottom=(\d+),(\d+)/, 10000, 'the menu');
    return { top: [+m[1], +m[2]], bottom: [+m[3], +m[4]] };
  };
  const outcome = (c, since) => waitFor(c, /AI270_OUTCOME result=(\w+) reason=(\w+) tick=(\d+)/, 40000, 'the outcome', since).then(m => ({ result: m[1], reason: m[2], tick: +m[3] }));
  try {
    for (const c of [A, B]) await c.page.goto(url);
    for (const c of [A, B]) await c.page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 120000 });
    await A.page.waitForTimeout(4000);
    await click(A, A.geometry.noSave.online); await click(A, A.geometry.online.menu.create);
    await waitFor(A, /AI253A_ROOM joined/, 60000, 'A in the room');
    await click(A, A.geometry.online.room.copy);
    const copied = await A.page.waitForFunction(() => window.__testRoomInvite);
    const code = new URL(await copied.jsonValue()).hash.match(/^#room=([A-HJ-KM-NP-Z2-9]{5})$/)?.[1];
    if (!code) throw new Error('The host did not copy a valid room invite.');
    await click(B, B.geometry.noSave.online); await click(B, B.geometry.online.menu.join);
    for (const ch of code) await click(B, B.geometry.online.join.keys[ch], 250);
    await click(B, B.geometry.online.join.go);
    for (const c of [A, B]) await waitFor(c, /AI253A_ROOM_PHASE phase=Lobby/, 60000, 'two players');
    await click(A, A.geometry.online.room.ready, 1500); await click(B, B.geometry.online.room.ready, 500);
    for (const c of [A, B]) await waitFor(c, /AI253A_LAUNCH slot=\d ok=1/, 60000, 'the launch');
    summary.launch = { A: find(A, /AI253A_LAUNCH .*/)[0], B: find(B, /AI253A_LAUNCH .*/)[0] };
    step('both players joined through one room code');
    await run({ A, B, summary, shot, click, openMenu, outcome, waitFor });
    summary.ok = true;
  } catch (e) { summary.ok = false; summary.error = String(e); step('ERROR ' + e); try { await shot(A, 'error'); await shot(B, 'error'); } catch {} }
  for (const c of [A, B]) {
    summary['errors' + c.side] = c.logs.filter(l => /^(error|pageerror)$/.test(l.type) && !noise.test(l.text)).map(l => l.text.slice(0, 200));
    fs.writeFileSync(`${out}/${name}-${c.side}-console.txt`, c.logs.filter(l => /AI253A|AI270|AI272|error/i.test(l.type + l.text)).map(l => l.type + ' ' + l.text).join('\n'));
    if (summary['errors' + c.side].length) summary.ok = false;
    await c.ctx.close();
  }
  fs.writeFileSync(`${out}/${name}-summary.json`, JSON.stringify(summary, null, 2));
  console.log(JSON.stringify(summary, null, 2));
  return summary.ok;
}

const pair = c => [c.A, c.B];
const matchProbe = /AI272_MATCH round=(\d+) id=(\w+) seed=(\d+) slot=(\d+) race=(\w+) opponent=(\w+) map=([\w-]+) hall=(\d+),(\d+) colour=(\d+) tick=(\d+)/;
const checksumProbe = /AI253A_CHECKSUM slot=(\d+) tick=(\d+) value=(\w+) round=(\d+)/;
const ui = async (ctx, client, state, since) => {
  const re = new RegExp('AI272_RESULT_UI state=' + state + ' action=(\\d+),(\\d+) menu=(\\d+),(\\d+)');
  const m = await ctx.waitFor(client, re, 20000, 'result UI ' + state, since);
  return { action: [+m[1], +m[2]], menu: [+m[3], +m[4]] };
};

async function verifyRound(ctx, round) {
  const clients = pair(ctx);
  const pattern = new RegExp(matchProbe.source.replace('round=(\\d+)', 'round=(' + round + ')'));
  const opening = await Promise.all(clients.map(async c => {
    const m = await ctx.waitFor(c, pattern, 60000, 'opening of round ' + round);
    return { id: m[2], seed: +m[3], slot: +m[4], race: m[5], opponent: m[6], map: m[7], hall: [+m[8], +m[9]], colour: +m[10], tick: +m[11] };
  }));
  const [a, b] = opening;
  assert.equal(a.id, b.id);
  assert.equal(a.seed, b.seed);
  assert.equal(a.race, b.opponent);
  assert.equal(b.race, a.opponent);
  assert.equal(a.map, b.map);
  assert.equal(a.slot + b.slot, 1);
  assert.notDeepEqual(a.hall, b.hall);
  assert.notEqual(a.colour, b.colour);
  assert.ok(opening.every(m => m.tick >= 0 && m.tick < 120), 'open near the beginning of the match');

  const earlier = ctx.summary.rounds ?? [];
  assert.ok(earlier.every(r => r.opening[0].id !== a.id), 'each round has its own match identity');
  const prior = earlier[round - 1]?.opening;
  if (prior) {
    for (let i = 0; i < 2; i++) {
      const current = opening[i], own = prior[i], other = prior[1 - i];
      assert.equal(current.slot, other.slot);
      assert.equal(current.race, own.race);
      assert.equal(current.map, own.map);
      assert.deepEqual(current.hall, other.hall);
      assert.equal(current.colour, other.colour);
      assert.notEqual(current.seed, own.seed);
    }
  }

  const sums = c => new Map(c.logs.map(l => checksumProbe.exec(l.text))
    .filter(m => m && +m[4] === round).map(m => [+m[2], m[3]]));
  let common;
  const deadline = Date.now() + 20000;
  do {
    const [aSums, bSums] = clients.map(sums);
    common = [...aSums].filter(([tick]) => bSums.has(tick));
    for (const [tick, value] of common) assert.equal(value, bSums.get(tick), 'round ' + round + ' checksum at tick ' + tick);
    if (common.length >= 2) break;
    await ctx.A.page.waitForTimeout(200);
  } while (Date.now() < deadline);
  assert.ok(common.length >= 2, 'two shared verified checksum ticks');
  assert.ok(common[0][0] <= 180, 'shared checksums begin near the new session start');

  ctx.summary.rounds ??= [];
  ctx.summary.rounds.push({ opening, commonChecksums: Object.fromEntries(common) });
  await Promise.all(clients.map(c => ctx.shot(c, 'round-' + round)));
}

async function endRound(ctx) {
  const since = pair(ctx).map(c => c.logs.length);
  const menu = await ctx.openMenu(ctx.B);
  await ctx.click(ctx.B, menu.bottom);
  await ctx.click(ctx.B, menu.top);
  const results = await Promise.all(pair(ctx).map((c, i) => ctx.outcome(c, since[i])));
  assert.deepEqual(results.map(r => [r.result, r.reason]), [['Victory', 'surrender'], ['Defeat', 'surrender']]);
  assert.equal(results[0].tick, results[1].tick, 'verified outcome tick');
  ctx.summary.rounds.at(-1).results = results;
  return Promise.all(pair(ctx).map((c, i) => ui(ctx, c, 'Ready', since[i])));
}

async function request(ctx, buttons) {
  const since = pair(ctx).map(c => c.logs.length);
  await ctx.click(ctx.A, buttons[0].action);
  const waiting = await ui(ctx, ctx.A, 'Waiting', since[0]);
  const asked = await ui(ctx, ctx.B, 'Requested', since[1]);
  await ctx.shot(ctx.A, 'waiting-' + ctx.summary.rounds.length);
  await ctx.shot(ctx.B, 'requested-' + ctx.summary.rounds.length);
  return { waiting, asked };
}

async function noLaunch(ctx, count) {
  await ctx.A.page.waitForTimeout(5000);
  for (const c of pair(ctx))
    assert.equal(c.logs.filter(l => matchProbe.test(l.text)).length, count, c.side + ' launch count');
}

const scenarios = {
  // AI-441: B has RECRUIT open when A surrenders; the result buttons must still take B's touches.
  async sheet(ctx) {
    const { A, B } = ctx, since = pair(ctx).map(c => c.logs.length);
    await B.page.touchscreen.tap(340, 883); await B.page.waitForTimeout(1200); await ctx.shot(B, 'recruit-open');
    const menu = await ctx.openMenu(A); await ctx.click(A, menu.bottom); await ctx.click(A, menu.top);
    const ready = await ui(ctx, B, 'Ready', since[1]);
    await B.page.waitForTimeout(1500); await ctx.shot(B, 'result');
    await B.page.touchscreen.tap(...ready.action);
    await ui(ctx, B, 'Waiting', since[1]); await ctx.shot(B, 'answered');
  },
  async rematch(ctx) {
    const { asked } = await request(ctx, await endRound(ctx));
    await ctx.click(ctx.B, asked.action);
    await verifyRound(ctx, 1);
    await noLaunch(ctx, 2);
  },
  async cancel(ctx) {
    const { waiting } = await request(ctx, await endRound(ctx));
    const since = pair(ctx).map(c => c.logs.length);
    await ctx.click(ctx.A, waiting.action);
    const [, ready] = await Promise.all(pair(ctx).map((c, i) => ui(ctx, c, 'Ready', since[i])));
    const again = pair(ctx).map(c => c.logs.length);
    await ctx.click(ctx.B, ready.action);
    await ui(ctx, ctx.B, 'Waiting', again[1]);
    await ui(ctx, ctx.A, 'Requested', again[0]);
    await noLaunch(ctx, 1);
  },
  async leave(ctx) {
    const { asked } = await request(ctx, await endRound(ctx));
    const since = ctx.A.logs.length;
    await ctx.click(ctx.B, asked.menu);
    const left = await ui(ctx, ctx.A, 'OpponentLeft', since);
    assert.deepEqual(left.action, [0, 0], 'no rematch or cancel control after opponent leaves');
    await ctx.shot(ctx.A, 'opponent-left');
    await noLaunch(ctx, 1);
  },
  async both(ctx) {
    const buttons = await endRound(ctx);
    await Promise.all(pair(ctx).map((c, i) => c.page.mouse.dblclick(...buttons[i].action)));
    await verifyRound(ctx, 1);
    await noLaunch(ctx, 2);
  },
  async twice(ctx) {
    for (const round of [1, 2]) {
      const { asked } = await request(ctx, await endRound(ctx));
      await ctx.click(ctx.B, asked.action);
      await verifyRound(ctx, round);
    }
    await noLaunch(ctx, 3);
  },
};

if (only && !(only in scenarios)) throw new Error('Unknown scenario ' + only);
const browser = await chromium.launch({ headless: true });
try {
  for (const [name, run] of Object.entries(scenarios)) {
    if (only && name !== only) continue;
    const passed = await match(browser, name, async ctx => { await verifyRound(ctx, 0); await run(ctx); });
    if (!passed) process.exitCode = 1;
  }
} finally {
  await browser.close();
}
