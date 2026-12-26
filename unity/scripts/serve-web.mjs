import { createReadStream } from 'node:fs';
import { open, realpath, stat } from 'node:fs/promises';
import { createServer } from 'node:http';
import { extname, isAbsolute, relative, resolve, sep } from 'node:path';
import { pipeline } from 'node:stream/promises';
import { fileURLToPath } from 'node:url';

const port = Number(process.argv[2] ?? 4174);
if (!Number.isInteger(port) || port < 1 || port > 65535) {
  throw new Error('Provide a port between 1 and 65535.');
}

const output = fileURLToPath(new URL('../Builds/Web/', import.meta.url));
const root = await realpath(output).catch(() => {
  throw new Error('Build the Unity Web player into unity/Builds/Web first.');
});
if (!(await stat(resolve(root, 'index.html')).catch(() => null))?.isFile()) {
  throw new Error('The Unity Web build is missing index.html.');
}

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript',
  '.wasm': 'application/wasm',
  '.json': 'application/json',
  '.css': 'text/css; charset=utf-8',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.svg': 'image/svg+xml',
  '.ico': 'image/x-icon',
};
const encodings = { '.gz': 'gzip', '.br': 'br' };
const origin = `http://127.0.0.1:${port}`;

function isWithinBuild(path) {
  const fromRoot = relative(root, path);
  return fromRoot !== '..' && !fromRoot.startsWith(`..${sep}`) && !isAbsolute(fromRoot);
}

async function sniff(path) {
  const file = await open(path);
  try {
    const { buffer } = await file.read(Buffer.alloc(2), 0, 2, 0);
    return buffer[0] === 0x1f && buffer[1] === 0x8b ? 'gzip' : 'br';
  } finally {
    await file.close();
  }
}

const server = createServer(async (request, response) => {
  if (request.method !== 'GET' && request.method !== 'HEAD') {
    response.writeHead(405, { Allow: 'GET, HEAD' }).end();
    return;
  }

  let pathname;
  try {
    pathname = decodeURIComponent(new URL(request.url, origin).pathname);
  } catch {
    response.writeHead(400).end();
    return;
  }
  if (pathname === '/') pathname = '/index.html';
  if (pathname.includes('\\') || pathname.includes(':') || pathname.includes('\0')) {
    response.writeHead(400).end();
    return;
  }

  const candidate = resolve(root, `.${pathname}`);
  const path = isWithinBuild(candidate) ? await realpath(candidate).catch(() => null) : null;
  const entry = path && isWithinBuild(path) ? await stat(path).catch(() => null) : null;
  if (!entry?.isFile()) {
    response.writeHead(404).end();
    return;
  }

  const suffix = extname(path);
  // AI-461: SERVE_ENCODED=1 acts like a host that sends Content-Encoding for the fallback build's .unityweb files.
  const unityweb = suffix === '.unityweb' && process.env.SERVE_ENCODED === '1' ? await sniff(path) : undefined;
  const encoding = unityweb ?? encodings[suffix];
  const extension = encoding ? extname(path.slice(0, -suffix.length)) : suffix;
  response.setHeader('Content-Type', types[extension] ?? 'application/octet-stream');
  response.setHeader('Content-Length', entry.size);
  response.setHeader('Cache-Control', 'no-store');
  if (encoding) response.setHeader('Content-Encoding', encoding);
  if (request.method === 'HEAD') {
    response.end();
    return;
  }

  try {
    await pipeline(createReadStream(path), response);
  } catch (error) {
    if (!request.destroyed) response.destroy(error);
  }
});

server.listen(port, '127.0.0.1', () => {
  console.log(`Ash & Iron Unity Web: ${origin}/`);
});
