#!/usr/bin/env node
// AI-426: are the sounds in a Web build the sounds in the repository? Loads the build, keeps every AudioBuffer the page gets
// (decodeAudioData or createBuffer), pairs each cue file with one by waveform correlation and compares the levels.
//   node unity/scripts/check-sound-levels.mjs <build dir or url> [--json out.json]
// Fails when a cue has no buffer, is more than 3 dB from its file's peak, holds a sample over full scale or starts or ends
// away from zero.
import { chromium } from 'playwright';
import { createServer } from 'node:http';
import { readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { extname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const [target, ...rest] = process.argv.slice(2);
if (!target) throw new Error('usage: check-sound-levels.mjs <build dir or url> [--json out.json]');
const jsonOut = rest[0] === '--json' ? rest[1] : null;
const soundDir = fileURLToPath(new URL('../Assets/AshAndIron/Resources/AshAndIron/Sound/', import.meta.url));

// The cue files: 16 bit mono PCM WAV, stored as .bytes (.wav before AI-426).
const cues = readdirSync(soundDir).filter(f => /\.(bytes|wav)$/.test(f)).sort().map(f => {
  const b = readFileSync(join(soundDir, f));
  const rate = b.readUInt32LE(24), n = b.readUInt32LE(40) / 2;
  const data = new Float32Array(n);
  for (let i = 0; i < n; i++) data[i] = b.readInt16LE(44 + 2 * i) / 32767;
  return { name: f.replace(/\.(bytes|wav)$/, ''), rate, data };
});

let url = target, server;
if (!/^https?:/.test(target)) {
  const types = { '.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm' };
  server = createServer((q, r) => {
    const path = join(target, decodeURIComponent(q.url.split('?')[0]).replace(/\.\./g, '') || '/', q.url.split('?')[0].endsWith('/') ? 'index.html' : '');
    try {
      statSync(path);
      const gz = path.endsWith('.gz'), br = path.endsWith('.br'), inner = gz || br ? path.slice(0, -3) : path;
      r.writeHead(200, { 'Content-Type': types[extname(inner)] ?? 'application/octet-stream', ...(gz ? { 'Content-Encoding': 'gzip' } : br ? { 'Content-Encoding': 'br' } : {}) });
      r.end(readFileSync(path));
    } catch { r.writeHead(404); r.end(); }
  });
  await new Promise(done => server.listen(0, '127.0.0.1', done));
  url = `http://127.0.0.1:${server.address().port}/`;
}

const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
const page = await browser.newPage({ viewport: { width: 412, height: 915 } });
await page.addInitScript(() => {
  window.__buffers = [];
  const keep = (b, how) => { window.__buffers.push({ b, how }); return b; };
  const proto = (window.BaseAudioContext ?? window.AudioContext).prototype;
  const decode = proto.decodeAudioData, create = proto.createBuffer;
  proto.decodeAudioData = function (data, ok, fail) {
    if (ok) return decode.call(this, data, b => { keep(b, 'decoded'); ok(b); }, fail);
    return decode.call(this, data).then(b => keep(b, 'decoded'));
  };
  proto.createBuffer = function (...a) { return keep(create.apply(this, a), 'pcm'); };
});
await page.goto(url, { timeout: 60000 });
await page.waitForFunction(() => typeof document.querySelector('#unity-fullscreen-button')?.onclick === 'function', undefined, { timeout: 180000 });
await page.waitForFunction(n => window.__buffers.filter(x => x.b.duration > 0.02).length >= n, cues.length, { timeout: 60000 }).catch(() => {});
await page.waitForTimeout(5000);
const raw = await page.evaluate(() => window.__buffers.filter(x => x.b.duration > 0.02).map(({ b, how }) => {
  const bytes = new Uint8Array(b.getChannelData(0).slice().buffer);
  let text = '';
  for (let i = 0; i < bytes.length; i += 32768) text += String.fromCharCode(...bytes.subarray(i, i + 32768));
  return { how, rate: b.sampleRate, channels: b.numberOfChannels, data: btoa(text) };
}));
await browser.close();
server?.close();

const buffers = raw.map(r => {
  const b = Buffer.from(r.data, 'base64');
  return { how: r.how, rate: r.rate, data: new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + b.length)) };
}).filter(b => b.data.some(v => v !== 0));

