import { readFileSync } from 'node:fs';

// Run CampaignMap with --check first to verify the export matches the drawing.
const path = process.argv[2] ?? new URL('../../../../Assets/AshAndIron/Maps/Resources/AshAndIronMaps/c1-delve.map.txt', import.meta.url);
const rows = new Map(), places = new Map(), areas = new Map(), blocks = new Set();
const props = [];
const key = (x, y) => x + ',' + y;
for (const line of readFileSync(path, 'utf8').trim().split(/\r?\n/)) {
  const [type, name, ...values] = line.split(' ');
  const numbers = values.map(Number);
  switch (type) {
    case 'row': rows.set(Number(name), values[0]); break;
    case 'base': places.set('start_' + name, numbers); break;
    case 'place': places.set(name, numbers); break;
    case 'area': areas.set(name, numbers); break;
    case 'block': blocks.add(key(Number(name), numbers[0])); break;
    case 'prop': props.push([name, ...numbers.slice(0, 2)]); break;
  }
}
function open(x, y) {
  return ['r', 'g'].includes(rows.get(y)?.[x]) && !blocks.has(key(x, y));
}

const directions = [[0, 1], [1, 0], [0, -1], [-1, 0], [1, 1], [1, -1], [-1, 1], [-1, -1]];
function flood(origin, include = () => true) {
  const allowed = (x, y) => open(x, y) && include(x, y);
  const cells = allowed(...origin) ? [origin] : [];
  const distance = new Map(cells.map(([x, y]) => [key(x, y), 0]));
  for (const [x, y] of cells) {
    for (const [dx, dy] of directions) {
      const nx = x + dx, ny = y + dy, id = key(nx, ny);
      if (distance.has(id) || !allowed(nx, ny)) continue;
      if (dx && dy && !(allowed(nx, y) && allowed(x, ny))) continue;
      distance.set(id, distance.get(key(x, y)) + 1);
      cells.push([nx, ny]);
    }
  }
  return { cells, distance };
}
function inArea(name, x, y) {
  const [left, bottom, width, height] = areas.get(name);
  return x >= left && x < left + width && y >= bottom && y < bottom + height;
}
function before(name) {
  return flood(places.get('start_human'), (x, y) => !inArea(name, x, y));
}
const reachable = flood(places.get('start_human'));
function length(from, to) {
  return flood(places.get(from)).distance.get(key(...places.get(to)));
}
let failures = 0;
function expect(condition, message) {
  if (!condition) {
    failures++;
    console.error('FAIL ' + message);
  }
}
for (const [name, point] of places) expect(reachable.distance.has(key(...point)), name + ' unreachable');
for (const name of areas.keys()) expect(reachable.cells.some(([x, y]) => inArea(name, x, y)), name + ' has no reachable cell');

const staging = ['start_human', 'start_orc', 'road_guards', 'haul_guards', 'prison_guards', 'strongroom_guards',
  'rock_face_guards', 'cage_guards', 'captain', 'chase_cells', 'chase_haulage', 'chase_drain', 'exit'];
for (const name of staging) {
  const point = places.get(name);
  const [cx, cy] = point;
  const { cells, distance } = flood(point, (x, y) => Math.abs(x - cx) <= 3 && Math.abs(y - cy) <= 3);
  const formation = cells.some(([x, y]) => [[4, 3], [3, 4]].some(([width, height]) =>
    Array.from({ length: width * height }, (_, i) => {
      return distance.has(key(x + i % width, y + Math.floor(i / width)));
    }).every(Boolean)));
  console.log('ROOM', name, cells.length, formation ? 'rectangle' : 'irregular');
  expect(formation, name + ' has no clear 12-cell formation within 3 cells');
}

const cuts = [
  ['guarded_road', ['mine_entrance', 'aldren', 'villagers', 'orc_cages', 'exit']],
  ['mine_entrance', ['haul_guards', 'strongroom', 'aldren', 'villagers', 'orc_cages', 'exit']],
  ['prison_approach', ['prison_guards', 'aldren', 'hob', 'villagers', 'orc_cages', 'exit']],
  ['prison', ['aldren', 'hob', 'villagers', 'orc_cages', 'exit']],
  ['rock_face_approach', ['tam', 'villagers', 'orc_cages', 'exit']],
  ['rock_face', ['villagers', 'orc_cages', 'exit']],
  ['lower_fork', ['orc_cages', 'exit']],
  ['strongroom_approach', ['strongroom']],
  ['cage_approach', ['orc_cages']],
  ['back_tunnel_approach', ['exit']],
  ['back_tunnel', ['exit']],
  ['aldren_door', ['aldren']],
  ['hob_door', ['hob']]
];
for (const [gate, targets] of cuts) {
  if (!areas.has(gate)) {
    expect(false, 'missing ' + gate + ' cut');
    continue;
  }
  const {distance} = before(gate);
  for (const target of targets) expect(!distance.has(key(...places.get(target))), gate + ' bypass to ' + target);
}
for (const branch of ['strongroom_approach', 'cage_approach']) {
  expect(before(branch).distance.has(key(...places.get('exit'))), branch + ' is mandatory');
}
for (const [door, otherPrisoner] of [['aldren_door', 'hob'], ['hob_door', 'aldren']]) {
  if (!areas.has(door)) continue;
  expect(before(door).distance.has(key(...places.get(otherPrisoner))), door + ' closes both cells');
}

