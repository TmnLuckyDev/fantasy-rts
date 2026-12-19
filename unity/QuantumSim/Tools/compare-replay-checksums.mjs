import { readFileSync } from 'node:fs';

const hex = /^[0-9a-f]{16}$/;

function readTrace(path) {
  const [header, ...rows] = readFileSync(path, 'utf8').trimEnd().split(/\r?\n/);
  const [, tickCount] = /^AICHECKSUMS 1\t(\d+)$/.exec(header) ?? [];
  if (tickCount === undefined || rows.length !== Number(tickCount) + 1) {
    throw new Error(`${path}: invalid header or missing ticks`);
  }
  return rows.map((row, tick) => {
    const [number, frame, ...fields] = row.split('\t');
    if (number !== String(tick) || !hex.test(frame)) throw new Error(`${path}: invalid checksum row for tick ${tick}`);
    const components = new Map();
    for (const field of fields) {
      const [name, checksum, extra] = field.split('=');
      if (!name || !hex.test(checksum) || extra !== undefined || components.has(name)) {
        throw new Error(`${path}: invalid component checksum at tick ${tick}`);
      }
      components.set(name, checksum);
    }
    if (!components.has('Globals')) throw new Error(`${path}: missing Globals checksum at tick ${tick}`);
    return { frame, components };
  });
}

function compare(expected, actual) {
  for (let tick = 0; tick < Math.min(expected.length, actual.length); tick++) {
    const a = expected[tick];
    const b = actual[tick];
    const names = new Set([...a.components.keys(), ...b.components.keys()]);
    const changed = [...names].sort().filter(name => a.components.get(name) !== b.components.get(name));
    if (a.frame === b.frame && changed.length === 0) continue;

    const commandTick = tick === 0 ? 'initial' : tick - 1;
    console.log(`REPLAY_DIVERGENCE tick=${tick} commandTick=${commandTick} components=${changed.join(',') || 'Frame'} expected=${a.frame} actual=${b.frame}`);
    for (const name of changed) {
      console.log(`  ${name} expected=${a.components.get(name) ?? 'missing'} actual=${b.components.get(name) ?? 'missing'}`);
    }
    return 1;
  }
  if (expected.length !== actual.length) {
    const tick = Math.min(expected.length, actual.length);
    console.log(`REPLAY_DIVERGENCE tick=${tick} commandTick=${tick - 1} components=Frame expectedTicks=${expected.length - 1} actualTicks=${actual.length - 1}`);
    return 1;
  }
  console.log(`REPLAY_EQUAL ticks=${expected.length - 1} checks=${expected.length}`);
  return 0;
}

try {
  const [expected, actual] = process.argv.slice(2);
  if (process.argv.length !== 4) throw new Error('usage: node compare-replay-checksums.mjs <expected> <actual>');
  process.exitCode = compare(readTrace(expected), readTrace(actual));
} catch (error) {
  console.error(`REPLAY_COMPARE_ERROR ${error.message}`);
  process.exitCode = 2;
}
