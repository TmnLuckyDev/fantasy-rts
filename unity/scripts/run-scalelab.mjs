#!/usr/bin/env node
// AI-151 desktop-browser ladder driver (diagnosis only; never a phone result).
// Opens the lab with ?auto=1&autosend=1 for each size, waits for the POST /scalelab/report, and prints a summary row.
// Usage: node unity/scripts/run-scalelab.mjs [url=http://127.0.0.1:4210/] [--sizes 64,200,500,1000] [--ticks 3600] [--repeats 1]
//        [--viewport 412x915] [--dpr 2] [--gpu] [--shots dir] [--extra "fxhold=1"]
import { chromium } from 'playwright';
import { mkdir, writeFile } from 'node:fs/promises';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({
  allowPositionals: true,
  options: {
    sizes: { type: 'string', default: '64,200,500,1000' }, ticks: { type: 'string', default: '3600' }, repeats: { type: 'string', default: '1' },
    viewport: { type: 'string', default: '412x915' }, dpr: { type: 'string', default: '2' }, gpu: { type: 'boolean' }, shots: { type: 'string' },
    extra: { type: 'string', default: '' }, seed: { type: 'string', default: '150' }, at: { type: 'string' },
  },
});
const base = positionals[0] ?? 'http://127.0.0.1:4210/';
const [vw, vh] = values.viewport.split('x').map(Number);
const ticks = Number(values.ticks);
const args = values.gpu ? ['--use-angle=d3d11', '--enable-gpu', '--ignore-gpu-blocklist', '--enable-unsafe-webgpu'] : [];
const browser = await chromium.launch({ headless: true, args });
if (values.shots) await mkdir(values.shots, { recursive: true });
const rows = [];
for (let rep = 0; rep < Number(values.repeats); rep++) {
  for (const size of values.sizes.split(',').map(Number)) {
    const context = await browser.newContext({ viewport: { width: vw, height: vh }, deviceScaleFactor: Number(values.dpr) });
    const page = await context.newPage();
    const errors = [];
    page.on('pageerror', e => errors.push(String(e)));
    page.on('console', m => { if (m.type() === 'error' || /Exception|AI151_/.test(m.text())) errors.push(`${m.type()}: ${m.text()}`); });
    const url = `${base}?size=${size}&seed=${values.seed}&ticks=${ticks}&auto=1&autosend=1&layer=desktop-browser${values.extra ? '&' + values.extra : ''}`;
    const started = Date.now();
    const posted = page.waitForResponse(r => r.url().includes('/scalelab/report') && r.request().method() === 'POST', { timeout: (ticks / 20) * 1000 * 4 + 120000 });
    await page.goto(url, { timeout: 60000 });
    if (values.shots) {
      // --at: seconds after load (load + 2 s warm-up is about 8 s on desktop); default two shots.
      const ats = values.at ? values.at.split(',').map(Number) : [Math.min(25, ticks / 40) + 8, ticks / 20 * 0.6 + 8];
      for (const at of ats) {
        await page.waitForTimeout(Math.max(500, at * 1000 - (Date.now() - started)));
        await page.screenshot({ path: `${values.shots}/L${size}-r${rep}-t${Math.round(at)}s.png` });
      }
    }
    const response = await posted;
    const body = JSON.parse(response.request().postData());
    const saved = await response.text();
    const w = body.windows ?? [];
    const sim = w.length ? Math.max(...w.map(x => x.simP95Ms)) : 0;
    const row = {
      size, rep, saved, gpu: body.browser?.gpu, p50: body.overall.p50, p95: body.overall.p95, p99: body.overall.p99, max: body.overall.max,
      simP95: sim, prepP95: w.length ? Math.max(...w.map(x => x.prepP95Ms)) : 0, B: body.B, draws: body.draws ?? null, instances: body.instances ?? null,
      hashes: (body.hashes ?? []).map(h => h.join(':')).join(' '), rafMedian: body.browser?.rafMedianMs, errors: errors.filter(e => !/AI151_/.test(e)),
      windows: w.map(x => `${x.name.split(' ')[0]} p95=${x.p95} p99=${x.p99} max=${x.max} sim=${x.simMeanMs}/${x.simP95Ms} vis=${x.minVisible} eng=${x.maxEngaged} dens=${x.densityValid} tick=${x.tickStable}`),
    };
    rows.push(row);
    console.log(JSON.stringify(row));
    await context.close();
  }
}
await browser.close();
if (values.shots) await writeFile(`${values.shots}/summary.json`, JSON.stringify(rows, null, 1));