// FirstMatchVisibility uses circular sight without occlusion. Sweep every
// reachable cell before each approach, including the other branches.
const scoutSight = 9;
function nearest(cells, targets) {
  let closest = Infinity, at, landmark;
  for (const [x,y] of cells) for (const [name,tx,ty] of targets) {
    const squared = (x-tx)**2+(y-ty)**2;
    if (squared < closest) {
      closest = squared; at = key(x,y); landmark = name;
    }
  }
  return { closest: Math.sqrt(closest), at, landmark };
}
const sight = [
  ['prison_approach', ['aldren', 'hob'], ['fence_a', 'chain_floor']],
  ['strongroom_approach', ['strongroom_guards', 'strongroom'], ['crate', 'barrel', 'fence_a', 'fence_b']],
  ['rock_face_approach', ['tam', 'villagers'], []],
  ['cage_approach', ['orc_cages', 'gorak', 'cage_guards'], ['fence_a', 'fence_b', 'chain_floor']],
  ['back_tunnel_approach', ['back_tunnel', 'exit'], []],
  ['back_tunnel', ['exit'], ['tuft_b', 'bush_b']]
];
const landmarkAreas = {
  prison_approach: 'prison',
  strongroom_approach: 'strongroom',
  cage_approach: 'orc_cages',
  back_tunnel: 'exit'
};
for (const [gate, names, art] of sight) {
  const markers = names.map(name => [name, ...places.get(name)]);
  const scenery = props.filter(([kind,x,y]) => art.includes(kind) && inArea(landmarkAreas[gate], x,y));
  const result = nearest(before(gate).cells, markers.concat(scenery));
  console.log('FOG', gate, result.closest.toFixed(2), result.at, result.landmark);
  expect(result.closest > scoutSight, result.landmark + ' visible before ' + gate + ' from ' + result.at);
  expect(nearest(reachable.cells.filter(([x,y]) => inArea(gate,x,y)), markers).closest <= scoutSight,
    'no landmark in Scout sight from ' + gate);
}
const views = ['start_human', 'road_guards', 'mine_entrance', 'haul_guards', 'strongroom_turn', 'strongroom',
  'prison_guards', 'rock_face_guards', 'lower_fork', 'captain', 'orc_cages', 'chase_drain', 'back_tunnel', 'exit'];
const landmarks = ['road_guards', 'mine_entrance', 'haul_guards', 'aldren', 'hob', 'strongroom', 'tam',
  'villagers', 'orc_cages', 'gorak', 'back_tunnel', 'exit'];
for (const view of views) {
  const [x, y] = places.get(view);
  const visible = landmarks.filter(name => {
    const [tx, ty] = places.get(name);
    return (x - tx) ** 2 + (y - ty) ** 2 <= scoutSight ** 2;
  });
  console.log('VIEW', view, visible.join(' ') || '(none)');
}
const legs = [
  ['start_human','road_guards'], ['road_guards','mine_entrance'], ['mine_entrance','haul_guards'],
  ['haul_guards','prison_guards'], ['prison_guards','aldren'], ['aldren','hob'],
  ['haul_guards','strongroom_turn'], ['strongroom_turn','strongroom_guards'], ['strongroom_guards','strongroom'],
  ['prison_guards','rock_face_guards'], ['rock_face_guards','tam'], ['tam','villagers'],
  ['villagers','lower_fork'], ['lower_fork','captain'], ['captain','cage_guards'], ['cage_guards','orc_cages'],
  ['orc_cages','gorak'], ['orc_cages','lower_fork'], ['lower_fork','chase_drain'], ['chase_drain','back_tunnel'],
  ['back_tunnel','exit'], ['prison_guards','chase_cells'], ['chase_cells','chase_haulage']
];
for (const [from,to] of legs) console.log('WALK', from, to, (length(from,to)*.45).toFixed(1), 's');
if (failures) process.exitCode = 1;
else console.log('DELVE_MAP_CHECK_OK');
