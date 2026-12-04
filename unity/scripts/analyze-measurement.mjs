#!/usr/bin/env node
// AI-025 shared analysis script. Implements docs/team/ai-024-measurement-budget.md sections 1.2 and 1.4 on raw
// AI025 telemetry logs (see unity/Assets/AshAndIron/Runtime/MeasurementTelemetry.cs for the line grammar).
// Playtester and Reviewer run this on the same raw files and keep the JSON.
//
//   node unity/scripts/analyze-measurement.mjs run.log [more.log] [--scene d20|m1|s1|s2|s3]
//        [--source browser|device] [--frames presents.txt] [--period-ms 16.6667]
//        [--expected-intents N] [--label "Unity Web emulated"] [--json out.json]
//
// Exit code: 0 all windows pass, 1 a window fails, 2 invalid run (repeat it) or unusable input.
import { readFileSync, writeFileSync } from 'node:fs';
import { pathToFileURL } from 'node:url';

export const VERSION = 'ai025-analysis-1';
export const THRESHOLDS = { p50: 33.4, p95: 36.7, p99: 50.0, worst: 100.0 };
export const SCENES = { m1: null, d20: { visible: 20, engaged: 10 }, s1: { visible: 32, engaged: 16 }, s2: { visible: 64, engaged: 32 }, s3: { visible: 100, engaged: 60 } };
const TICK_HZ = 20;
const SUBWINDOW_SECONDS = 60;
const VALID_DENSITY_FRACTION = 0.8;

// Nearest rank: sort ascending, p_k is the value at rank ceil(k * N / 100). Worst is rank N.
export function nearestRank(sortedAscending, k) {
  const n = sortedAscending.length;
  if (n === 0) return null;
  const rank = Math.max(1, Math.floor((k * n + 99) / 100));
  return sortedAscending[Math.min(n, rank) - 1];
}

const round1 = value => Math.round(value * 10) / 10;
// Compare on 0.1 ms units so a value equal to the threshold passes.
const atMost = (value, limit) => Math.round(value * 10) <= Math.round(limit * 10);

export function parseLog(text) {
  const seen = new Set();
  const out = { header: {}, markers: [], counts: [], frames: [], intents: [] };
  for (const raw of text.split(/\r?\n/)) {
    const hit = /AI025 ([HMCFI])\b\s*(.*)$/.exec(raw);
    if (!hit) continue;
    const normalized = hit[1] + ' ' + hit[2].trim();
    if (seen.has(normalized)) continue; // the same buffer may arrive via file and console
    seen.add(normalized);
    const tokens = hit[2].trim().split(/\s+/);
    const record = {};
    if (hit[1] === 'M') record.name = tokens.shift();
    for (const token of tokens) {
      const eq = token.indexOf('=');
      if (eq > 0) record[token.slice(0, eq)] = token.slice(eq + 1);
    }
    const num = key => (record[key] === undefined ? NaN : Number(record[key]));
    if (hit[1] === 'H') Object.assign(out.header, record);
    else if (hit[1] === 'M') out.markers.push({ name: record.name, mono: num('mono_ns'), boot: num('boot_ns'), tick: num('tick'), how: record.how, result: record.result });
    else if (hit[1] === 'C') out.counts.push({ mono: num('mono_ns'), tick: num('tick'), aliveH: num('alive_h'), aliveO: num('alive_o'), visible: num('visible'), engaged: num('engaged') });
    else if (hit[1] === 'F') {
      const intervals = (record.us || '').split(',').filter(Boolean).map(Number);
      let end = num('prev_ns');
      intervals.forEach(us => { end += us * 1000; out.frames.push({ end, ms: us / 1000 }); });
      out.frames.samples = out.frames.samples || [];
      out.frames.samples.push({ mono: num('at_ns'), tick: num('tick') });
    } else out.intents.push({ mono: num('mono_ns'), tick: num('tick'), kind: record.kind, accepted: record.accepted === '1' });
  }
  out.markers.sort((a, b) => a.mono - b.mono);
  out.counts.sort((a, b) => a.mono - b.mono);
  out.frames.sort((a, b) => a.end - b.end);
  return out;
}

