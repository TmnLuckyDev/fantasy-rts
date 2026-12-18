// AI-241: writes the three P1 combat scripts (AI-221 format, AIREPLAY 1, with the AI-239 `spawn <seat> <Role> <x> <y>` header rows). The files are committed; this generator documents how
// they were built.   node unity/QuantumSim/Parity/gen-p1-combat.mjs
// Covered: melee against melee, ranged against melee (arrows in flight), a mixed 20 against 20, an Advance that meets enemies, a single Attack order, worker retaliation and Defend set by
// retaliation (CallDefenders), a computer-flagged seat 1 (only its Blades answer), Ghoul against workers, death and removal with population, and a Hall assault ending in an outcome.
// Orders start at tick 3 and no spawned group starts within reach of an enemy: the oracle's persisted fog is stale for units spawned at tick 0 (they see nothing until the first step ends), the
// Quantum stub sees everything (AI-240). Kept apart on purpose (Quantum has the stub SeatSeesCell = true until AI-240, and no Elf ambush until AI-245): every Attack order targets something the seat sees at issue time, no Elf race.
import { writeFileSync, readFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = f => fileURLToPath(new URL(f, import.meta.url));
const mapText = id => readFileSync(here(`../../Assets/AshAndIron/Maps/Resources/AshAndIronMaps/${id}.map.txt`), 'utf8');
function loadMap(id) {
  const rows = []; const base = {};
  for (const l of mapText(id).split('\n')) {
    const m = /^row (\d+) (\S+)/.exec(l); if (m) rows[+m[1]] = m[2];
    const b = /^base (human|orc) (\d+) (\d+)/.exec(l); if (b) base[b[1] === 'human' ? 0 : 1] = [+b[2], +b[3]];
  }
  return { rows, base, open: (x, y) => y >= 0 && y < rows.length && x >= 0 && x < rows[y].length && 'grb'.includes(rows[y][x]) };
}
function cellsNear(map, cx, cy, n, skip = []) {
  const all = [];
  for (let y = 1; y < map.rows.length - 1; y++) for (let x = 1; x < map.rows[y].length - 1; x++) {
    let ok = true; for (let dy = -1; dy <= 1; dy++) for (let dx = -1; dx <= 1; dx++) if (!map.open(x + dx, y + dy)) ok = false;
    if (ok && !skip.some(s => s[0] === x && s[1] === y)) all.push([x, y, (x - cx) ** 2 + (y - cy) ** 2]);
  }
  all.sort((a, b) => a[2] - b[2] || a[1] - b[1] || a[0] - b[0]);
  return all.slice(0, n).map(c => [c[0], c[1]]);
}
const M = (tick, seat, ids, x, y, extra, target = 0) => [tick, seat, String(ids).includes(',') ? 'IssueGroup' : 'Issue', ids, x, y, 0, 0, target, extra];
const range = (a, b) => Array.from({ length: b - a + 1 }, (_, i) => a + i);
const list = a => a.join(',');

// Spawn bookkeeping: ids are assigned in file order from nextId, as both sides do.
class Spawns {
  constructor(nextId) { this.next = nextId; this.rows = []; }
  add(seat, role, cells) { const ids = []; for (const c of cells) { this.rows.push([seat, role, c[0], c[1]]); ids.push(this.next++); } return ids; }
}
function write(file, setup, settings, ticks, every, sp, rows) {
  rows.sort((a, b) => a[0] - b[0]);
  const text = ['AIREPLAY 1', setup, settings, `ticks ${ticks}`, `every ${every}`, ...sp.rows.map(s => 'spawn ' + s.join(' ')), ...rows.map(r => 'cmd ' + r.join(' '))].join('\n') + '\n';
  writeFileSync(here(file), text);
}
const col = (x, y0, y1) => range(y0, y1).map(y => [x, y]);

// A: First Land (human vs orc, seat 1 flagged computer, not thinking). West half, melee 6 against 6 (Advance meets them 3 cells away; the idle grunts answer by Defend), ranged 4 against 4
// at 4 cells (arrows, then Defend), a lone grunt beside a Peasant (worker retaliation, Defend of the Footmen 5 and 6, a single Attack), and at 800 a Hall assault of 12 Footmen ending Victory.
{
  const sp = new Spawns(12);
  const m0 = sp.add(0, 'Blade', col(11, 4, 9)), m1 = sp.add(1, 'Blade', col(14, 4, 9));
  const r0 = sp.add(0, 'Ranged', col(8, 19, 22)), e1 = sp.add(1, 'Blade', col(14, 19, 22));
  const lone = sp.add(1, 'Blade', [[7, 16]]);
  const siege = sp.add(0, 'Blade', [[23, 10], [23, 11], [23, 12], [23, 13], [24, 10], [24, 11], [24, 12], [24, 13], [25, 10], [25, 11], [25, 12], [25, 13]]);
  write('p1-combat-first-land.replay', 'setup human orc normal', 'settings first-land 500 180,110,60 0,0,0 0,0,0 0', 1500, 10, sp, [
    M(3, 0, list(m0), 13, 6, 'Advance'),
    M(4, 0, 5, 0, 0, 'Attack', lone[0]),
    M(5, 0, list([5, 6]), 0, 0, 'Attack', lone[0]), M(5, 0, m0[0], 0, 0, 'Attack', m0[0]),
    M(6, 0, 4, 0, 0, 'Attack', lone[0]), M(6, 1, e1, 12, 21, 'Move'),
    M(300, 1, e1, 12, 21, 'Advance'),
    M(800, 0, list(siege), 29, 13, 'Advance'),
    M(860, 0, siege[0], 0, 0, 'Attack', 7), M(860, 0, siege[1], 0, 0, 'Attack', 7), M(860, 0, siege[2], 0, 0, 'Attack', 7),
    M(1400, 0, 5, 0, 0, 'Attack', 7)
  ]);
}

// B: Ashford Crossing (88 x 40, file map), Dwarf vs Undead, two human seats. Mixed 20 against 20 in the middle: 7 Blades, 7 Polearms, 6 Ranged and 2 Workers per seat (Ghouls against Delvers),
// ordered Advance toward each other (the ranged stand and shoot), then Attack orders, then a Retreat of the survivors' group.
{
  const m = loadMap('ashford-classic'), sp = new Spawns(21);
  const c0 = cellsNear(m, 36, 20, 22), c1 = cellsNear(m, 47, 20, 22, c0);
  const grp = (seat, cells) => { const b = sp.add(seat, 'Blade', cells.slice(0, 7)), p = sp.add(seat, 'Polearm', cells.slice(7, 14)), r = sp.add(seat, 'Ranged', cells.slice(14, 20)), w = sp.add(seat, 'Worker', cells.slice(20, 22)); return { b, p, r, w, all: [...b, ...p, ...r] }; };
  const g0 = grp(0, c0), g1 = grp(1, c1);
  const d0 = cellsNear(m, 58, 20, 1)[0], d1 = cellsNear(m, 25, 20, 1)[0]; // beyond the enemy group: slots never lie on cells the seat cannot see yet
  write('p1-combat-ashford.replay', 'setup dwarf undead normal nocomputer', 'settings ashford-original 500 180,110,60 0,0,0 0,0,0 0', 1600, 10, sp, [
    M(3, 0, list(g0.all), d0[0], d0[1], 'Advance'), M(3, 1, list(g1.all), d1[0], d1[1], 'Advance'),
    M(30, 0, g0.r[0], 0, 0, 'Attack', g1.p[0]), M(30, 1, g1.w[0], 0, 0, 'Attack', g0.w[0]),
    M(45, 0, list(g0.b), d0[0], d0[1], 'Advance'), M(50, 1, list(g1.p), d1[0], d1[1], 'Advance'), M(55, 0, list(g0.w), 40, 20, 'Move'),
    M(60, 0, list(g0.p), 0, 0, 'Retreat'),
    M(900, 0, list([...g0.b, ...g0.p]), 0, 0, 'Retreat') // refused as a whole: dead ids
  ]);
}

// C: Pinewatch Vale (112 x 64, file map), Human vs Orc, seat 1 flagged as the computer (only its Blades answer CallDefenders) but not thinking. Mixed 20 against 20 as in B (no workers),
// then single Attacks; the Orc Spearmen and Axe Throwers hit but never switch to Defend.
{
  const m = loadMap('pinewatch-vale'), sp = new Spawns(21);
  const c0 = cellsNear(m, 50, 32, 20), c1 = cellsNear(m, 61, 32, 20, c0);
  const grp = (seat, cells) => { const b = sp.add(seat, 'Blade', cells.slice(0, 8)), p = sp.add(seat, 'Polearm', cells.slice(8, 14)), r = sp.add(seat, 'Ranged', cells.slice(14, 20)); return { b, p, r, all: [...b, ...p, ...r] }; };
  const g0 = grp(0, c0), g1 = grp(1, c1);
  const d0 = cellsNear(m, 72, 32, 1)[0], d1 = cellsNear(m, 39, 32, 1)[0];
  write('p1-combat-pinewatch.replay', 'setup human orc normal', 'settings pinewatch-vale 500 180,110,60 0,0,0 0,0,0 0', 1400, 10, sp, [
    M(3, 0, list([...g0.b, ...g0.p]), d0[0], d0[1], 'Advance'),
    M(40, 0, g0.r[0], 0, 0, 'Attack', g1.b[0]), M(40, 1, g1.r[0], 0, 0, 'Attack', g0.b[0]),
    M(45, 1, list(g1.b), d1[0], d1[1], 'Advance'), M(60, 0, list(g0.r), 0, 0, 'Retreat'),
    M(700, 0, list([...g0.r, ...g0.b]), d0[0], d0[1], 'Move')
  ]);
}
