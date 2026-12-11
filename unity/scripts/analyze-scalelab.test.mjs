// AI-151: hand-computed fixture for analyze-scalelab.mjs (node --test unity/scripts/analyze-scalelab.test.mjs).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { analyze, decodeIntervals, minimumFor, nearestRank } from './analyze-scalelab.mjs';

const encode = ms => { const b = Buffer.alloc(ms.length * 2); ms.forEach((v, i) => b.writeUInt16LE(Math.round(v * 10), i * 2)); return b.toString('base64'); };

test('nearest rank matches AI-024 1.4 by hand', () => {
  // 20 values 1..20: p95 = rank ceil(19) = 19, p99 = rank ceil(19.8) = 20, p50 = rank 10 = 10.
  const v = Array.from({ length: 20 }, (_, i) => i + 1);
  assert.equal(nearestRank(v, 95), 19);
  assert.equal(nearestRank(v, 99), 20);
  assert.equal(nearestRank(v, 50), 10);
});

test('intervals decode from uint16 0.1 ms base64', () => {
  assert.deepEqual(decodeIntervals(encode([16.7, 33.4, 0.1])), [16.7, 33.4, 0.1]);
});

test('window verdict: MID passes, HIGH fails, density and tick checks by hand', () => {
  // 10 s of frames: 95 frames at 33.3 ms and 5 frames at 40.0 ms -> 3.3335 s... use exact numbers instead:
  // 300 frames: 285 x 30.0 ms, 15 x 40.0 ms = 8.55 + 0.6 = 9.15 s. p95 = rank 285 = 30.0; p99 = rank 297 = 40.0; max 40.0.
  const iv = [...Array(285).fill(30), ...Array(15).fill(40)];
  const ticks = 183; // 20 * 9.15 = 183 expected, tolerance max(floor(1.83), 2) = 2
  const report = {
    size: 64, seed: 150, layer: 'phone-browser', hiddenEvents: 0,
    windows: [{ name: 'W1 HOLD', startTick: 0, endTick: ticks, intervalsB64: encode(iv) }],
    seconds: { tick: [20, 40, 60, 80, 100, 120, 140, 160, 180], visible: [64, 64, 64, 64, 64, 64, 64, 63, 64], engaged: Array(9).fill(0) },
  };
  const r = analyze(report);
  const w = r.windows[0];
  assert.equal(w.p95, 30); assert.equal(w.p99, 40); assert.equal(w.max, 40);
  assert.equal(w.tickStable, true);
  // 8 of 9 seconds meet visible = N; ceil(0.8 * 9) = 8 -> valid.
  assert.equal(w.secondsOk, 8); assert.equal(w.densityValid, true);
  assert.equal(r.verdict.MID, 'pass');   // 30 <= 35, 40 <= 50, 40 <= 100
  assert.equal(r.verdict.HIGH, 'fail');  // 30 > 18
  assert.equal(r.label, 'browser-on-phone, not native');
});

test('a hidden-tab interval or low density makes the run invalid, never a pass', () => {
  const report = {
    size: 200, layer: 'desktop-browser', hiddenEvents: 1,
    windows: [{ name: 'W3 CLASH', startTick: 0, endTick: 40, intervalsB64: encode(Array(120).fill(16.7)) }],
    seconds: { tick: [20, 40], visible: [200, 200], engaged: [10, 10] },
  };
  const r = analyze(report);
  assert.equal(r.windows[0].densityValid, false); // engaged 10 < 50
  assert.equal(r.verdict.MID, 'invalid');
  assert.match(r.label, /diagnosis only/);
});

test('F1 (a): the respawn pool counts, visible must stay at 0.80 N and equal alive', () => {
  // L1000 W3 as measured: alive 889 (88.9 %), pool 111, engaged 352. Passes: 889 + 111 = 1000 >= 950, visible 889 >= 800.
  assert.equal(minimumFor('W3 CLASH', 1000, 889, 352, 889, 111), true);
  // The pool defaults to N - alive when the export has no pending field.
  assert.equal(minimumFor('W2 ADVANCE', 1000, 889, 0, 889), true);
  // W1 is unchanged and W3 still needs engaged >= 0.25 N.
  assert.equal(minimumFor('W1 HOLD', 64, 63, 0, 63, 1), false);
  assert.equal(minimumFor('W3 CLASH', 1000, 889, 200, 889, 111), false);
});

test('F1 (a): a collapse below 0.80 N, or a culled living unit, fails', () => {
  assert.equal(minimumFor('W3 CLASH', 1000, 700, 400, 700, 300), false); // visible < 0.80 N: the pool does not mask it
  assert.equal(minimumFor('W2 ADVANCE', 1000, 880, 0, 889, 111), false); // visible != alive: culling hid a living unit
  assert.equal(minimumFor('W4 RETREAT', 1000, 890, 0, 890, 40), false); // alive + pool = 930 < 0.95 N
});

test('F1 (a): an export without alive falls back to the old visible rule, never a free pass', () => {
  assert.equal(minimumFor('W3 CLASH', 1000, 889, 352), false);
  assert.equal(minimumFor('W3 CLASH', 1000, 960, 352), true);
});