// Excluded periods: pause, background, load (nested LOAD_START/LOAD_END merge). Returns [{kind, from, to}] in mono ns.
function excludedPeriods(markers, endOfLog) {
  const open = { PAUSE: null, BACKGROUND: null };
  let loadDepth = 0, loadFrom = null;
  const periods = [];
  for (const m of markers) {
    if (m.name === 'PAUSE' || m.name === 'BACKGROUND') open[m.name] = open[m.name] ?? m;
    else if (m.name === 'RESUME' || m.name === 'FOREGROUND') {
      const key = m.name === 'RESUME' ? 'PAUSE' : 'BACKGROUND';
      if (open[key]) { periods.push({ kind: key, from: open[key].mono, to: m.mono, tickFrom: open[key].tick, tickTo: m.tick }); open[key] = null; }
    } else if (m.name === 'LOAD_START') { if (loadDepth++ === 0) loadFrom = m.mono; }
    else if (m.name === 'LOAD_END') { if (--loadDepth === 0) periods.push({ kind: 'LOAD', from: loadFrom, to: m.mono }); loadDepth = Math.max(0, loadDepth); }
  }
  for (const key of Object.keys(open)) if (open[key]) periods.push({ kind: key, from: open[key].mono, to: endOfLog, tickFrom: open[key].tick, tickTo: NaN, open: true });
  if (loadDepth > 0) periods.push({ kind: 'LOAD', from: loadFrom, to: endOfLog });
  return periods;
}

const overlaps = (aFrom, aTo, p) => aFrom < p.to && aTo > p.from;

function quantize(deltaMs, periodMs) { return periodMs * Math.round(deltaMs / periodMs); }

