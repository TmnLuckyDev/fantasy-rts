// AI-237: writes the three P1 economy scripts (AI-221 format, AIREPLAY 1). The files are committed; this generator documents how they were built.
//   node unity/QuantumSim/Parity/gen-p1-economy.mjs
// Rows: [tick, seat, kind, ids, x, y, x2, y2, target, extra]. For Issue Gather, x is the resource (0 gold, 1 wood, 2 stone) and target an optional tapped deposit key + 1.
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = f => fileURLToPath(new URL(f, import.meta.url));
const G = (tick, seat, ids, res, extra = 'Gather', target = 0) => [tick, seat, ids.includes(',') ? 'IssueGroup' : 'Issue', ids, res, 0, 0, 0, target, extra];
const M = (tick, seat, id, x, y) => [tick, seat, 'Issue', String(id), x, y, 0, 0, 0, 'Move'];
const S = (tick, seat, id) => [tick, seat, 'Issue', String(id), 0, 0, 0, 0, 0, 'Stop'];
const R = (tick, seat, ids) => [tick, seat, ids.includes(',') ? 'IssueGroup' : 'Issue', ids, 0, 0, 0, 0, 0, 'Return'];

function write(file, setup, settings, ticks, every, rows) {
  rows.sort((a, b) => a[0] - b[0]); // stable: file order within a tick is kept
  const text = ['AIREPLAY 1', setup, settings, `ticks ${ticks}`, `every ${every}`, ...rows.map(r => 'cmd ' + r.join(' '))].join('\n') + '\n';
  writeFileSync(here(file), text);
}

// A: First Land, Human vs Orc, seat 1 flagged as the computer but not thinking (--computer=off). Gold, wood and stone for both seats, group rings, Return,
// Stop, a Move and back, a passage crossing by three workers (the queue), and rejected orders (blade gather, foreign unit, duplicate id, Hall, rock cell, Return without cargo).
write('p1-economy-first-land.replay', 'setup human orc normal', 'settings first-land 500 180,110,60 0,0,0 0,0,0 0', 1500, 10, [
  G(1, 0, '2,3,4', 0), G(1, 1, '8', 0), G(1, 1, '9', 1), G(1, 1, '10', 2),
  G(5, 0, '5', 0), G(5, 1, '2', 0), G(8, 1, '8,8', 0), R(9, 0, '2,3'), M(20, 0, 2, 0, 0), G(30, 0, '1', 0),
  R(150, 0, '2,3,4'), G(200, 0, '3', 1), G(200, 0, '4', 2),
  M(300, 0, 2, 10, 10), S(330, 1, 9), G(360, 1, '9', 2), G(380, 0, '2', 0),
  G(450, 0, '2,3,4', 1), G(600, 1, '8,9,10', 0), R(690, 1, '8,9,10'),
  M(700, 0, 6, 12, 20), M(700, 1, 11, 21, 8),
  M(800, 0, 2, 22, 12), M(800, 0, 3, 22, 13), M(800, 0, 4, 22, 14), G(1000, 0, '2,3,4', 0), G(1100, 0, '2', 2)
]);

// B: Ashford Crossing (88 x 40), Dwarf vs Undead, two human seats, finite stock 60 gold and 60 stone per deposit (the load is cut to what is left, then the next mine
// is chosen), Dwarf stone loads of 29, Undead loads of 23, wood, a tapped second mine (valid) and an invalid tap, Return.
write('p1-economy-ashford.replay', 'setup dwarf undead normal nocomputer', 'settings ashford-original 500 180,110,60 60,0,60 0,0,0 0', 2400, 10, [
  G(1, 0, '2,3', 0), G(1, 0, '4', 2), G(1, 1, '8,10', 2), G(1, 1, '9', 0),
  G(100, 0, '13', 0), G(110, 1, '3', 0), G(120, 0, '1', 0), R(130, 1, '8,9'),
  G(200, 0, '3', 0, 'Gather', 5146), G(300, 1, '8', 1), G(400, 0, '2,3,4', 1), G(500, 1, '10', 0, 'Gather', 7),
  R(900, 1, '8,9,10'), G(1000, 0, '2,3,4', 2), G(1000, 1, '8,9,10', 0), S(1500, 0, 4), G(1560, 0, '4', 0)
]);

// C: Pinewatch Vale (file map), Elf vs Orc, seat 1 flagged as the computer but not thinking; unlimited stock, all three resources, ring cells, Move and back.
write('p1-economy-pinewatch.replay', 'setup elf orc normal', 'settings pinewatch-vale 500 180,110,60 0,0,0 0,0,0 0', 1500, 10, [
  G(1, 0, '2,3,4', 0), G(1, 1, '8,9,10', 1), G(300, 0, '2', 1), G(300, 0, '3', 2), G(300, 1, '8', 2), G(300, 1, '9', 0),
  R(540, 0, '2,3,4'), M(700, 0, 4, 12, 9), G(760, 0, '4', 0), G(900, 1, '8,9,10', 2), G(1100, 0, '2,3,4', 1),
  // AI-369: the Grove Tender trained at tick 6 has no rally and auto-gathers the least-worked resource; it is dismissed (pop cap 10) so the one trained under a rally on the tree at (7,2) gathers that tree; SPLIT deals 2,3,4.
  [6, 0, 'Train', '1', 0, 0, 0, 0, 0, 'Grove Tender'], [300, 0, 'Dismiss', '21', 0, 0, 0, 0, 0, '-'], [305, 0, 'RallySet', '1', 7, 2, 0, 0, 0, '-'], [306, 0, 'Train', '1', 0, 0, 0, 0, 0, 'Grove Tender'],
  [1200, 0, 'IssueGroup', '2,3,4', 0, 0, 0, 0, 0, 'Split']
]);
