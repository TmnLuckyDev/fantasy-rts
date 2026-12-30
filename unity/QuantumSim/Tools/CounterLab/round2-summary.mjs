import { readdirSync, readFileSync } from 'node:fs';

const [mode, ...runs] = process.argv.slice(2);
const folder = new URL('./obj/round2/', import.meta.url);
const files = readdirSync(folder);

function load(prefix) {
  const shards = files.filter(name => name.startsWith(prefix + '-') && /-[0-3]\.csv$/.test(name));
  if (shards.length !== 4) throw new Error('Expected four CSV shards for ' + prefix);
  return shards.flatMap(name => {
    const [header, ...lines] = readFileSync(new URL(name, folder), 'utf8').trimEnd().split(/\r?\n/);
    const fields = header.split(',');
    return lines.map(line => {
      const values = line.split(',');
      if (fields.length !== values.length) throw new Error('Truncated row in ' + name);
      return Object.fromEntries(fields.map((field, i) => [field, values[i]]));
    });
  });
}

function groups(rows, key) {
  const result = new Map();
  for (const row of rows) {
    const group = key(row);
    if (!result.has(group)) result.set(group, []);
    result.get(group).push(row);
  }
  return result;
}

const average = values => values.reduce((a, b) => a + b, 0) / values.length;
const percent = value => (100 * value).toFixed(1);
const matchScore = row => row.winner === 'A' ? 1 : row.winner === 'B' ? 0 : 0.5;
const arenaScore = row => (+row.result + 1) / 2;
const pair = row => row.raceA + '/' + row.raceB;
const seatScore = rows => {
  if (rows.length !== 2 || new Set(rows.map(r => r.seatA)).size !== 2)
    throw new Error('Expected both seats for ' + JSON.stringify(rows));
  return average(rows.map(matchScore));
};

function stats(values) {
  const mean = average(values);
  const sd = Math.sqrt(values.reduce((sum, v) => sum + (v - mean) ** 2, 0) / (values.length - 1));
  // Two-sided Student t critical values, rounded up for each bucket.
  const n = values.length;
  const t = n >= 500 ? 1.97 : n >= 100 ? 1.99 : n >= 40 ? 2.03 : n >= 20 ? 2.10 : n >= 10 ? 2.27 : 2.78;
  const unseenDifference = sd === 0 ? 1 - 0.025 ** (1 / n) : 0;
  return [mean, Math.max(unseenDifference, t * sd / Math.sqrt(n))];
}

function winRate(values) {
  const mean = average(values);
  const n = values.length;
  const z = 1.96;
  const scale = 1 + z * z / n;
  const center = (mean + z * z / (2 * n)) / scale;
  const width = z * Math.sqrt((mean * (1 - mean) + z * z / (4 * n)) / n) / scale;
  return [mean, Math.max(0, center - width), Math.min(1, center + width)];
}