export function analyze(texts, options = {}) {
  const parsed = parseLog(Array.isArray(texts) ? texts.join('\n') : texts);
  const source = options.source || 'browser';
  const scene = (options.scene || 'm1').toLowerCase();
  const density = options.density || SCENES[scene] || null;
  const periodMs = options.periodMs || 16.6667;
  const result = {
    version: VERSION, label: options.label || null, source, scene, thresholds: THRESHOLDS, header: parsed.header,
    notes: [], windows: [], pauseHolds: [], intents: null, verdict: 'INVALID',
  };
  const lastMono = Math.max(0, ...parsed.markers.map(m => m.mono), ...parsed.frames.map(f => f.end));
  const excluded = excludedPeriods(parsed.markers, lastMono);

  // Pause hold: delta tick is exactly 0 between PAUSE and RESUME.
  for (const p of excluded.filter(e => e.kind === 'PAUSE' && !e.open)) result.pauseHolds.push({ fromTick: p.tickFrom, toTick: p.tickTo, deltaTick: p.tickTo - p.tickFrom, pass: p.tickTo - p.tickFrom === 0 });

  // Present timestamps from a trace (device): intervals are differences of consecutive presents, on the boot clock.
  let deviceFrames = null;
  if (source === 'device') {
    const presents = (options.presents || []).slice().sort((a, b) => a - b);
    deviceFrames = [];
    for (let i = 1; i < presents.length; i += 1) deviceFrames.push({ end: presents[i], ms: (presents[i] - presents[i - 1]) / 1e6 });
    if (!deviceFrames.length) result.notes.push('device source selected but no present timestamps were supplied (--frames)');
  }
  const clock = source === 'device' ? 'boot' : 'mono';
  const stamp = m => (clock === 'boot' ? m.boot : m.mono);

  const starts = parsed.markers.filter(m => m.name === 'WINDOW_START');
  const ends = parsed.markers.filter(m => m.name === 'WINDOW_END');
  starts.forEach((start, index) => {
    const end = ends.find(e => e.mono > start.mono && (index + 1 >= starts.length || e.mono < starts[index + 1].mono));
    const win = { index, startTick: start.tick, endTick: end ? end.tick : null, how: start.how || null, invalidReasons: [], frames: null, ticks: null, density: null, pass: false };
    result.windows.push(win);
    if (!end) { win.invalidReasons.push('no WINDOW_END'); return; }
    const t0 = stamp(start), t1 = stamp(end);
    if (!(t0 >= 0 && t1 >= 0)) { win.invalidReasons.push('markers lack ' + clock + ' timestamps'); return; }
    for (const p of excluded) if (overlaps(start.mono, end.mono, p)) win.invalidReasons.push('gated window overlaps ' + p.kind);

    // Frame time. Intervals whose ending present lies in the window; an interval spanning an excluded period is dropped.
    const frames = (deviceFrames || parsed.frames).filter(f => f.end >= t0 && f.end <= t1);
    const kept = [];
    let spanning = 0;
    for (const f of frames) {
      const fromMono = f.end - f.ms * 1e6;
      if (deviceFrames ? false : excluded.some(p => overlaps(fromMono, f.end, p))) { spanning += 1; continue; }
      kept.push(f);
    }
    const raw = kept.map(f => f.ms);
    const value = source === 'device' ? raw.map(ms => quantize(ms, periodMs)) : raw.map(round1);
    const sorted = value.slice().sort((a, b) => a - b);
    const stats = { n: sorted.length, excludedSpanning: spanning, p50: nearestRank(sorted, 50), p95: nearestRank(sorted, 95), p99: nearestRank(sorted, 99), worst: nearestRank(sorted, 100) };
    stats.rawWorst = raw.length ? Math.max(...raw) : null;
    stats.checks = {};
    for (const key of Object.keys(THRESHOLDS)) stats.checks[key] = stats[key] !== null && atMost(stats[key], THRESHOLDS[key]);
    stats.pass = sorted.length > 0 && Object.values(stats.checks).every(Boolean);
    win.frames = stats;

    // Ticks: |dTick - 20T| <= max(floor(0.2T), 2); consecutive 60 s sub-windows hold within +-12 (nominal 1188..1212).
    const T = (t1 - t0) / 1e9;
    const dTick = end.tick - start.tick;
    const tol = Math.max(Math.floor(0.2 * T + 1e-9), 2);
    const ticks = { seconds: T, deltaTick: dTick, expected: TICK_HZ * T, tolerance: tol, pass: Math.abs(dTick - TICK_HZ * T) <= tol, subWindows: [] };
    const samples = [{ mono: start.mono, tick: start.tick }, ...(parsed.frames.samples || []).filter(s => s.mono > start.mono && s.mono < end.mono), { mono: end.mono, tick: end.tick }];
    const nearest = target => samples.reduce((best, s) => (Math.abs(s.mono - target) < Math.abs(best.mono - target) ? s : best));
    const slices = Math.floor(T / SUBWINDOW_SECONDS);
    const subTol = Math.max(Math.floor(0.2 * SUBWINDOW_SECONDS), 2);
    let previous = samples[0];
    for (let k = 1; k <= slices; k += 1) {
      const sample = nearest(start.mono + k * SUBWINDOW_SECONDS * 1e9);
      const seconds = (sample.mono - previous.mono) / 1e9;
      const delta = sample.tick - previous.tick;
      ticks.subWindows.push({ k, seconds, deltaTick: delta, expected: TICK_HZ * seconds, tolerance: subTol, pass: Math.abs(delta - TICK_HZ * seconds) <= subTol });
      previous = sample;
    }
    ticks.pass = ticks.pass && ticks.subWindows.every(s => s.pass);
    win.ticks = ticks;

    // Density validity: invalid (repeat) if fewer than 80 % of simulated seconds meet the scene minimum.
    if (density) {
      const inWindow = parsed.counts.filter(c => c.mono >= start.mono && c.mono <= end.mono);
      const meeting = inWindow.filter(c => c.visible >= density.visible && c.engaged >= density.engaged).length;
      const fraction = inWindow.length ? meeting / inWindow.length : 0;
      win.density = { requiredVisible: density.visible, requiredEngaged: density.engaged, seconds: inWindow.length, meeting, fraction, valid: inWindow.length > 0 && fraction >= VALID_DENSITY_FRACTION };
      if (!win.density.valid) win.invalidReasons.push('density below 80 % of simulated seconds');
    }
    if (!sorted.length) win.invalidReasons.push('no frame intervals in window');
    win.valid = win.invalidReasons.length === 0;
    win.pass = win.valid && stats.pass && ticks.pass;
  });
  if (!starts.length) result.notes.push('no WINDOW_START marker found');

  // Intent log: world-order intents (accepted or rejected). Unintended = world intents beyond the scripted count.
  const world = parsed.intents.filter(i => i.kind === 'world');
  result.intents = { total: parsed.intents.length, world: world.length, worldAccepted: world.filter(i => i.accepted).length, worldRejected: world.filter(i => !i.accepted).length };
  if (Number.isInteger(options.expectedIntents)) {
    result.intents.expectedWorld = options.expectedIntents;
    result.intents.unintended = Math.max(0, world.length - options.expectedIntents);
    result.intents.pass = result.intents.unintended === 0;
  }

  const gated = result.windows;
  if (!gated.length || gated.some(w => !w.valid)) result.verdict = 'INVALID';
  else if (gated.every(w => w.pass) && result.pauseHolds.every(p => p.pass) && result.intents.pass !== false) result.verdict = 'PASS';
  else result.verdict = 'FAIL';
  return result;
}

