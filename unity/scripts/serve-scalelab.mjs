#!/usr/bin/env node
// AI-151 scale lab dev server. Serves only unity/ScaleLab/Builds/Web and accepts one capped POST path.
// Usage: node unity/scripts/serve-scalelab.mjs [port=4210] [--lan] [--root <build dir>] [--out <results dir>]
//   --lan   bind 0.0.0.0 and print every LAN URL (opt-in; stop the server after the session)
//   POST /scalelab/report (JSON, at most 256 KB) -> <out>/<utc>-L<size>-<ua8>.json (default <repo>/.tmp/scale-results)
import { createReadStream } from 'node:fs';
import { mkdir, realpath, stat, writeFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { networkInterfaces } from 'node:os';
import { extname, isAbsolute, join, relative, resolve, sep } from 'node:path';
import { pipeline } from 'node:stream/promises';
import { fileURLToPath } from 'node:url';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({
  allowPositionals: true,
  options: { lan: { type: 'boolean' }, root: { type: 'string' }, out: { type: 'string' } },
});
const port = Number(positionals[0] ?? 4210);
if (!Number.isInteger(port) || port < 1 || port > 65535) throw new Error('Provide a port between 1 and 65535.');
const here = fileURLToPath(new URL('.', import.meta.url));
const root = await realpath(resolve(values.root ?? join(here, '../ScaleLab/Builds/Web'))).catch(() => {
  throw new Error('Build the scale lab into unity/ScaleLab/Builds/Web first (ScaleLabBuild.BuildWeb).');
});
if (!(await stat(resolve(root, 'index.html')).catch(() => null))?.isFile()) throw new Error('The scale lab build is missing index.html.');
const out = resolve(values.out ?? join(here, '../../.tmp/scale-results'));
const MAX_BODY = 256 * 1024;

const types = {
  '.html': 'text/html; charset=utf-8', '.js': 'application/javascript', '.wasm': 'application/wasm', '.json': 'application/json',
  '.css': 'text/css; charset=utf-8', '.png': 'image/png', '.jpg': 'image/jpeg', '.svg': 'image/svg+xml', '.ico': 'image/x-icon', '.data': 'application/octet-stream',
};
const encodings = { '.gz': 'gzip', '.br': 'br' };
const fnv8 = text => { let h = 0x811c9dc5; for (const b of Buffer.from(text, 'utf8')) { h ^= b; h = Math.imul(h, 0x01000193) >>> 0 } return h.toString(16).padStart(8, '0') };
const within = path => { const r = relative(root, path); return r !== '..' && !r.startsWith(`..${sep}`) && !isAbsolute(r); };

async function report(request, response) {
  const chunks = []; let size = 0;
  for await (const chunk of request) {
    size += chunk.length;
    if (size > MAX_BODY) { response.writeHead(413, { 'Content-Type': 'text/plain' }).end('too large'); request.destroy(); return; }
    chunks.push(chunk);
  }
  const text = Buffer.concat(chunks).toString('utf8');
  let body;
  try { body = JSON.parse(text); } catch { response.writeHead(400, { 'Content-Type': 'text/plain' }).end('not JSON'); return; }
  const sizeTag = Number.isInteger(body?.size) ? body.size : 0;
  const ua = String(body?.browser?.ua ?? request.headers['user-agent'] ?? '');
  const name = `${new Date().toISOString().replace(/[-:]/g, '').replace(/\.\d+Z$/, 'Z')}-L${sizeTag}-${fnv8(ua)}.json`;
  await mkdir(out, { recursive: true });
  await writeFile(join(out, name), JSON.stringify(body, null, 1));
  console.log(`report ${name} from ${request.socket.remoteAddress} layer=${body?.layer} size=${sizeTag} p95=${body?.overall?.p95} ua=${ua.slice(0, 80)}`);
  response.writeHead(201, { 'Content-Type': 'text/plain', 'Cache-Control': 'no-store' }).end(`saved ${name}`);
}

const server = createServer(async (request, response) => {
  let pathname;
  try { pathname = decodeURIComponent(new URL(request.url, 'http://lab').pathname); } catch { response.writeHead(400).end(); return; }
  if (request.method === 'POST' && pathname === '/scalelab/report') { await report(request, response).catch(e => { if (!response.headersSent) response.writeHead(500).end(String(e)); }); return; }
  if (request.method !== 'GET' && request.method !== 'HEAD') { response.writeHead(405, { Allow: 'GET, HEAD, POST' }).end(); return; }
  if (pathname === '/') pathname = '/index.html';
  if (pathname.includes('\\') || pathname.includes(':') || pathname.includes('\0')) { response.writeHead(400).end(); return; }
  const candidate = resolve(root, `.${pathname}`);
  const path = within(candidate) ? await realpath(candidate).catch(() => null) : null;
  const entry = path && within(path) ? await stat(path).catch(() => null) : null;
  if (!entry?.isFile()) { response.writeHead(404).end(); return; }
  const suffix = extname(path), encoding = encodings[suffix];
  const extension = encoding ? extname(path.slice(0, -suffix.length)) : suffix;
  response.setHeader('Content-Type', types[extension] ?? 'application/octet-stream');
  response.setHeader('Content-Length', entry.size);
  response.setHeader('Cache-Control', 'no-store');
  if (encoding) response.setHeader('Content-Encoding', encoding);
  if (request.method === 'HEAD') { response.end(); return; }
  try { await pipeline(createReadStream(path), response); } catch (error) { if (!request.destroyed) response.destroy(error); }
});

const host = values.lan ? '0.0.0.0' : '127.0.0.1';
server.listen(port, host, () => {
  console.log(`Ash & Iron Scale Lab: http://127.0.0.1:${port}/  (root ${root})`);
  console.log(`Reports -> ${out}`);
  if (values.lan) {
    for (const list of Object.values(networkInterfaces())) for (const a of list ?? [])
      if (a.family === 'IPv4' && !a.internal) console.log(`LAN: http://${a.address}:${port}/`);
  }
});