// Correlation at a common 6 kHz, over a lag range that covers codec priming. Samples over full scale are clipped first so
// that one artefact cannot decide the pairing.
const down = (data, rate) => {
  const out = new Float32Array(Math.floor(data.length * 6000 / rate));
  for (let i = 0; i < out.length; i++) {
    const a = Math.floor(i * rate / 6000), z = Math.max(a + 1, Math.floor((i + 1) * rate / 6000));
    let s = 0;
    for (let k = a; k < z; k++) s += Math.max(-1, Math.min(1, data[k]));
    out[i] = s / (z - a);
  }
  return out;
};
const match = (a, b) => {
  let ea = 0, eb = 0, best = 0;
  for (const v of a) ea += v * v;
  for (const v of b) eb += v * v;
  for (let lag = -60; lag <= 400; lag++) {
    let s = 0;
    for (let i = 0; i < a.length; i++) { const j = i + lag; if (j >= 0 && j < b.length) s += a[i] * b[j]; }
    best = Math.max(best, s / Math.sqrt(ea * eb || 1));
  }
  return best;
};
const lowCues = cues.map(c => down(c.data, c.rate)), lowBuffers = buffers.map(b => down(b.data, b.rate));
const pairs = [];
cues.forEach((c, i) => buffers.forEach((b, j) => {
  if (Math.abs(b.data.length / b.rate - c.data.length / c.rate) < 0.2) pairs.push({ i, j, score: match(lowCues[i], lowBuffers[j]) });
}));
pairs.sort((x, y) => y.score - x.score);
const chosen = new Map(), used = new Set();
for (const p of pairs) if (!chosen.has(p.i) && !used.has(p.j) && p.score > 0.2) { chosen.set(p.i, p); used.add(p.j); }

const peak = d => d.reduce((m, v) => Math.max(m, Math.abs(v)), 0);
const rows = cues.map((c, i) => {
  const p = chosen.get(i);
  if (!p) return { cue: c.name, fail: 'no buffer' };
  const b = buffers[p.j], top = peak(b.data), ref = peak(c.data);
  const over = b.data.reduce((n, v) => n + (Math.abs(v) > 1 ? 1 : 0), 0);
  const row = {
    cue: c.name, how: b.how, hz: b.rate, match: +p.score.toFixed(3), filePeak: +ref.toFixed(3), peak: +top.toFixed(3),
    db: +(20 * Math.log10(top / ref)).toFixed(1), over, fileSec: +(c.data.length / c.rate).toFixed(3), sec: +(b.data.length / b.rate).toFixed(3),
    first: +Math.abs(b.data[0]).toFixed(3), last: +Math.abs(b.data[b.data.length - 1]).toFixed(3),
  };
  row.fail = [Math.abs(row.db) > 3 && 'level', over && 'over full scale', Math.max(row.first, row.last) > 0.02 && 'edge'].filter(Boolean).join(', ');
  return row;
});
console.log('cue              how     hz     match  file   decoded  dB     over  file s  decoded s  first  last');
for (const r of rows) console.log(r.how === undefined ? `${r.cue.padEnd(16)} ${r.fail}` :
  `${r.cue.padEnd(16)} ${r.how.padEnd(7)} ${String(r.hz).padEnd(6)} ${r.match.toFixed(3)}  ${r.filePeak.toFixed(3)}  ${r.peak.toFixed(3).padStart(7)}  ${r.db.toFixed(1).padStart(5)}  ${String(r.over).padStart(4)}  ${r.fileSec.toFixed(3)}   ${r.sec.toFixed(3)}      ${r.first.toFixed(3)}  ${r.last.toFixed(3)}  ${r.fail}`);
const bad = rows.filter(r => r.fail);
console.log(`cues=${cues.length} buffers=${buffers.length} failed=${bad.length}`);
if (jsonOut) writeFileSync(jsonOut, JSON.stringify(rows, null, 1));
console.log(bad.length ? 'SOUND_LEVELS_FAILED' : 'SOUND_LEVELS_OK');
process.exit(bad.length ? 1 : 0);
