// AI-138: writes the Phaser balance snapshot (read-only over src/) that the Unity balance guard compares.
// Usage: node unity/scripts/export-balance.mjs   ->  unity/Assets/AshAndIron/Data/phaser-values.json
// Output is flat (JsonUtility cannot read dictionaries) and deterministic (no timestamp), so a re-run is a clean diff.
//   rows:   per race and kind, stats + cost + train/build ticks (units.ts, economy.ts)
//   values: D-133 skirmish start (bank, start units, population, computer plan); Unity ports these in AI-143 / AI-135.
// Fails closed (exit 1, no file written) naming the file if a source cannot be loaded or parsed.
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const root = fileURLToPath(new URL('../../', import.meta.url));
const out = join(root, 'unity', 'Assets', 'AshAndIron', 'Data', 'phaser-values.json');
const fail = (file, reason) => { console.error(`AI138_EXPORT_FAILED file=${file} reason=${reason}`); process.exit(1); };
const files = ['units.ts', 'economy.ts', 'race-rules.ts', 'match-settings.ts'];
const mods = {};
for (const f of files) {
  try { mods[f] = await import(pathToFileURL(join(root, 'src', 'shared', f)).href); }
  catch (e) { fail('src/shared/' + f, e.message); }
}
const { unitStats } = mods['units.ts'];
const { buildings, training, trainingRule, STARTING_RESOURCES, BASE_POPULATION, FARM_POPULATION } = mods['economy.ts'];
const { defaultMatchSettings } = mods['match-settings.ts'];
if (!unitStats || !buildings || !training || typeof trainingRule !== 'function') fail('src/shared/units.ts|economy.ts', 'missing unitStats/buildings/training/trainingRule');
if (!STARTING_RESOURCES || !BASE_POPULATION || !FARM_POPULATION || typeof defaultMatchSettings !== 'function') fail('src/shared/economy.ts|match-settings.ts', 'missing start bank / population exports');

const rows = [];
for (const race of Object.keys(unitStats)) {
  for (const [kind, s] of Object.entries(unitStats[race])) {
    const b = buildings[kind];
    const t = training[kind] ? trainingRule(kind, race) : null;
    rows.push({
      race, kind, group: b ? 'building' : t ? 'unit' : 'other',
      health: s.health, damage: s.damage, armor: s.armor, range: s.range, speed: s.speed, cooldown: s.cooldown, radius: s.radius,
      gold: t ? t.gold : 0, wood: t ? (t.wood ?? 0) : (b ? (b.cost.wood ?? 0) : 0), stone: b ? (b.cost.stone ?? 0) : 0,
      ticks: t ? t.ticks : b ? b.ticks : 0
    });
  }
}

// Skirmish start values. The computer plans and the start ranks are not exported, so they are read from the server source text.
const values = [];
const put = (key, value) => values.push({ key, value });
for (const r of ['gold', 'wood', 'stone']) put('start.bank.' + r, STARTING_RESOURCES[r]);
put('pop.cap', defaultMatchSettings().populationCap); put('pop.perHall', BASE_POPULATION); put('pop.perFarm', FARM_POPULATION);
const read = async f => {
  try { return (await readFile(join(root, f), 'utf8')).split('\r').join(''); } catch (e) { return fail(f, e.message); }
};
const matchSrc = await read('src/server/match.ts');
const ranks = matchSrc.match(/const ranks[^=]*=\s*\[([\s\S]*?)\n\s*\]\n/);
const workers = matchSrc.match(/for \(const \[x, y\] of (\[\[[\s\S]*?\]\])\)/);
if (!ranks || !workers) fail('src/server/match.ts', 'start ranks not found');
const counts = { headquarters: 1, worker: [...workers[1].matchAll(/\[-?\d+, -?\d+\]/g)].length };
for (const m of ranks[1].matchAll(/\['(\w+)',/g)) counts[m[1]] = (counts[m[1]] ?? 0) + 1;
for (const [k, n] of Object.entries(counts).sort()) put('start.unit.' + k, n);
const compSrc = await read('src/server/computer.ts');
const plans = compSrc.match(/const plans = \{([\s\S]*?)\} as const/);
if (!plans) fail('src/server/computer.ts', 'plans block not found');
for (const m of plans[1].matchAll(/(easy|normal|hard): \{([^}]*)\}/g))
  for (const f of m[2].matchAll(/(\w+): (\d+)/g)) put('plan.' + m[1] + '.' + f[1], Number(f[2]));
if (!values.some(v => v.key === 'plan.normal.first') || !values.some(v => v.key === 'plan.hard.workers')) fail('src/server/computer.ts', 'plan fields not parsed');

await mkdir(dirname(out), { recursive: true });
await writeFile(out, JSON.stringify({
  source: [...files.map(f => 'src/shared/' + f), 'src/server/match.ts', 'src/server/computer.ts'], rows, values
}, null, 1) + '\n');
console.log(`AI138_EXPORT_SUCCEEDED rows=${rows.length} values=${values.length} path=unity/Assets/AshAndIron/Data/phaser-values.json`);
