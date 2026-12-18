// AI-239: writes the three P1 movement scripts (AI-221 format, AIREPLAY 1, plus the AI-239 `spawn <seat> <Role> <x> <y>` rows: extra units at tick 0 so a group has 10+ members;
// the oracle runner and the Quantum WorldParity add the same units, ids from nextId). The files are committed; this generator documents how they were built.
//   node unity/QuantumSim/Parity/gen-p1-movement.mjs
// Contact is avoided on purpose: Advance acquisition and strikes belong to combat (AI-241), so no hostile combat unit comes within 3 cells of any mover.
import { writeFileSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = f => fileURLToPath(new URL(f, import.meta.url));
const mapText = id => readFileSync(here(`../../Assets/AshAndIron/Maps/Resources/AshAndIronMaps/${id}.map.txt`), 'utf8');
function loadMap(id) {
  const rows = []; let base = {};
  for (const l of mapText(id).split('\n')) {
    const m = /^row (\d+) (\S+)/.exec(l); if (m) rows[+m[1]] = m[2];
    const b = /^base (human|orc) (\d+) (\d+)/.exec(l); if (b) base[b[1] === 'human' ? 0 : 1] = [+b[2], +b[3]];
  }
  return { rows, base, open: (x, y) => y >= 0 && y < rows.length && x >= 0 && x < rows[y].length && 'grb'.includes(rows[y][x]) };
}
// n open cells (3x3 open around each) nearest to (cx, cy), scanning y then x for ties, none shared
function cellsNear(map, cx, cy, n, skip = []) {
  const all = [];
  for (let y = 1; y < map.rows.length - 1; y++) for (let x = 1; x < map.rows[y].length - 1; x++) {
    let ok = true; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if (!map.open(x + dx, y + dy)) ok = false;
    if (ok && !skip.some(s => s[0] === x && s[1] === y)) all.push([x, y, (x - cx) ** 2 + (y - cy) ** 2]);
  }
  all.sort((a, b) => a[2] - b[2] || a[1] - b[1] || a[0] - b[0]);
  return all.slice(0, n).map(c => [c[0], c[1]]);
}
const M = (tick, seat, ids, x, y, extra) => [tick, seat, ids.includes(',') ? 'IssueGroup' : 'Issue', ids, x, y, 0, 0, 0, extra];
const range = (a, b) => Array.from({ length: b - a + 1 }, (_, i) => a + i).join(',');

function write(file, setup, settings, ticks, every, spawns, rows) {
  rows.sort((a, b) => a[0] - b[0]);
  const text = ['AIREPLAY 1', setup, settings, `ticks ${ticks}`, `every ${every}`, ...spawns.map(s => 'spawn ' + s.join(' ')), ...rows.map(r => 'cmd ' + r.join(' '))].join('\n') + '\n';
  writeFileSync(here(file), text);
}
const spawnAt = (seat, role, cells) => cells.map(c => [seat, role, c[0], c[1]]);

// A: First Land. Seat 0 gets 20 more blades (ids 12..31): group A = blades 5,6 + 12..21 (12 units) and group B = 22..31 (10 units) both cross the passage x 17..18, y 11..14 to
// the same cell (the second group's slots avoid the first group's targets), then an Advance back, a Retreat, a mixed group Advance (workers walk as Move), the single-order
// rejections. Seat 1 gets 10 grunts (ids 32..41) and walks inside its own half. Each ordered group is accepted as a whole, so every rejection leaves the state alone.
{
  const cells0 = [[5, 12], [6, 12], [7, 12], [5, 13], [6, 13], [7, 13], [5, 14], [6, 14], [7, 14], [6, 15], [5, 11], [6, 11], [7, 11], [8, 11], [8, 13], [9, 13], [9, 12], [9, 14], [6, 16], [7, 16]];
  const cells1 = [[29, 11], [30, 11], [29, 12], [30, 12], [29, 13], [30, 13], [29, 14], [30, 14], [29, 15], [30, 15]];
  const sp = [...spawnAt(0, 'Blade', cells0), ...spawnAt(1, 'Blade', cells1)];
  write('p1-movement-first-land.replay', 'setup human orc normal', 'settings first-land 500 180,110,60 0,0,0 0,0,0 0', 1800, 10, sp, [
    M(1, 0, '5,6,' + range(12, 21), 19, 13, 'Move'), M(3, 0, range(22, 31), 19, 13, 'Move'),
    M(2, 1, range(32, 41), 24, 18, 'Move'), M(2, 1, '8,9,10', 31, 20, 'Move'),
    M(0, 0, '1,5', 10, 10, 'Move'), M(0, 0, '2', 0, 0, 'Move'), M(0, 0, range(12, 14), 0, 0, 'Move'), M(0, 0, '5,5', 10, 10, 'Move'), M(0, 0, '5,35', 10, 10, 'Move'), M(0, 0, '7', 10, 10, 'Move'),
    M(0, 0, '2', 10, 10, 'Advance'), M(0, 0, '5', 0, 0, 'Retreat'), M(0, 0, '5,6', 0, 0, 'Unknown'),
    M(400, 0, '5,6,' + range(12, 21), 7, 13, 'Advance'), M(405, 0, range(22, 31), 8, 15, 'Advance'),
    M(700, 0, '2,3,4,5', 12, 10, 'Advance'), M(900, 0, '5,6,' + range(12, 31) + ',2,3,4', 0, 0, 'Retreat'),
    M(1000, 1, '8,9,10,' + range(32, 41), 0, 0, 'Retreat'), M(1200, 0, '22,23,24', 18, 12, 'Move'), M(1201, 0, '25,26', 18, 12, 'Move'), M(1250, 0, '27', 18, 12, 'Move'),
    M(1400, 0, '12,13', 25, 22, 'Advance'), M(1500, 0, '22', 3, 3, 'Move')
  ]);
}

// B: Ashford Crossing (88 x 40, file map: the A* route step), Dwarf vs Undead, two human seats. Seat 0 (base 6,11) takes 8 more blades (ids 21..28): a 17-unit group (9 start units + 8) crosses the map by Move, then Advance, then Retreat; seat 1 (base 81,28) takes 9 more units (ids 29..37) and moves a 16-unit group inside its own half.
{
  const m = loadMap('ashford-classic'), b0 = m.base[0], b1 = m.base[1];
  const c0 = cellsNear(m, b0[0] + 3, b0[1] + 3, 8, [b0]), c1 = cellsNear(m, b1[0] - 3, b1[1] - 3, 9, [b1]);
  const d0 = cellsNear(m, 40, 20, 1)[0], d1 = cellsNear(m, 22, 14, 1)[0], d2 = cellsNear(m, 70, 22, 1)[0], d3 = cellsNear(m, 60, 12, 1)[0];
  const sp = [...spawnAt(0, 'Blade', c0), ...spawnAt(1, 'Blade', c1)];
  const own0 = '2,3,4,5,6,12,13,14,15', own1 = '8,9,10,11,16,17,18,19,20'; // start units per seat (ids are interleaved on a file map)
  const g0 = own0 + ',' + range(21, 28), g1 = own1 + ',' + range(29, 34);
  write('p1-movement-ashford.replay', 'setup dwarf undead normal nocomputer', 'settings ashford-original 500 180,110,60 0,0,0 0,0,0 0', 2600, 10, sp, [
    M(1, 0, g0, d0[0], d0[1], 'Move'), M(1, 1, g1, d2[0], d2[1], 'Move'),
    M(500, 0, g0, d1[0], d1[1], 'Advance'), M(520, 1, range(29, 37), d3[0], d3[1], 'Advance'),
    M(900, 0, range(21, 28), d0[0], d0[1], 'Advance'), M(901, 0, '2,3,4,5,6', d0[0], d0[1], 'Move'),
    M(1300, 0, g0, 0, 0, 'Retreat'), M(1300, 1, g1, 0, 0, 'Retreat'),
    M(1400, 0, '1,2', d0[0], d0[1], 'Move'), M(1400, 0, '2', 0, 0, 'Move'), M(1400, 1, '2,3', d0[0], d0[1], 'Move'),
    M(1800, 0, range(21, 28), d2[0], d2[1], 'Move'), M(2100, 0, range(21, 28), 0, 0, 'Retreat')
  ]);
}

// C: Pinewatch Vale (112 x 64), Elf vs Orc, seat 1 flagged as the computer but not thinking. 90 extra units for seat 0 (ids 21..110): a group larger than the 81 slots is refused
// "no_room"; groups of 40 and 41 go to one destination (slots shared, the second avoids the first's cells), then a mixed Retreat. Seat 1 moves a few units.
{
  const m = loadMap('pinewatch-vale'), b0 = m.base[0], b1 = m.base[1];
  const c0 = cellsNear(m, b0[0] + 6, b0[1] + 6, 90, [b0]), c1 = cellsNear(m, b1[0] - 4, b1[1] - 4, 6, [b1]);
  const d0 = cellsNear(m, 30, 30, 1)[0], d1 = cellsNear(m, 55, 35, 1)[0], d2 = cellsNear(m, 95, 50, 1)[0];
  const sp = [...spawnAt(0, 'Blade', c0), ...spawnAt(1, 'Blade', c1)];
  write('p1-movement-pinewatch.replay', 'setup elf orc normal', 'settings pinewatch-vale 500 180,110,60 0,0,0 0,0,0 0', 2400, 10, sp, [
    M(1, 0, range(21, 110), d0[0], d0[1], 'Move'), M(2, 0, range(21, 60), d0[0], d0[1], 'Move'), M(3, 0, range(61, 101), d0[0], d0[1], 'Advance'),
    M(4, 1, range(111, 116) + ',8,9,10', d2[0], d2[1], 'Move'),
    M(600, 0, range(21, 60), d1[0], d1[1], 'Advance'), M(601, 0, '2,3,4,' + range(61, 80), d1[0], d1[1], 'Move'),
    M(1400, 0, range(21, 80), 0, 0, 'Retreat'), M(1401, 1, range(111, 116), 0, 0, 'Retreat')
  ]);
}
