// AI-226 (Q-3): serve the QuantumSpike WebGL build and run it in headless Chromium for N seconds; the page console lines that start with "SPIKE" go to a log file.
// node web-spike.mjs <buildDir> <port> <room> <seconds> <scale> <logFile>   (playwright is resolved from PLAYWRIGHT_DIR, default: the repo root node_modules)
import { createServer } from 'node:http';
import { createReadStream, createWriteStream, statSync } from 'node:fs';
import { createRequire } from 'node:module';
import { extname, join, resolve } from 'node:path';

const [dir, port, room, seconds, scale, logFile] = process.argv.slice(2);
const require = createRequire((process.env.PLAYWRIGHT_DIR ?? 'c:/projects/Ash and Iron') + '/package.json');
const { chromium } = require('playwright');
const types = { '.html': 'text/html', '.js': 'application/javascript', '.wasm': 'application/wasm', '.json': 'application/json', '.data': 'application/octet-stream', '.png': 'image/png', '.ico': 'image/x-icon', '.css': 'text/css' };
const root = resolve(dir);
const server = createServer((req, res) => {
  let p = decodeURIComponent(new URL(req.url, 'http://x').pathname); if (p === '/') p = '/index.html';
  const f = resolve(join(root, '.' + p));
  if (!f.startsWith(root)) { res.writeHead(403).end(); return; }
  try { const s = statSync(f); res.writeHead(200, { 'Content-Type': types[extname(f)] ?? 'application/octet-stream', 'Content-Length': s.size, 'Cache-Control': 'no-store' }); createReadStream(f).pipe(res); }
  catch { res.writeHead(404).end(); }
});
await new Promise(r => server.listen(Number(port), '127.0.0.1', r));
const out = createWriteStream(logFile);
const browser = await chromium.launch({ headless: true, args: ['--use-gl=angle', '--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist', '--disable-background-timer-throttling', '--disable-renderer-backgrounding', '--disable-backgrounding-occluded-windows'] });
const page = await (await browser.newContext({ viewport: { width: 640, height: 360 } })).newPage();
let lines = 0;
page.on('console', m => { const t = m.text(); if (t.includes('SPIKE') || m.type() === 'error') { out.write(`${new Date().toISOString()} ${m.type()} ${t}\n`); lines++; } });
page.on('pageerror', e => out.write(`${new Date().toISOString()} PAGEERROR ${e}\n`));
const url = `http://127.0.0.1:${port}/index.html?spikeRoom=${room}&spikeSeconds=${seconds}&spikeSlice=1&spikeScale=${scale}`;
out.write(`URL ${url}\n`);
await page.goto(url);
await page.waitForTimeout((Number(seconds) + 40) * 1000);
out.write(`END lines=${lines}\n`);
await browser.close(); server.close(); out.end();
console.log(`web-spike done lines=${lines} log=${logFile}`);
