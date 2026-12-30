import assert from 'node:assert/strict';
import { execFileSync } from 'node:child_process';
import { constants, copyFileSync, existsSync, mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const read = path => readFileSync(path, 'utf8').replace(/\r\n/g, '\n');
const root = fileURLToPath(new URL('../../../../../', import.meta.url));
const tool = join(root, 'unity/QuantumSim/Tools/CampaignMap');
const scratch = join(root, '.tmp/ai-544/verify');
const resourceName = 'c1-narrows.map.txt';
const resource = join(root, 'unity/Assets/AshAndIron/Maps/Resources/AshAndIronMaps', resourceName);
const drawing = process.argv[3] ?? join(tool, 'maps/c1-narrows.txt');
const draft = process.argv[2] === '--draft';
const write = process.argv[2] === '--write';
assert(process.argv.length === 2 || write || draft, 'use --write or --draft <drawing>');
mkdirSync(scratch, { recursive: true });

function campaignMap(...args) {
  return execFileSync('dotnet', ['run', '-c', 'Release', '--project', tool, '--', drawing,
    '--out', scratch, ...args], { encoding: 'utf8' });
}

// AI-521 validates all land markers from the human start, including the orc
// start. Keep its naval validation and terrain export intact. Promote only the
// detached-shore metadata that the validator cannot represent.
campaignMap('--png', join(scratch, 'layout.png'));
const toolResult = campaignMap('--check').trim().split(/\r?\n/).at(-1);
assert.match(toolResult, /^CAMPAIGN_MAP_OK .*warnings=0$/);
console.log(toolResult);
const exported = read(join(scratch, resourceName)).split('checksum fnv1a32 ')[0];
const detached = read(drawing).split('\n').filter(line => line.startsWith('#@ ')).map(line => line.slice(3));
const orcBase = detached.shift();
assert.match(orcBase, /^base orc \d+ \d+$/);
assert(detached.every(line => /^(place|area) [a-z_0-9]+ (\d+ ?)+$/.test(line)));
const body = exported.replace(/^base orc .*$/m, orcBase) + detached.join('\n') + '\n';
let hash = 0x811c9dc5;
for (const byte of Buffer.from(body)) hash = Math.imul(hash ^ byte, 0x01000193);
const fullMap = body + 'checksum fnv1a32 ' + (hash >>> 0).toString(16).padStart(8, '0') + '\n';

const rows = new Map(), places = new Map(), areas = new Map(), blocks = new Set();
const props = [];
const key = (x, y) => y * 72 + x;
for (const line of body.trim().split('\n')) {
  const [type, name, ...values] = line.split(' ');
  const numbers = values.map(Number);
  switch (type) {
    case 'row': rows.set(Number(name), values[0]); break;
    case 'base': places.set('start_' + name, numbers); break;
    case 'place': assert(!places.has(name), name); places.set(name, numbers); break;
    case 'area': assert(!areas.has(name), name); areas.set(name, numbers); break;
    case 'block': blocks.add(key(Number(name), numbers[0])); break;
    case 'prop': props.push([name, ...numbers.slice(0, 2)]); break;
  }
}
assert.equal(rows.size, 48);
assert([...rows.values()].every(row => row.length === 72));
const tile = (x, y) => rows.get(y)?.[x];
const land = (x, y) => ['g', 'r'].includes(tile(x, y)) && !blocks.has(key(x, y));
const water = (x, y) => tile(x, y) === 'w';
const point = name => places.get(name);
const directions = [[0, 1], [1, 0], [0, -1], [-1, 0], [1, 1], [1, -1], [-1, 1], [-1, -1]];
function flood(origin, open) {
  assert(open(...origin), 'blocked origin ' + origin);
  const cells = [origin], distances = new Map([[key(...origin), 0]]);
  for (const [x, y] of cells) {
    for (const [dx, dy] of directions) {
      const nx = x + dx, ny = y + dy, id = key(nx, ny);
      if (!open(nx, ny) || distances.has(id)) continue;
      if (dx && dy && !(open(nx, y) && open(x, ny))) continue;
      distances.set(id, distances.get(key(x, y)) + 1);
      cells.push([nx, ny]);
    }
  }
  return { cells, distances, has: (x, y) => open(x, y) && distances.has(key(x, y)) };
}
function rectangle(x, y, width, height, open) {
  for (let dy = 0; dy < height; dy++) for (let dx = 0; dx < width; dx++) {
    if (!open(x + dx, y + dy)) return false;
  }
  return true;
}
function contains(area, x, y) {
  const [a, b, w, h] = areas.get(area);
  return x >= a && x < a + w && y >= b && y < b + h;
}
const sq = ([x, y], [a, b]) => (x - a) ** 2 + (y - b) ** 2;
const home = flood(point('aldren'), land);
const island = flood(point('beacon_landing'), land);
const east = flood(point('short_landing'), land);
const sea = flood(point('sea_fisher_ferry'), water);
const shores = [home, island, east];
assert(!home.has(...point('beacon')) && !home.has(...point('ore_shed_1')) &&
  !island.has(...point('short_landing')), 'a land crossing bypasses the fleet');
for (const [name, xy] of places) {
  assert((name.startsWith('sea_') ? sea.has(...xy) : shores.some(shore => shore.has(...xy))),
    name + ' unreachable');
}
for (const [name] of areas) {
  assert(shores.some(shore => shore.cells.some(xy => contains(name, ...xy))), name + ' has no reachable land');
}
for (let y = 0; y < 48; y++) for (let x = 0; x < 72; x++) {
  if (land(x, y)) assert(shores.filter(shore => shore.has(x, y)).length === 1, 'stranded or joined land at ' + [x, y]);
}

const homeBuildings = ['town_hall', 'barracks', 'range', 'stables', 'farm_west', 'farm_east', 'harbor'];
const eastBuildings = ['tower_north', 'tower_south', 'ore_shed_1', 'ore_shed_2', 'ore_shed_3'];
const buildingCells = new Set([...homeBuildings, ...eastBuildings].map(name => key(...point(name))));
const clear = (x, y) => land(x, y) && !buildingCells.has(key(x, y));
const [hx, hy] = point('harbor');
assert(directions.slice(0, 4).some(([dx, dy]) => [1, 2, 3].some(d => water(hx + dx * d, hy + dy * d))),
  'Harbor fails the coast rule');
for (const [type, resourceTile] of [['gold', 'm'], ['stone', 'q'], ['wood', 'f']]) {
  assert(home.cells.some(([x, y]) => directions.slice(0, 4).some(([dx, dy]) => tile(x + dx, y + dy) === resourceTile)),
    type + ' lacks a reachable gather edge');
}
for (const name of ['aldren', 'start_orc', 'dock_guards', 'garrison', 'short_landing', 'outer_landing',
  'beacon_landing', 'sea_warship_1', 'sea_warship_2', 'sea_warship_hard']) {
  const center = point(name);
  const open = name.startsWith('sea_') ? water : clear;
  const room = flood(center, (x, y) => open(x, y) && Math.abs(center[0] - x) <= 3 && Math.abs(center[1] - y) <= 3);
  assert(room.cells.some(([x, y]) => rectangle(x, y, 4, 3, room.has) || rectangle(x, y, 3, 4, room.has)),
    name + ' lacks a contiguous 12-cell formation');
  console.log('ROOM', name, room.cells.length);
}

// A connected 4x4 envelope through the strait and to every berth, within
// the ferry's seven-cell unload radius for each named landing.
const broad = (x, y) => rectangle(x, y, 4, 4, water);
const lane = flood([28, 20], broad);
for (const [boat, shore] of [
  ['sea_fisher_ferry', 'fisher_landing'], ['sea_oll_boat', 'oll_landing'],
  ['sea_beacon_landing', 'beacon_landing'], ['sea_short_landing', 'short_landing'],
  ['sea_outer_landing', 'outer_landing'], ['sea_moorings', 'moorings'],
  ['sea_harbor'], ['sea_warship_1'], ['sea_warship_2'], ['sea_warship_hard']
]) {
  const [x, y] = point(boat);
  assert(lane.cells.some(([a, b]) => x >= a && x < a + 4 && y >= b && y < b + 4), boat + ' pinches the 4x4 lane');
  if (shore) assert(sq(point(boat), point(shore)) <= 49, shore + ' is outside ferry unload range');
}
for (const [boat, shore] of [['sea_fisher_ferry', 'fisher_landing'], ['sea_oll_boat', 'oll_landing']]) {
  assert(sq(point(boat), point(shore)) <= 4, boat + ' is beyond boarding reach');
}

// Test even the most permissive unload geometry. Landing in an overlooked
// cove or across a rocky lip must still send the party through a landing area.
for (const [boat, shore] of [
  ['sea_short_landing', 'short_landing'], ['sea_outer_landing', 'outer_landing'],
  ['sea_beacon_landing', 'beacon_landing']
]) {
  const local = shore === 'beacon_landing' ? island : east;
  const slots = local.cells.filter(xy => clear(...xy) && sq(xy, point(boat)) <= 49 && sq(xy, point(shore)) <= 36);
  assert(slots.length >= 12, shore + ' cannot unload a group of twelve at its berth');
  console.log('UNLOAD', shore, slots.length);
}
const legalEast = east.cells.filter(xy => sea.cells.some(wet => sq(xy, wet) <= 49));
const inLanding = xy => contains('short_landing', ...xy) || contains('outer_landing', ...xy);
const ironInterior = flood(point('garrison'), (x, y) => clear(x, y) && !inLanding([x, y]));
const bypasses = legalEast.filter(xy => ironInterior.has(...xy));
console.log('LANDING_BYPASSES', bypasses.length, 'first', bypasses[0] ?? '-');
for (const name of ['ore_shed_1', 'ore_shed_2', 'ore_shed_3']) {
  assert(sea.cells.every(wet => sq(point(name), wet) > 49), name + ' within seven cells of sea');
}

const sightTargets = ['fisher_landing', 'sea_fisher_ferry', 'gammer_oll', 'sea_oll_boat', 'beacon',
  'sea_moorings', 'tower_north', 'tower_south', 'garrison', 'ore_shed_1', 'ore_shed_2', 'ore_shed_3'];
const secrets = ['gammer_oll', 'sea_oll_boat', 'beacon', 'tower_north', 'tower_south',
  'captives', 'ore_shed_1', 'ore_shed_2', 'ore_shed_3'];
const startArea = home.cells.filter(xy => contains('shore_camp', ...xy));
const approaches = ['fisher_landing', 'sea_fisher_ferry', 'sea_harbor', 'sea_short_landing', 'sea_outer_landing'];
const beaconDetour = Math.min(...[point('sea_short_landing'), point('sea_outer_landing')].map(to => {
  const from = point('sea_fisher_ferry');
  const outbound = flood(from, water).distances;
  const inbound = flood(to, water).distances;
  const route = outbound.get(key(...to));
  return Math.min(...sea.cells.filter(xy => sq(xy, point('beacon')) <= 36)
    .map(xy => outbound.get(key(...xy)) + inbound.get(key(...xy)) - route));
}));
console.log('BEACON_SIGHT_DETOUR_CELLS', beaconDetour);
for (const name of secrets) assert(startArea.every(xy => sq(xy, point(name)) > 81), name + ' visible at opening');
for (const view of ['aldren', 'harbor', 'fisher_landing', 'fisher_hut', 'oll_landing', 'sea_beacon_landing',
  'beacon', ...approaches.slice(1), 'short_landing', 'outer_landing', 'dock_guards', 'garrison']) {
  const visible = sightTargets.filter(name => sq(point(view), point(name)) <= 36);
  console.log('SIGHT', view, visible.join(', ') || '-');
}

for (const route of [
  ['aldren', 'harbor', 'fisher_landing'], ['aldren', 'fisher_hut', 'gammer_oll', 'oll_landing'],
  ['beacon_landing', 'beacon'], ['short_landing', 'moorings', 'dock_guards', 'garrison'],
  ['outer_landing', 'garrison'], ['garrison', 'ore_shed_1', 'ore_shed_2', 'ore_shed_3', 'tam', 'captives', 'corven'],
  ['sea_fisher_ferry', 'sea_short_landing'], ['sea_fisher_ferry', 'sea_outer_landing'],
  ['sea_fisher_ferry', 'sea_beacon_landing'], ['sea_beacon_landing', 'sea_short_landing']
]) {
  const durations = route.slice(1).map((to, i) => {
    const open = to.startsWith('sea_') ? water : land;
    const steps = flood(point(route[i]), open).distances.get(key(...point(to)));
    assert(Number.isInteger(steps), 'missing route ' + route);
    const ticks = to.startsWith('sea_') ? 7 : 9;
    return (steps * ticks / 20).toFixed(1);
  });
  console.log('PACE_SECONDS', route.join(' > '), durations.join(' / '));
}

if (!draft) {
  assert.equal(bypasses.length, 0, 'unmarked landing bypasses the intended approaches');
  for (const [landing, other] of [['short_landing', 'outer_landing'], ['outer_landing', 'short_landing']]) {
    const route = flood(point(landing), (x, y) => clear(x, y) && !contains(other, x, y));
    assert(route.has(...point('garrison')), landing + ' depends on the other landing');
  }
  assert(beaconDetour >= 4, 'beacon is visible without a meaningful detour from a direct crossing');
  if (write) {
    writeFileSync(resource, fullMap, 'utf8');
    // Keep an existing Unity asset identity stable across regenerations.
    if (!existsSync(resource + '.meta')) {
      copyFileSync(join(scratch, resourceName + '.meta'), resource + '.meta', constants.COPYFILE_EXCL);
    }
  } else {
    assert.equal(read(resource), fullMap, 'checked-in resource differs from the verified export');
  }
}
console.log((draft ? 'NARROWS_DRAFT_MEASURED ' : 'NARROWS_MAP_CHECK_OK ') + fullMap.trim().split('\n').at(-1));