function parseArgs(argv) {
  const args = { files: [], options: {} };
  for (let i = 0; i < argv.length; i += 1) {
    const a = argv[i];
    const next = () => argv[++i];
    if (a === '--scene') args.options.scene = next();
    else if (a === '--source') args.options.source = next();
    else if (a === '--frames') args.framesFile = next();
    else if (a === '--period-ms') args.options.periodMs = Number(next());
    else if (a === '--expected-intents') args.options.expectedIntents = Number(next());
    else if (a === '--label') args.options.label = next();
    else if (a === '--json') args.jsonOut = next();
    else args.files.push(a);
  }
  return args;
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href) {
  const args = parseArgs(process.argv.slice(2));
  if (!args.files.length) { console.error('usage: analyze-measurement.mjs <log...> [--scene d20] [--source browser|device] [--frames file] [--json out]'); process.exit(2); }
  if (args.framesFile) {
    const text = readFileSync(args.framesFile, 'utf8').trim();
    args.options.presents = text.startsWith('[') ? JSON.parse(text).map(Number) : text.split(/\s+/).filter(Boolean).map(Number);
  }
  const result = analyze(args.files.map(f => readFileSync(f, 'utf8')), args.options);
  const json = JSON.stringify(result, null, 2);
  if (args.jsonOut) writeFileSync(args.jsonOut, json + '\n');
  for (const w of result.windows) {
    const f = w.frames;
    console.log(`window ${w.index}: ${w.valid ? (w.pass ? 'PASS' : 'FAIL') : 'INVALID (' + w.invalidReasons.join('; ') + ')'}` +
      (f ? ` n=${f.n} p50=${f.p50} p95=${f.p95} p99=${f.p99} worst=${f.worst}` : '') +
      (w.ticks ? ` dTick=${w.ticks.deltaTick} T=${w.ticks.seconds.toFixed(3)}s ticksOk=${w.ticks.pass}` : ''));
  }
  console.log(`AI025_ANALYSIS ${result.verdict} version=${VERSION} source=${result.source} scene=${result.scene}`);
  process.exit(result.verdict === 'PASS' ? 0 : result.verdict === 'FAIL' ? 1 : 2);
}
