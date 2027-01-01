import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { readFileSync, writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';

const races = ['human', 'orc', 'dwarf', 'elf', 'undead'];
const maps = ['ashford-original', 'pinewatch-vale'];
const counts = ['farm', 'barracks', 'range', 'tower', 'troops'];
const mean = values => values.reduce((sum, value) => sum + value, 0) / values.length;
const median = values => {
  const sorted = [...values].sort((a, b) => a - b);
  return mean([sorted[Math.floor((sorted.length - 1) / 2)], sorted[Math.floor(sorted.length / 2)]]);
};
const key = row => [row.map, row.raceA, row.raceB, row.seed, row.seatA].join('/');
const score = (row, side = 'A') => row.winner === side ? 1 : /^[AB]$/.test(row.winner) ? 0 : 0.5;
const draw = row => !/^[AB]$/.test(row.winner);
const seat0Score = row => score(row, row.seatA === '0' ? 'A' : 'B');

function readCsv(path) {
  const bytes = readFileSync(path);
  return parseCsv(bytes.toString(bytes[0] === 255 && bytes[1] === 254 ? 'utf16le' : 'utf8'));
}

function parseCsv(text) {
  const [header, ...lines] = text.trim().split(/\r?\n/);
  const fields = header.replace(/^\uFEFF/, '').split(',');
  return lines.map(line => {
    const cells = line.split(',');
    assert.equal(cells.length, fields.length, line);
    return Object.fromEntries(fields.map((field, index) => [field, cells[index]]));
  });
}

function writeCsv(path, rows) {
  const header = Object.keys(rows[0]);
  mkdirSync(dirname(path), { recursive: true });
  writeFileSync(path, [header.join(','), ...rows.map(row => header.map(field => row[field]).join(','))].join('\n') + '\n');
}

function index(rows) {
  const indexed = new Map(rows.map(row => [key(row), row]));
  assert.equal(indexed.size, rows.length, 'Duplicate map/race/seed/seat');
  return indexed;
}

function proportion(rows, measure = score) {
  const point = mean(rows.map(row => measure(row)));
  // Treat the two swapped games as one observation for the Wilson interval.
  const n = rows.length / 2;
  const z = 1.96;
  const denominator = 1 + z * z / n;
  const center = (point + z * z / (2 * n)) / denominator;
  const radius = z * Math.sqrt(point * (1 - point) / n + z * z / (4 * n * n)) / denominator;
  return [point, Math.max(0, center - radius), Math.min(1, center + radius)].map(value => value * 100);
}

function pairedDelta(pairs, measure) {
  const groups = new Map();
  for (const [before, after] of pairs) {
    if (!groups.has(before.seed)) groups.set(before.seed, []);
    groups.get(before.seed).push(measure(after) - measure(before));
  }
  const changes = [...groups.values()].map(mean);
  assert.ok([...groups.values()].every(group => group.length === pairs.length / changes.length));
  let state = 572;
  const sampleIndex = () => {
    state = (Math.imul(state, 1664525) + 1013904223) >>> 0;
    return Math.floor(state / 4294967296 * changes.length);
  };
  const draws = Array.from({ length: 10000 }, () =>
    mean(changes.map(() => changes[sampleIndex()]))).sort((a, b) => a - b);
  return [mean(changes), draws[250], draws[9750]];
}

function builds(rows) {
  return counts.map(kind => mean(rows.flatMap(r => [+r[kind + 'A'], +r[kind + 'B']])));
}

function summary(rows, measure = score) {
  return {
    games: rows.length, wins: rows.filter(row => measure(row) === 1).length,
    draws: rows.filter(draw).length, timeouts: rows.filter(row => row.winner === 'timeout').length,
    score: proportion(rows, measure),
    winRate: proportion(rows, row => Number(measure(row) === 1)),
    medianMinutes: median(rows.map(row => +row.ticks)) / 1200,
    decidedMedianMinutes: rows.some(row => !draw(row)) ? median(rows.filter(row => !draw(row)).map(row => +row.ticks)) / 1200 : null,
    built: builds(rows)
  };
}

function run() {
  const [mode, first, second] = process.argv.slice(2);
  let live, historical;
  if (mode === '--collect') {
    live = Array.from({ length: 4 }, (_, i) => readCsv(join(first, 'race-' + i + '.csv'))).flat()
      .sort((a, b) => key(a).localeCompare(key(b)) || a.policy.localeCompare(b.policy));
    historical = readCsv(join(first, 'historical-ps.csv'));
    const published = parseCsv(execFileSync('git', [
      'show', 'd0365c59:unity/QuantumSim/Tools/OpeningsLab/results/race-table/after-undead-current.csv'
    ], { encoding: 'utf8' }));
    assert.equal(published.length, 240);
    const original = index(published.map(row => ({ ...row, map: maps[0] })));
    for (const row of historical) {
      const expected = original.get(key(row));
      assert.ok(expected, key(row));
      for (const field of ['phase', 'heroA', 'heroB', 'attack', 'ticks']) assert.equal(row[field], expected[field], key(row) + ' ' + field);
      assert.equal(draw(row) ? 'draw' : row.winner, expected.winner, key(row));
      assert.equal(row.plan, expected.planA);
    }
  } else {
    assert.equal(mode, '--read');
    live = readCsv(first);
    historical = readCsv(second);
  }
  const standard = live.filter(row => row.policy === 'standard');
  const proposal = live.filter(row => row.policy === 'range-aware');
  assert.equal(live.length, 2784);
  assert.equal(standard.length, 2400);
  assert.equal(proposal.length, 384);
  assert.equal(historical.length, 240);
  const base = index(standard);
  index(historical);
  index(proposal);
  for (const row of live.concat(historical)) {
    assert.match(row.hash, /^[0-9a-f]{16}$/);
    assert.match(row.winner, /^(A|B|draw|timeout)$/);
    assert.ok(+row.ticks > 0 && +row.ticks <= 30000);
    if (row.winner === 'timeout') assert.equal(+row.ticks, 30000);
    for (const kind of counts)
      for (const side of ['A', 'B']) assert.match(row[kind + side], /^\d+$/);
  }

  const ordered = [];
  const mapSummary = [];
  const racePairs = [];
  const proposalSummary = [];
  for (const map of maps) {
    const games = standard.filter(row => row.map === map);
    mapSummary.push({ map, ...summary(games, seat0Score), byPlan: Object.fromEntries(['rush', 'eco', 'tower'].map(plan => [plan, summary(games.filter(row => row.plan === plan))])) });
    for (const a of races)
      for (const b of races) {
        const pair = games.filter(row => row.raceA === a && row.raceB === b);
        assert.equal(pair.length, 48, map + '/' + a + '/' + b);
        assert.equal(pair.filter(row => row.seatA === '0').length, 24);
        const firstSeed = races.indexOf(a) <= races.indexOf(b) ? 1020 : 1044;
        for (let seed = firstSeed; seed < firstSeed + 24; seed++)
          for (const seat of [0, 1]) assert.ok(base.has([map, a, b, seed, seat].join('/')));
        ordered.push({ map, a, b, ...summary(pair, a === b ? seat0Score : score) });

        if (races.indexOf(a) >= races.indexOf(b)) continue;
        const inverse = games.filter(row => row.raceA === b && row.raceB === a)
          .map(row => ({ ...row, winner: row.winner === 'A' ? 'B' : row.winner === 'B' ? 'A' : row.winner }));
        const output = { map, a, b, ...summary(pair.concat(inverse)) };
        if (map === maps[0]) {
          const controls = historical.filter(row => row.raceA === a && row.raceB === b);
          assert.equal(controls.length, 24);
          const matched = controls.map(row => [row, base.get(key(row))]);
          output.old = summary(controls);
          output.matched = summary(matched.map(([, after]) => after));
          output.delta = pairedDelta(matched, row => 100 * score(row));
          output.hashesMoved = matched.filter(([before, after]) => before.hash !== after.hash).length;
        }
        racePairs.push(output);
      }
    const matched = proposal.filter(row => row.map === map).map(row => [base.get(key(row)), row]);
    assert.equal(matched.length, 192);
    for (const [before, after] of matched) {
      assert.equal(after.raceA, 'undead');
      assert.notEqual(after.raceB, 'undead');
      for (const field of ['phase', 'heroA', 'heroB', 'plan']) assert.equal(after[field], before[field]);
      assert.equal(after.rangeA, '0');
    }
    proposalSummary.push({
      map, before: summary(matched.map(([row]) => row)), after: summary(matched.map(([, row]) => row)),
      delta: pairedDelta(matched, row => score(row) * 100),
      durationDeltaSeconds: pairedDelta(matched, row => +row.ticks / 20),
      rangeDelta: pairedDelta(matched, row => +row.rangeA),
      rivals: races.filter(race => race !== 'undead').map(rival => {
        const pairs = matched.filter(([row]) => row.raceB === rival);
        return { rival, delta: pairedDelta(pairs, row => score(row) * 100) };
      })
    });
  }
  const paired = historical.map(row => [row, base.get(key(row))]);
  const matchedSummary = { before: summary(historical, seat0Score), after: summary(paired.map(([, row]) => row), seat0Score) };
  const buildByRace = (rows, race) => counts.map(kind => mean(rows.flatMap(row =>
    ['A', 'B'].filter(side => row['race' + side] === race).map(side => +row[kind + side]))));
  const byRace = races.map(race => ({
    race, old: buildByRace(historical, race),
    matched: buildByRace(paired.map(([, row]) => row), race),
    ashford: buildByRace(standard.filter(row => row.map === maps[0]), race),
    pinewatch: buildByRace(standard.filter(row => row.map === maps[1]), race)
  }));
  if (mode === '--collect') {
    writeCsv(join(second, 'current.csv'), live);
    writeCsv(join(second, 'ai-052-replayed.csv'), historical);
    writeCsv(join(second, 'ordered-summary.csv'), ordered.map(result => ({
      map: result.map, raceA: result.a, raceB: result.b,
      perspective: result.a === result.b ? 'seat0' : 'raceA',
      games: result.games, wins: result.wins, draws: result.draws, timeouts: result.timeouts,
      winPct: result.winRate[0].toFixed(2), winLowPct: result.winRate[1].toFixed(2), winHighPct: result.winRate[2].toFixed(2),
      scorePct: result.score[0].toFixed(2), wilsonLowPct: result.score[1].toFixed(2), wilsonHighPct: result.score[2].toFixed(2),
      medianMinutes: result.medianMinutes.toFixed(2),
      decidedMedianMinutes: result.decidedMedianMinutes?.toFixed(2) ?? '',
      ...Object.fromEntries(counts.map((kind, i) => [kind + 'PerSide', result.built[i].toFixed(2)]))
    })));
  }
  console.log(JSON.stringify({ mapSummary, ordered, racePairs, proposalSummary, matchedSummary, byRace }));
}

try {
  run();
} catch (error) {
  console.error(error);
  process.exitCode = 1;
}
