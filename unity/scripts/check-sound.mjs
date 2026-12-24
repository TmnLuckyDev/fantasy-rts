#!/usr/bin/env node
// AI-054: does the Web build make sound? Counts AudioBufferSourceNode starts (with their length, which names the cue) and reads
// the audio context state before and after the first tap. It cannot judge how anything sounds.
//   node unity/scripts/check-sound.mjs http://127.0.0.1:4292/ out-dir
import { chromium } from 'playwright';
import { mkdirSync } from 'node:fs';
import { geo } from './menu-geometry.mjs';

const [base, out] = process.argv.slice(2);
mkdirSync(out, { recursive: true });
const browser = await chromium.launch({ headless: true, args: ['--autoplay-policy=user-gesture-required', '--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const context = await browser.newContext({ viewport: { width: 412, height: 915 }, deviceScaleFactor: 1, hasTouch: true, isMobile: true });
const page = await context.newPage();
await page.addInitScript(() => {
  window.__audio = { contexts: [], starts: [] };
  const Real = window.AudioContext;
  window.AudioContext = class extends Real { constructor(o) { super(o); window.__audio.contexts.push(this); } };
  const start = AudioBufferSourceNode.prototype.start;
  AudioBufferSourceNode.prototype.start = function (...a) {
    if (this.buffer && this.buffer.duration > 0.02) window.__audio.starts.push({ at: performance.now(), sec: +this.buffer.duration.toFixed(2), state: this.context.state });
    return start.apply(this, a);
  };
});
page.on('console', m => { if (/error|exception|AI054|AI023_(ORDER|SELECT|REJECT)/i.test(m.type() + m.text()) && !/ReadPixels|persistentDataPath/.test(m.text())) console.log('page:', m.text().split('\n')[0].slice(0, 160)); });
const state = () => page.evaluate(() => window.__audio.contexts.map(c => c.state).join(',') || 'none');
let seen = 0;
const step = async (label, wait = 1500) => {
  await page.waitForTimeout(wait);
  const all = await page.evaluate(() => window.__audio.starts);
  console.log(`${label}: context=${await state()} starts=${all.length} new=[${all.slice(seen).map(s => s.sec).join(' ')}]`);
  seen = all.length;
  await page.screenshot({ path: `${out}/${label.replace(/\W+/g, '-')}.png` });
};
const tap = async (x, y) => { await page.touchscreen.tap(x, y); };
await page.goto(base, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 120000 });
await step('loaded', 5000);
const g = geo(412, 915);
const script = JSON.parse(process.env.STEPS ?? 'null');
if (script) for (const [label, x, y, wait] of script) { if (x >= 0) await tap(x, y); await step(label, wait ?? 1500); }
else { await tap(...g.noSave.play); await step('play', 3000); }
await browser.close();
