import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { spawnSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import { isDeepStrictEqual } from 'node:util';

const areas = ['match', 'units', 'bank', 'queues', 'fog', 'buildings'];

function parse(text) {
  const [header, ...rows] = text.trimEnd().split(/\r?\n/).map(line => JSON.parse(line));
  assert.equal(header.format, 'ash-and-iron-summary');
  assert.equal(header.version, 2);
  if (header.soldierCounters !== undefined) assert.match(header.soldierCounters, /^[0-9a-f]{8}$/, "invalid soldier-counter fingerprint");
  assert(Number.isSafeInteger(header.ticks) && header.ticks >= 0);
  assert(Number.isSafeInteger(header.every) && header.every > 0);
  assert.equal(rows.length, 1 + Math.ceil(header.ticks / header.every), 'incomplete checkpoints');
  for (const [index, row] of rows.entries()) {
    assert.equal(row.tick, Math.min(index * header.every, header.ticks), 'checkpoint tick');
  }
  return { header, rows };
}

function compare() {
  const [oraclePath, candidatePath, ...args] = process.argv.slice(2);
  assert(oraclePath && candidatePath, 'Usage: compare-summary <oracle> <candidate> [--areas=match,units,bank,queues,fog,buildings]');
  const oracleText = readFileSync(oraclePath, 'utf8');
  const candidateText = readFileSync(candidatePath, 'utf8');
  if (oracleText.startsWith('SUMMARY ') && candidateText.startsWith('SUMMARY ')) {
    const legacy = fileURLToPath(new URL('./compare-slice-legacy.mjs', import.meta.url));
    const result = spawnSync(process.execPath, [legacy, oraclePath, candidatePath, ...args], { stdio: 'inherit' });
    if (result.error) throw result.error;
    return result.status ?? 2;
  }
  assert(args.length === 0 || (args.length === 1 && args[0].startsWith('--areas=')), 'expected --areas=...');
  const selected = args.length === 0 ? areas : args[0].slice(8).split(',');
  assert(selected.every(area => areas.includes(area) || ['progression', 'heroes', 'corpses', 'stats'].includes(area)) && new Set(selected).size === selected.length, 'invalid areas');

  const oracle = parse(oracleText);
  const candidate = parse(candidateText);
  assert.deepEqual(candidate.header, oracle.header, 'summary headers differ');
  let diffs = 0;
  for (const [index, row] of oracle.rows.entries()) {
    const other = candidate.rows[index];
    for (const area of selected) {
      if (row[area] != null && isDeepStrictEqual(row[area], other[area])) continue;
      diffs++;
      if (diffs <= 10) console.error(`tick ${row.tick}: ${area} differs`);
    }
  }
  console.log(`blocks=${oracle.rows.length} areas=${selected.join(',')} diffs=${diffs} ${diffs === 0 ? 'PARITY_EQUAL' : 'PARITY_DIFFERENCES'}`);
  return diffs === 0 ? 0 : 1;
}

try {
  process.exitCode = compare();
} catch (error) {
  console.error(error.message);
  process.exitCode = 2;
}
