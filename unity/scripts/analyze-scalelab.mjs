#!/usr/bin/env node
// AI-151: recompute the ai-150 section 2.15 track B verdict from raw scale lab exports (never trusts the lab's own summary numbers).
// Usage: node unity/scripts/analyze-scalelab.mjs <export.json> [more.json ...] [--json]
// Frame intervals: uint16 little-endian, 0.1 ms units, base64 per window. Percentiles: nearest rank p_k = value at rank ceil(k*N/100).
import { readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

export const budgets = {
  MID: { p95: 35.0, p99: 50.0, max: 100.0 },
  HIGH: { p95: 18.0, p99: 33.4, max: 100.0 },
};

export function decodeIntervals(b64) {
  const buf = Buffer.from(b64 ?? '', 'base64');
  const out = new Array(buf.length >> 1);
  for (let i = 0; i < out.length; i++) out[i] = buf.readUInt16LE(i * 2) / 10;
  return out;
}

export function nearestRank(values, k) {
  if (!values.length) return 0;
  const sorted = [...values].sort((a, b) => a - b);
  const rank = Math.max(1, Math.ceil((k * sorted.length) / 100));
  return sorted[rank - 1];
}

// AI-151 F1 ruling (a): in W2-W4 a second counts when alive + pending_respawn >= 0.95 N, visible >= 0.80 N and visible == alive.
// `alive` and `pending` come from the export (pending defaults to N - alive: the lab keeps N units, the dead wait in the pool).
// Without `alive` the old visible-only rule applies, so a missing field never passes by accident.
export function minimumFor(name, n, visible, engaged, alive, pending) {
  if (name.startsWith('W1')) return visible >= n;
  const w3 = name.startsWith('W3'), w24 = name.startsWith('W2') || name.startsWith('W4');
  if (!w3 && !w24) return true;
  const engagedOk = !w3 || engaged >= (n === 64 ? 16 : 0.25 * n);
  if (alive === undefined || alive === null) return visible >= 0.95 * n && engagedOk;
  const pool = pending ?? n - alive;
  return alive + pool >= 0.95 * n && visible >= 0.8 * n && visible === alive && engagedOk;
}

export function analyzeWindow(report, w) {
  const iv = decodeIntervals(w.intervalsB64);
  const durationS = iv.reduce((s, v) => s + v, 0) / 1000;
  const p50 = nearestRank(iv, 50), p95 = nearestRank(iv, 95), p99 = nearestRank(iv, 99), max = iv.length ? Math.max(...iv) : 0;
  const dTick = w.endTick - w.startTick;
  const tol = Math.max(Math.floor(0.2 * durationS), 2);
  const tickStable = Math.abs(dTick - 20 * durationS) <= tol;
  const sec = report.seconds ?? {};
  let secs = 0, ok = 0;
  for (let i = 0; i < (sec.tick ?? []).length; i++) {
    if (sec.tick[i] <= w.startTick || sec.tick[i] > w.endTick) continue;
    secs++;
    if (minimumFor(w.name, report.size, sec.visible[i], sec.engaged[i], sec.alive?.[i], sec.pending?.[i])) ok++;
  }
  const densityValid = secs > 0 && ok >= Math.ceil(0.8 * secs);
  const gate = {};
  for (const [profile, b] of Object.entries(budgets)) gate[profile] = p95 <= b.p95 && p99 <= b.p99 && max <= b.max && tickStable;
  return { name: w.name, frames: iv.length, durationS: +durationS.toFixed(2), p50, p95, p99, max, tickStable, densityValid, seconds: secs, secondsOk: ok, gate };
}

export function analyze(report) {
  const windows = (report.windows ?? []).map(w => analyzeWindow(report, w));
  const hidden = (report.hiddenEvents ?? 0) > 0;
  const valid = windows.length > 0 && windows.every(w => w.densityValid) && !hidden;
  const verdict = {};
  for (const profile of Object.keys(budgets)) verdict[profile] = valid ? (windows.every(w => w.gate[profile]) ? 'pass' : 'fail') : 'invalid';
  const layer = report.layer ?? 'unknown';
  // A result never moves to a stronger layer; desktop numbers never pass a phone row.
  const label = layer === 'phone-browser' ? 'browser-on-phone, not native' : `${layer}: diagnosis only (does not pass a phone row)`;
  return { size: report.size, seed: report.seed, layer, label, sha: report.sha, gpu: report.browser?.gpu ?? report.unity?.gpu, valid, verdict, windows,
    hashes: report.hashes ?? [], draws: report.draws, simP95: Math.max(0, ...(report.windows ?? []).map(w => w.simP95Ms ?? 0)) };
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
  const files = process.argv.slice(2).filter(a => !a.startsWith('--'));
  const asJson = process.argv.includes('--json');
  if (!files.length) { console.error('Usage: node unity/scripts/analyze-scalelab.mjs <export.json> ...'); process.exit(2); }
  for (const f of files) {
    const r = analyze(JSON.parse(readFileSync(f, 'utf8')));
    if (asJson) { console.log(JSON.stringify(r)); continue; }
    console.log(`${f}\n  L${r.size} seed ${r.seed} ${r.label} sha=${r.sha} gpu=${r.gpu}\n  valid=${r.valid} MID=${r.verdict.MID} HIGH=${r.verdict.HIGH} draws=${r.draws} simP95=${r.simP95}`);
    for (const w of r.windows) console.log(`  ${w.name.padEnd(13)} n=${w.frames} p50=${w.p50} p95=${w.p95} p99=${w.p99} max=${w.max} tick=${w.tickStable ? 'ok' : 'UNSTABLE'} density=${w.densityValid ? 'ok' : `INVALID ${w.secondsOk}/${w.seconds}`}`);
  }
}