if (mode === 'noise' || mode === 'matches') {
  const baseline = runs[0].split(',').flatMap(load).filter(r => r.table === '0-0-0');
  const candidates = runs.slice(1).flatMap(load).filter(r => mode === 'noise' || r.table !== '0-0-0');
  for (const [table, variants] of groups(candidates, r => r.table)) {
    for (const [matchup, current] of groups(variants, pair)) {
      const groupKey = mode === 'noise' ? r => r.scenario : r => r.panel + '/' + r.scenario;
      const control = groups(baseline.filter(r => pair(r) === matchup), groupKey);
      const comparisons = [...groups(current, groupKey)].map(([key, rows]) =>
        [seatScore(control.get(key)), seatScore(rows)]);
      const before = comparisons.map(([a]) => a);
      const after = comparisons.map(([, b]) => b);
      const [delta, width] = stats(comparisons.map(([a, b]) => b - a));
      console.log([table, matchup, comparisons.length, percent(average(before)), percent(average(after)),
        percent(delta), percent(width)].join('\t'));
    }
  }
} else if (mode === 'arena') {
  for (const [table, rows] of groups(runs.flatMap(load), r => r.table)) {
    const panes = [];
    for (const test of ['pure', 'larger']) for (const target of [0, 2, 1]) {
      const subset = rows.filter(r => r.test === test && +r.mixB === target);
      const score = r => +r.result === (test === 'pure' ? 1 : -1) ? 1 : 0;
      panes.push(percent(average(subset.map(score))) + ' (' + subset.length + ')');
    }
    console.log([table, ...panes].join('\t'));
  }
} else if (mode === 'precision') {
  const rows = runs.flatMap(load);
  const key = r => [r.test, r.mixB, r.scenario].join('/');
  const control = groups(rows.filter(r => r.table === '0-0-0'), key);
  for (const [table, variants] of groups(rows, r => r.table)) {
    for (const [pane, cases] of groups(variants, r => r.test + '/' + r.mixB)) {
      const groupsByOpening = [...groups(cases, key)];
      const won = r => +r.result === (r.test === 'pure' ? 1 : -1) ? 1 : 0;
      const observed = groupsByOpening.map(([, games]) => {
        if (games.length !== 2 || new Set(games.map(r => r.seatA)).size !== 2)
          throw new Error('Expected two seats for each arena scenario.');
        return average(games.map(won));
      });
      const [rate, low, high] = winRate(observed);
      const draws = average(cases.map(r => +r.result === 0 ? 1 : 0));
      const [delta, width] = stats(groupsByOpening.map(([scenario], i) =>
        observed[i] - average(control.get(scenario).map(won))));
      console.log([table, pane, observed.length, percent(rate), percent(low), percent(high), percent(draws),
        percent(delta), percent(width)].join('\t'));
    }
  }
} else if (mode === 'guards') {
  for (const [table, variants] of groups(runs.flatMap(load), r => r.table)) {
    for (const [test, rows] of groups(variants, r => r.test)) {
      const winningResult = test === 'larger' ? -1 : 1;
      const against = [...groups(rows, r => r.raceB)].map(([race, games]) =>
        [race, average(games.map(r => +r.result === winningResult))]);
      if (against.length !== 5) throw new Error('Expected all five opponents for ' + table);
      console.log([table, test, rows.length, percent(average(against.map(([, rate]) => rate))),
        ...against.map(([race, rate]) => race + '=' + percent(rate))].join('\t'));
    }
  }
} else if (mode === 'scripts') {
  const cases = groups(runs.flatMap(load), r => r.difficulty + '/' + r.script);
  for (const [name, rows] of cases) {
    const offsets = groups(rows, r => r.offset);
    if (offsets.size !== 5) throw new Error('Expected five start offsets for ' + name);
    const trials = [...offsets.values()].map(games => {
      const before = games.find(r => r.table === '0-0-0');
      const after = games.find(r => r.table === 'live');
      if (!before || !after || games.length !== 2) throw new Error('Expected one control and one treatment');
      return { seconds: (+after.ticks - +before.ticks) / 20, changed: before.winner !== after.winner };
    });
    console.log([name, average(trials.map(t => t.seconds)).toFixed(2),
      average(trials.map(t => Math.abs(t.seconds))).toFixed(2), trials.filter(t => t.changed).length].join('\t'));
  }
} else if (mode === 'choices') {
  for (const [table, rows] of groups(runs.flatMap(load), r => r.table)) {
    const key = r => [pair(r), r.size, r.mixB, r.seatA].join('/');
    const balanced = new Map(rows.filter(r => r.test === 'balanced').map(r => [key(r), r]));
    const matched = rows.filter(r => r.test === 'choice' && balanced.has(key(r))
      && Math.abs(r.costA / balanced.get(key(r)).costA - 1) <= 0.05
      && Math.abs(r.costB / r.costA - 1) <= 0.05
      && Math.abs(r.costB / balanced.get(key(r)).costA - 1) <= 0.05);
    for (const [target, subset] of groups(matched, r => r.mixB)) {
      const neutral = subset.map(r => balanced.get(key(r)));
      const metrics = armies => {
        const sum = (field, length) => armies.reduce((total, row) => {
          row[field].split(':').forEach((value, i) => total[i] += +value);
          return total;
        }, Array(length).fill(0));
        const firstHit = Array(8).fill(0), victim = Array(8).fill(0);
        for (const row of armies) if (+row.firstAttacker >= 0) {
          firstHit[+row.firstAttacker]++;
          victim[(+row.firstAttacker < 4 ? 4 : 0) + +row.firstTarget]++;
        }
        return [percent(average(armies.map(arenaScore))), sum('compositionA', 4).join(':'),
          victim.join(':'),
          firstHit.join(':'), sum('firstContactsA', 16).join(':')].join(' ');
      };
      console.log([table, target, subset.length, metrics(subset), metrics(neutral)].join('\t'));
    }
  }
} else {
  throw new Error('Expected noise, matches, arena, precision, guards, scripts or choices.');
}
