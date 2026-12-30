import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';

// Run with Node from any directory. CampaignMap --check separately validates the export.
const defaultMap = new URL('../../../Assets/AshAndIron/Maps/Resources/AshAndIronMaps/c1-reedmarsh.map.txt', import.meta.url);
const rows = new Map();
const places = new Map();
const areas = new Map();
const blocks = new Set();
const key = (x, y) => `${x},${y}`;
for (const line of readFileSync(process.argv[2] ?? defaultMap, 'utf8').trim().split(/\r?\n/)) {
  const [kind, name, ...values] = line.split(' ');
  if (kind === 'row') rows.set(Number(name), values[0]);
  if (kind === 'place') places.set(name, values.map(Number));
  if (kind === 'area') areas.set(name, values.map(Number));
  if (kind === 'block') blocks.add(key(Number(name), Number(values[0])));
}

const tile = (x, y) => rows.get(y)?.[x];
const walkable = (x, y) => ['g', 'r', 'b'].includes(tile(x, y)) && !blocks.has(key(x, y));
const offsets = [[0, -1], [-1, 0], [1, 0], [0, 1], [-1, -1], [1, -1], [-1, 1], [1, 1]];
function distances(origin, open = walkable) {
  assert(open(...origin), `Path starts on a closed cell at ${origin}`);
  const queue = [origin];
  const result = new Map([[key(...origin), 0]]);
  for (const [x, y] of queue) {
    const distance = result.get(key(x, y));
    for (const [dx, dy] of offsets) {
      const next = key(x + dx, y + dy);
      if (result.has(next) || !open(x + dx, y + dy)) continue;
      if (dx && dy && !(open(x + dx, y) && open(x, y + dy))) continue;
      result.set(next, distance + 1);
      queue.push([x + dx, y + dy]);
    }
  }
  return result;
}

function rectangle(x, y, width, height) {
  return Array.from({ length: width * height }, (_, i) => [x + i % width, y + Math.floor(i / width)]);
}

function areaCells(name) {
  return rectangle(...areas.get(name)).filter(([x, y]) => walkable(x, y));
}

const reachable = distances(places.get('landing'));
for (const [name, cell] of places) assert(reachable.has(key(...cell)), `Unreachable place: ${name}`);
for (const name of areas.keys()) {
  const cells = areaCells(name);
  assert(cells.length > 0 && cells.every(cell => reachable.has(key(...cell))), `Unreachable area: ${name}`);
}

const camps = ['northwest_camp', 'middle_camp', 'east_camp'];
for (const name of ['landing', ...camps]) {
  const [x, y] = places.get(name);
  const room = distances([x, y], (i, j) => walkable(i, j) && Math.abs(i - x) <= 3 && Math.abs(j - y) <= 3);
  const fits = rectangle(x - 3, y - 3, 7, 7).some(([i, j]) =>
    [[4, 3], [3, 4]].some(([w, h]) => rectangle(i, j, w, h).every(cell => room.has(key(...cell)))));
  assert(fits, `No connected 12-unit formation at ${name}`);
  console.log(`ROOM ${name} ${room.size} connected cells within 3 cells, 12-unit rectangle fits`);
}

const dry = (x, y) => walkable(x, y) && tile(x, y) !== 'b';
const withoutBridge = distances(places.get('landing'), dry);
const bridgeCells = rectangle(0, 0, 64, 48).filter(cell => tile(...cell) === 'b');
const bridge = places.get('stone_bridge');
assert.equal(tile(...bridge), 'b', 'Stone bridge marker must stand on a bridge tile');
assert.equal(distances(bridge, (x, y) => tile(x, y) === 'b').size, bridgeCells.length, 'Expected one bridge');
assert(!withoutBridge.has(key(...places.get('watch_stone'))), 'Watch stone has a second land approach');
for (const [name, cell] of places) {
  if (name !== 'watch_stone' && name !== 'stone_bridge') {
    assert(withoutBridge.has(key(...cell)), `Bridge cut mainland place ${name} off`);
  }
}

// FirstMatchVisibility uses a Euclidean disc. Check any walkable guard position
// in the camp trigger rectangle and the two proposed causeway spawn rectangles.
const inSight = ([x, y], cells, radius) => cells.some(([i, j]) => (x - i) ** 2 + (y - j) ** 2 <= radius ** 2);
const campCells = new Map(camps.map(name => [name, areaCells(name)]));
const guardCells = [...campCells.values(), areaCells('middle_causeway'), areaCells('east_causeway')].flat();
const scoutSight = 9;
const guardSight = 6;
const scoutSees = origin => camps.filter(name => inSight(origin, campCells.get(name), scoutSight));
assert(areaCells('start').every(cell => scoutSees(cell).length === 0), 'Camp visible from the start formation');
const firstLooks = new Map([
  ['northwest_bank', 'northwest_camp'],
  ['middle_causeway', 'middle_camp'],
  ['east_bank', 'east_camp'],
  ['rear_lookout', 'east_camp'],
]);
for (const [name, cell] of places) {
  const visible = scoutSees(cell);
  if (firstLooks.has(name)) assert.deepEqual(visible, [firstLooks.get(name)], `Wrong first view from ${name}`);
  if (['west_causeway', 'fork', 'back_entry', 'back_pool', 'back_bend', 'back_exit'].includes(name)) {
    assert.deepEqual(visible, [], `Early camp sight from ${name}`);
  }
  if (camps.includes(name)) assert.deepEqual(visible, [name], `Camp reveals another camp from ${name}`);
  const stoneVisible = inSight(cell, [places.get('watch_stone')], scoutSight);
  console.log(`SIGHT ${name} ${visible.join(', ') || 'no camp'}${stoneVisible ? '; watch stone' : ''}`);
}

const safeDry = (x, y) => dry(x, y) && !inSight([x, y], guardCells, guardSight);
const back = ['fork', 'back_entry', 'back_pool', 'back_bend', 'back_exit', 'rear_lookout'];
const direct = ['fork', 'middle_causeway', 'middle_camp', 'east_causeway', 'east_bank', 'east_camp'];
function measure(route, open = walkable) {
  let total = 0;
  for (let i = 1; i < route.length; i++) {
    const from = route[i - 1];
    const to = route[i];
    const steps = distances(places.get(from), open).get(key(...places.get(to)));
    assert(steps !== undefined, `No path from ${from} to ${to}`);
    total += steps;
    console.log(`WALK ${from} -> ${to}: ${steps} cells, ${(steps * 9 / 20).toFixed(1)} s`);
  }
  return total;
}

measure(['landing', 'west_causeway', 'northwest_bank', 'northwest_camp', 'fork']);
measure(['middle_camp', 'stone_bridge', 'watch_stone']);
const directSteps = measure(direct);
const backSteps = measure(back, safeDry) + measure(['rear_lookout', 'east_camp'], dry);
console.log(`ROUTES fork -> east_camp: direct ${directSteps} cells, back ${backSteps} cells`);
console.log(`REEDMARSH_OK places=${places.size} areas=${areas.size} bridge_cells=${bridgeCells.length}`);
