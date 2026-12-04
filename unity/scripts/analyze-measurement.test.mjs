// Run: node --test unity/scripts/analyze-measurement.test.mjs
// The hand fixture's numbers are computed by hand in the comments, not by the script under test.
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { spawnSync } from 'node:child_process';
import { mkdtempSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { analyze, InputError, nearestRank, splitLaunches } from './analyze-measurement.mjs';

const SCRIPT = fileURLToPath(new URL('./analyze-measurement.mjs', import.meta.url));
const cli = (...args) => spawnSync(process.execPath, [SCRIPT, ...args], { encoding: 'utf8' });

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

// Minimal one-window log: frames of 33.3 ms for 2 s, 40 ticks.
const mini = (launch, extra = '') => `AI025 M LAUNCH mono_ns=0 boot_ns=-1 tick=0 launch=${launch}
AI025 M WINDOW_START mono_ns=1000000000 boot_ns=-1 tick=20
${extra}AI025 F prev_ns=1000000000 at_ns=2000000000 tick=40 us=${Array(30).fill(33300).join(',')}
AI025 M WINDOW_END mono_ns=3000000000 boot_ns=-1 tick=60
`;

test('two launches are split on LAUNCH and only one is analyzed (M-1)', () => {
  // Launch 2 restarts mono_ns at 0; mixing it into launch 1 would pair a launch-1 start with a launch-2 end.
  const both = mini(111) + mini(222).replace('tick=60', 'tick=70');
  assert.equal(splitLaunches(both).length, 2);
  const last = analyze(both, {});
  assert.deepEqual([last.launches, last.launchAnalyzed, last.windows.length], [2, 2, 1]);
  assert.equal(last.windows[0].endTick, 70);
  assert.match(last.notes.join(), /2 launches/);
  assert.equal(analyze(both, { launch: 1 }).windows[0].endTick, 60);
  assert.throws(() => analyze(both, { launch: 3 }), InputError);
});

test('the same launch seen through file and console is one launch', () => {
  assert.equal(analyze([mini(111), mini(111)], {}).launches, 1);
});

test('lost taps and extra orders are reported separately and both fail (M-2)', () => {
  const taps = n => Array.from({ length: n }, (_, i) => `AI025 I mono_ns=${1500000000 + i} tick=30 kind=world accepted=1 order=Move unit=1\n`).join('');
  const base = { touch: true };
  const ok = analyze(mini(1, taps(3)), { ...base, expectedIntents: 3 });
  assert.deepEqual([ok.intents.lost, ok.intents.extra, ok.intents.pass], [0, 0, true]);
  const lost = analyze(mini(1, taps(2)), { ...base, expectedIntents: 3 });
  assert.deepEqual([lost.intents.lost, lost.intents.extra, lost.intents.pass, lost.verdict], [1, 0, false, 'FAIL']);
  const extra = analyze(mini(1, taps(5)), { ...base, expectedIntents: 3 });
  assert.deepEqual([extra.intents.lost, extra.intents.extra, extra.intents.pass], [0, 2, false]);
});

test('touch runs need a valid --expected-intents; unknown scene is rejected', () => {
  assert.throws(() => analyze(mini(1), { touch: true }), InputError);
  for (const bad of [NaN, -1, 1.5]) assert.throws(() => analyze(mini(1), { touch: true, expectedIntents: bad }), InputError);
  assert.throws(() => analyze(mini(1), { scene: 'd2O' }), InputError);
  analyze(mini(1), {}); // non-touch runs do not need the count
});

test('CLI exits 2 for unusable input and keeps 1 for a genuine FAIL (L-2)', () => {
  const dir = mkdtempSync(join(tmpdir(), 'ai047-'));
  const log = join(dir, 'run.log');
  writeFileSync(log, mini(1));
  const handLog = fileURLToPath(new URL('./fixtures/measurement-hand.log', import.meta.url));
  const badFrames = join(dir, 'bad.json'); writeFileSync(badFrames, '[1,2');
  const nanFrames = join(dir, 'nan.txt'); writeFileSync(nanFrames, '1 2 x');
  const cases = [
    [[join(dir, 'missing.log')], 2], [[log, '--scene', 'zz'], 2], [[log, '--source', 'device', '--frames', badFrames], 2],
    [[log, '--source', 'device', '--frames', nanFrames], 2], [[log, '--source', 'device', '--frames', join(dir, 'none')], 2],
    [[log, '--touch'], 2], [[log, '--touch', '--expected-intents', 'NaN'], 2], [[log, '--expected-intents'], 2], [[log, '--bogus'], 2],
    [[], 2], [[handLog, '--scene', 'd20', '--expected-intents', '3'], 1],
  ];
  for (const [args, code] of cases) assert.equal(cli(...args).status, code, args.join(' '));
});

test('a frame spanning a closed pause is excluded, and a window overlapping BACKGROUND is invalid (L-4)', () => {
  const L = [
    'AI025 M PAUSE mono_ns=2000000000 boot_ns=-1 tick=40',
    'AI025 M RESUME mono_ns=3000000000 boot_ns=-1 tick=40',
    'AI025 M WINDOW_START mono_ns=5000000000 boot_ns=-1 tick=60',
    // first interval ends at 5.1 s but began at 1.0 s (4.1 s), spanning the 2-3 s pause: dropped; the other two are kept.
    'AI025 F prev_ns=1000000000 at_ns=5200000000 tick=62 us=4100000,33300,66700',
    'AI025 M WINDOW_END mono_ns=6000000000 boot_ns=-1 tick=80',
  ].join('\n');
  const r = analyze(L, {});
  assert.equal(r.windows[0].frames.excludedSpanning, 1);
  assert.equal(r.windows[0].frames.n, 2);
  assert.equal(r.pauseHolds[0].pass, true);
  const bg = analyze(L.replace('AI025 M WINDOW_START', 'AI025 M BACKGROUND mono_ns=4000000000 boot_ns=-1 tick=50\nAI025 M FOREGROUND mono_ns=5500000000 boot_ns=-1 tick=50\nAI025 M WINDOW_START'), {});
  assert.match(bg.windows[0].invalidReasons.join(), /BACKGROUND/);
  assert.equal(bg.verdict, 'INVALID');
  const bgBefore = analyze(L.replace('AI025 M WINDOW_START', 'AI025 M BACKGROUND mono_ns=3500000000 boot_ns=-1 tick=40\nAI025 M FOREGROUND mono_ns=4000000000 boot_ns=-1 tick=40\nAI025 M WINDOW_START'), {});
  assert.equal(bgBefore.windows[0].invalidReasons.length, 0);
  // A pause during which ticks advanced is a failed hold.
  assert.equal(analyze(L.replace('tick=40\nAI025 M WINDOW', 'tick=41\nAI025 M WINDOW'), {}).pauseHolds[0].pass, false);
});

test('multiple windows pair each start with its own end; an unclosed window is invalid', () => {
  const W = (a, b, ta, tb) => `AI025 M WINDOW_START mono_ns=${a}e9 boot_ns=-1 tick=${ta}\nAI025 F prev_ns=${a}e9 at_ns=${b}e9 tick=${tb} us=33300,33300\nAI025 M WINDOW_END mono_ns=${b}e9 boot_ns=-1 tick=${tb}\n`;
  const r = analyze(W(1, 3, 20, 60) + W(5, 8, 100, 160), {});
  assert.deepEqual(r.windows.map(w => [w.startTick, w.endTick]), [[20, 60], [100, 160]]);
  const open = analyze(W(1, 3, 20, 60) + 'AI025 M WINDOW_START mono_ns=5000000000 boot_ns=-1 tick=100\n', {});
  assert.equal(open.windows[0].endTick, 60);
  assert.equal(open.windows[1].endTick, null);
  assert.equal(open.verdict, 'INVALID');
});
