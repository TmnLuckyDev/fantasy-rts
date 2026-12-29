import { readFileSync } from 'node:fs';

const [arenaFile, matchFile, choicesFile] = process.argv.slice(2);
const variants = [0, 10, 15, 20];
const rate = (n, d) => d ? (100 * n / d).toFixed(1) : 'n/a';
const load = path => {
  const lines = readFileSync(path, 'utf8').trimEnd().split(/\r?\n/);
  const fields = lines.shift().split(',');
  return lines.map(line => line.split(',')).filter(values => values.length === fields.length)
    .map(values => Object.fromEntries(fields.map((field, i) => [field, values[i]])));
};

const arena = load(arenaFile);
const arenaKey = r => [r.test, r.raceA, r.raceB, r.size, r.mixA, r.mixB, r.seatA].join('/');
const control = new Map(arena.filter(r => r.bonus === '0').map(r => [arenaKey(r), r]));
const score = margin => margin >= 0.05 ? 1 : margin <= -0.05 ? 0 : 0.5;
for (const bonus of variants) {
  const rows = arena.filter(r => +r.bonus === bonus && control.has(arenaKey(r)));
  console.log(`Arena +${bonus}% · ${rows.length}/1800 fights with control`);
  for (const test of ['pure', 'mixed', 'larger']) {
    for (const size of [5, 10, 20]) {
      const cases = rows.filter(r => r.test === test && +r.size === size);
      const comparable = cases.filter(r => Math.abs(r.costB / r.costA - 1) <= 0.05);
      const use = test === 'larger' ? cases : comparable;
      const before = use.reduce((sum, r) => sum + score(+control.get(arenaKey(r)).margin), 0);
      const after = use.reduce((sum, r) => sum + score(+r.margin), 0);
      const wrongWins = use.filter(r => +r.margin <= -0.05).length;
      console.log(`  ${test} ${size}: ${use.length}/${cases.length} used, answer score ${rate(after, use.length)}% (${rate(after-before, use.length)} pp), opposite clear wins ${wrongWins}`);
    }
  }
}

const matches = load(matchFile);
const matchKey = r => [r.raceA, r.raceB, r.seatA, r.scenario].join('/');
const baseline = new Map(matches.filter(r => r.bonus === '0').map(r => [matchKey(r), r]));
const points = winner => winner === 'A' ? 1 : winner === 'B' ? 0 : 0.5;
for (const bonus of variants) {
  const rows = matches.filter(r => +r.bonus === bonus && baseline.has(matchKey(r)));
  const pairs = new Map();
  for (const row of rows) {
    const pair = `${row.raceA}/${row.raceB}`;
    const group = pairs.get(pair) ?? [];
    group.push(row);
    pairs.set(pair, group);
  }
  console.log(`Matches +${bonus}% · ${rows.length}/120 with control`);
  for (const [pair, games] of pairs) {
    const before = games.reduce((sum, r) => sum + points(baseline.get(matchKey(r)).winner), 0);
    const after = games.reduce((sum, r) => sum + points(r.winner), 0);
    console.log(`  ${pair}: ${games.length}/12, ${rate(before,games.length)}% → ${rate(after,games.length)}% (${rate(after-before,games.length)} pp)`);
  }
}

if (choicesFile) {
  const choices = load(choicesFile);
  const key = r => [r.bonus, r.raceA, r.raceB, r.size, r.mixB, r.seatA].join("/");
  const neutral = new Map(choices.filter(r => r.test === "balanced").map(r => [key(r), r]));
  const equal = r => Math.abs(r.costB / r.costA - 1) <= 0.05;
  for (const size of [5, 10, 20]) {
    const all = choices.filter(r => r.test === "choice" && +r.size === size && neutral.has(key(r)));
    const pairs = all.filter(r => equal(r) && equal(neutral.get(key(r))) &&
      Math.abs(r.costA / neutral.get(key(r)).costA - 1) <= 0.05);
    const tailored = pairs.reduce((sum, r) => sum + score(+r.margin), 0);
    const balanced = pairs.reduce((sum, r) => sum + score(+neutral.get(key(r)).margin), 0);
    console.log("Choice " + size + ": " + pairs.length + "/" + all.length +
      " matched, tailored " + rate(tailored, pairs.length) + "%, balanced " + rate(balanced, pairs.length) + "%");
  }
}
