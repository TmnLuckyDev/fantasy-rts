#!/usr/bin/env node
// AI-302b phase 2: frame time, draw calls and texture memory of the 40-Footman fight (D20 fixture with ?foot=1), atlas art OFF vs ON.
//   node unity/scripts/measure-atlas-art.mjs http://127.0.0.1:4256/ out-dir [--seconds 30] [--warm 20] [--dpr 1] [--zoom 0]
// Runs the same URL twice (with art=classic and as the plain painted default, AI-402) in headless Chromium 412x915 touch. Software GL: read the ratio, not the milliseconds.
import { chromium } from 'playwright';
import { mkdirSync, writeFileSync } from 'node:fs';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { seconds: { type: 'string' }, warm: { type: 'string' }, dpr: { type: 'string' }, order: { type: 'string' } } });
const [base, out] = positionals;
mkdirSync(out, { recursive: true });
const seconds = Number(values.seconds ?? 30), warm = Number(values.warm ?? 20), dpr = Number(values.dpr ?? 1);
const q = (extra) => `${base}?d20=1&foot=1&artstats=1${extra}`;

async function run(label, url) {
  const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: dpr, hasTouch: true, isMobile: true });
  const page = await context.newPage();
  const logs = [];
  page.on('console', m => { const t = m.text(); if (t.includes('AI302B') || t.includes('AI025 M')) logs.push(t); });
  await page.addInitScript(() => {
    window.__m = { frames: [], draws: [], cur: 0, lastT: 0, on: false };
    for (const proto of [WebGL2RenderingContext.prototype, WebGLRenderingContext.prototype])
      for (const fn of ['drawElements', 'drawArrays', 'drawElementsInstanced', 'drawArraysInstanced', 'drawRangeElements']) {
        const orig = proto[fn]; if (!orig) continue;
        proto[fn] = function (...a) { window.__m.cur++; return orig.apply(this, a); };
      }
    const raf = window.requestAnimationFrame.bind(window);
    window.requestAnimationFrame = cb => raf(t => {
      const m = window.__m;
      // Unity renders at 30 fps on a 60 Hz rAF: only callbacks that issued draw calls count as frames; the interval is render to render.
      if (m.cur > 0) { if (m.on && m.lastT) { m.frames.push(t - m.lastT); m.draws.push(m.cur); } m.lastT = t; }
      m.cur = 0; cb(t);
    });
    // WebGL texture bytes uploaded (RGBA8 estimate) and JS heap, for the wire and memory notes.
    window.__tex = 0;
    for (const proto of [WebGL2RenderingContext.prototype]) for (const fn of ['texImage2D', 'texStorage2D']) {
      const orig = proto[fn]; proto[fn] = function (...a) { try { const w = fn === 'texStorage2D' ? a[3] : a[3], h = fn === 'texStorage2D' ? a[4] : a[4]; if (typeof w === 'number' && typeof h === 'number') window.__tex += w * h * 4; } catch {} return orig.apply(this, a); };
    }
  });
  const t0 = Date.now();
  await page.goto(url, { timeout: 60000 });
  await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 90000 });
  const loadMs = Date.now() - t0;
  await page.waitForTimeout(warm * 1000);
  await page.evaluate(() => { window.__m.on = true; });
  await page.waitForTimeout(seconds * 1000);
  const r = await page.evaluate(() => { window.__m.on = false; return { frames: window.__m.frames, draws: window.__m.draws, heap: performance.memory ? performance.memory.usedJSHeapSize : -1, tex: window.__tex }; });
  await page.screenshot({ path: `${out}/${label}-fight40.png` });
  await browser.close();
  const s = [...r.frames].sort((a, b) => a - b), d = [...r.draws].sort((a, b) => a - b);
  const pct = (a, p) => a[Math.min(a.length - 1, Math.floor(a.length * p))];
  const res = { label, url, loadMs, frames: s.length, medianMs: pct(s, .5), p95Ms: pct(s, .95), maxMs: s[s.length - 1], drawMedian: pct(d, .5), drawP95: pct(d, .95), drawMax: d[d.length - 1], jsHeap: r.heap, glTexUploadBytes: r.tex, stats: logs.filter(l => l.includes('AI302B')).slice(-3) };
  console.log(JSON.stringify(res));
  return res;
}

const order = (values.order ?? 'off,on').split(',');
const results = [];
for (const o of order) results.push(await run(o, q(o === 'on' ? '' : '&art=classic')));
writeFileSync(`${out}/measure-${Date.now()}.json`, JSON.stringify(results, null, 1));
