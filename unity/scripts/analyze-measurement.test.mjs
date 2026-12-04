// Run: node --test unity/scripts/analyze-measurement.test.mjs
// The hand fixture's numbers are computed by hand in the comments, not by the script under test.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { analyze, nearestRank } from './analyze-measurement.mjs';

const hand = readFileSync(new URL('./fixtures/measurement-hand.log', import.meta.url), 'utf8');

test('nearest rank', () => {
  const v = Array.from({ length: 20 }, (_, i) => i + 1);
  assert.equal(nearestRank(v, 50), 10);
  assert.equal(nearestRank(v, 95), 19);
  assert.equal(nearestRank(v, 99), 20); // ceil(19.8)
  assert.equal(nearestRank(v, 100), 20);
  assert.equal(nearestRank([5], 50), 5);
  assert.equal(nearestRank([], 50), null);
});

test('hand-computed D20 window', () => {
  // 20 frames: 10 x 33.3, 5 x 33.4, 3 x 36.7, 1 x 50.0, 1 x 100.0 ms. N=20: p50 rank 10, p95 rank 19, p99 and worst rank 20.
  // Ticks: 300-100 = 200 over T=10 s; tolerance max(floor(2),2)=2, so 198..202 passes. Density: 8 of 10 seconds meet 20/10 = 80 %, valid.
  const r = analyze(hand, { scene: 'd20', source: 'browser', expectedIntents: 3 });
  const w = r.windows[0];
  assert.equal(r.windows.length, 1);
  assert.equal(w.valid, true);
  assert.deepEqual([w.frames.n, w.frames.p50, w.frames.p95, w.frames.p99, w.frames.worst], [20, 33.3, 50.0, 100.0, 100.0]);
  assert.deepEqual(w.frames.checks, { p50: true, p95: false, p99: false, worst: true }); // worst equal to threshold passes
  assert.equal(w.ticks.deltaTick, 200);
  assert.equal(w.ticks.pass, true);
  assert.equal(w.density.meeting, 8);
  assert.equal(w.density.valid, true);
  assert.equal(w.pass, false);
  assert.deepEqual(r.pauseHolds.map(p => p.pass), [true]);
  assert.deepEqual([r.intents.world, r.intents.unintended, r.intents.pass], [4, 1, false]);
  assert.equal(r.verdict, 'FAIL');
});

test('density below 80 percent is invalid, not failed', () => {
  const r = analyze(hand, { scene: 'd20', density: { visible: 26, engaged: 10 } });
  assert.equal(r.windows[0].density.meeting, 0);
  assert.equal(r.verdict, 'INVALID');
});

function synthetic({ seconds, windowTicks, sliceTicks, pause }) {
  const L = ['AI025 M WINDOW_START mono_ns=0 boot_ns=-1 tick=0'];
  for (let s = 1; s <= seconds; s += 1) {
    const tick = Math.round(s * windowTicks / seconds);
    const sliceAdjust = sliceTicks && s >= 60 ? sliceTicks - 1200 : 0; // inject lag into the first minute only
    L.push(`AI025 F prev_ns=${(s - 1) * 1e9} at_ns=${s * 1e9} tick=${tick + sliceAdjust} us=33300,33300`);
  }
  if (pause) L.push(`AI025 M PAUSE mono_ns=${seconds * 5e8} boot_ns=-1 tick=1`);
  L.push(`AI025 M WINDOW_END mono_ns=${seconds * 1e9} boot_ns=-1 tick=${windowTicks + (sliceTicks ? sliceTicks - 1200 : 0)}`);
  return L.join('\n');
}

test('tick tolerance at 300 s is 5940..6060', () => {
  for (const [ticks, ok] of [[6000, true], [6060, true], [5940, true], [6061, false], [5939, false]]) {
    const r = analyze(synthetic({ seconds: 300, windowTicks: ticks }), {});
    assert.equal(r.windows[0].ticks.tolerance, 60);
    assert.equal(r.windows[0].ticks.deltaTick === ticks && r.windows[0].ticks.pass, ok, 'ticks ' + ticks);
  }
});

test('60 s sub-windows catch growing lag and a pause inside a window invalidates it', () => {
  const lag = analyze(synthetic({ seconds: 300, windowTicks: 6000, sliceTicks: 1180 }), {});
  assert.equal(lag.windows[0].ticks.subWindows.length, 5);
  assert.equal(lag.windows[0].ticks.deltaTick, 5980); // the whole window is within 5940..6060 ...
  assert.deepEqual(lag.windows[0].ticks.subWindows.map(s => s.pass), [false, true, true, true, true]); // ... but minute 1 ran 1180 < 1188
  assert.equal(lag.verdict, 'FAIL');
  const paused = analyze(synthetic({ seconds: 300, windowTicks: 6000, pause: true }), {});
  assert.match(paused.windows[0].invalidReasons.join(), /PAUSE/);
  assert.equal(paused.verdict, 'INVALID');
});

test('device source quantizes to the display period', () => {
  const presents = [0, 16.667e6, 50.0e6, 83.3e6, 133.3e6, 183.3e6];
  const log = 'AI025 M WINDOW_START mono_ns=0 boot_ns=0 tick=0\nAI025 M WINDOW_END mono_ns=200000000 boot_ns=200000000 tick=4\n';
  const r = analyze(log, { source: 'device', presents, periodMs: 16.667 });
  // intervals 16.667, 33.333, 33.3, 50.0, 50.0 ms quantize to 1, 2, 2, 3, 3 display periods; worst 3 x 16.667 = 50.001 ms <= 100.
  assert.equal(r.windows[0].frames.n, 5);
  assert.equal(r.windows[0].frames.checks.worst, true);
});
