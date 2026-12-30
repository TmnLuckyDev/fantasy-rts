import { spawn } from 'node:child_process';
import { createWriteStream } from 'node:fs';
import { mkdir } from 'node:fs/promises';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { pipeline } from 'node:stream/promises';

const [mode, tables, name, ...parameters] = process.argv.slice(2);
if (!['matches', 'arena', 'choices', 'precision', 'guards', 'scripts'].includes(mode) || !tables || !/^[\w-]+$/.test(name ?? '')) {
  throw new Error('Usage: node round2-run.mjs matches|arena|choices|precision|guards|scripts TABLES NAME [SEED START COUNT]');
}

const lab = fileURLToPath(new URL('.', import.meta.url));
const output = join(lab, 'obj', 'round2');
await mkdir(output, { recursive: true });

await Promise.all(Array.from({ length: 4 }, async (_, shard) => {
  const child = spawn('dotnet', [
    join(lab, process.env.COUNTER_LAB_BUILD ?? 'obj/run', 'CounterLab.dll'),
    'round2-' + mode, tables, shard + '/4', ...parameters,
  ], {
    cwd: lab, windowsHide: true, stdio: ['ignore', 'pipe', 'inherit'],
    env: { ...process.env, DOTNET_gcServer: '0' },
  });
  const status = new Promise((resolve, reject) => {
    child.once('error', reject);
    child.once('close', code => code === 0 ? resolve() : reject(new Error('Shard ' + shard + ' exited ' + code)));
  });
  await Promise.all([status, pipeline(child.stdout, createWriteStream(join(output, name + '-' + shard + '.csv')))]);
}));
