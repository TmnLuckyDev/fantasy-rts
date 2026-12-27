// AI-331: writes the ten P1 fight scripts (AI-221 format, AIREPLAY 1, `spawn <seat> <Role> <x> <y>` header rows) for the AI-320/340/341 rules the Quantum port now carries:
// auto-acquire, leash and home walk, worker retaliation (the fight overlay), target priority (class, separation, hp, id) and no arrow overkill. First Land, human Orc seats not thinking
// (`nocomputer`). Orders start at tick 3 and every spawned group starts out of sight of the enemy: the oracle's persisted fog is stale for units spawned at tick 0.
// node unity/QuantumSim/Parity/gen-p1-fight.mjs
import { writeFileSync } from 'node:fs';
import { fileURLToPath } from 'node:url';

const here = f => fileURLToPath(new URL(f, import.meta.url));
const M = (tick, seat, ids, x, y, extra, target = 0) => [tick, seat, String(ids).includes(',') ? 'IssueGroup' : 'Issue', ids, x, y, 0, 0, target, extra];
const list = a => a.join(',');
class Spawns {
  constructor(nextId) { this.next = nextId; this.rows = []; }
  add(seat, role, cells) { const ids = []; for (const c of cells) { this.rows.push([seat, role, c[0], c[1]]); ids.push(this.next++); } return ids; }
}
function write(file, ticks, sp, cmds, rows = []) {
  cmds.sort((a, b) => a[0] - b[0]);
  const text = ['AIREPLAY 1', 'setup human orc normal nocomputer', 'settings first-land 500 180,110,60 0,0,0 0,0,0 0', `ticks ${ticks}`, 'every 10', ...sp.rows.map(s => 'spawn ' + s.join(' ')), ...rows, ...cmds.map(r => 'cmd ' + r.join(' '))].join('\n') + '\n';
  writeFileSync(here(file), text);
}

// Acquire: a melee unit takes an enemy that steps to 4 cells, a Pikeman at 4, an Archer at 6; the enemy then fights back.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[11, 4], [11, 5]]), g = sp.add(1, 'Blade', [[18, 4]]);
  const a = sp.add(0, 'Ranged', [[8, 19]]), h = sp.add(1, 'Blade', [[16, 19]]);
  const p = sp.add(0, 'Polearm', [[20, 8]]), k = sp.add(1, 'Blade', [[28, 8]]);
  write('p1-fight-acquire.replay', 600, sp, [M(3, 1, g[0], 15, 4, 'Move'), M(3, 1, h[0], 14, 19, 'Move'), M(3, 1, k[0], 24, 8, 'Move')]);
}
// Leash and home walk: the target runs, the chaser gives up beyond 8 cells and walks home; the Archer likewise.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[11, 12]]), g = sp.add(1, 'Blade', [[18, 12]]);
  const a = sp.add(0, 'Ranged', [[11, 22]]), h = sp.add(1, 'Blade', [[19, 22]]);
  write('p1-fight-leash.replay', 900, sp, [M(3, 1, g[0], 15, 12, 'Move'), M(3, 1, h[0], 17, 22, 'Move'), M(25, 1, g[0], 30, 12, 'Move'), M(25, 1, h[0], 30, 22, 'Move')]);
}
// Worker retaliation: an idle Grunt next to Peasants, a Grunt among the gatherers, a Stop and a Move that the fight must not override.
{
  const sp = new Spawns(12);
  const w = sp.add(0, 'Worker', [[20, 6], [20, 8], [20, 10]]), g = sp.add(1, 'Blade', [[28, 6], [14, 13], [28, 10]]);
  write('p1-fight-worker.replay', 700, sp, [
    M(1, 0, '2,3,4', 0, 0, 'Gather'), M(3, 1, g[0], 21, 6, 'Move'), M(3, 1, g[1], 6, 13, 'Move'), M(3, 1, g[2], 21, 10, 'Move'),
    M(60, 0, w[2], 20, 14, 'Move'), M(80, 0, w[1], 0, 0, 'Stop')
  ]);
}
// Target priority: two Footmen between an Archer that reaches them, a nearer Grunt and a Peon; CallDefenders switches only to a better-ranked attacker.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[20, 14], [20, 15]]), e = sp.add(1, 'Ranged', [[30, 14]]), g = sp.add(1, 'Blade', [[30, 15]]), w = sp.add(1, 'Worker', [[30, 16]]);
  write('p1-fight-priority.replay', 600, sp, [M(3, 1, e[0], 25, 14, 'Move'), M(3, 1, g[0], 24, 15, 'Move'), M(3, 1, w[0], 23, 16, 'Move')]);
}
// No overkill: four Archers meet three Advancing Grunts; arrows already in flight cover a target, so the next Archer takes another one.
{
  const sp = new Spawns(12);
  const a = sp.add(0, 'Ranged', [[11, 19], [11, 20], [11, 21], [11, 22]]), g = sp.add(1, 'Blade', [[24, 20], [24, 21], [24, 22]]);
  write('p1-fight-overkill.replay', 500, sp, [M(3, 1, list(g), 12, 21, 'Advance')]);
}
// AI-454: the chase limit. An attack-moving Footman goes back to its route, idle Footmen that answer a passing raider walk home, Archers shoot soldiers on the way, and an Attack order keeps following.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[20, 12]]), g = sp.add(1, 'Blade', [[27, 12]]);
  const i = sp.add(0, 'Blade', [[11, 4], [11, 5]]), r = sp.add(1, 'Blade', [[21, 4]]);
  const j = sp.add(0, 'Blade', [[12, 21]]), lure = sp.add(1, 'Blade', [[23, 21]]), ha = sp.add(1, 'Ranged', [[30, 22]]);
  const k = sp.add(0, 'Blade', [[12, 8]]), v = sp.add(1, 'Blade', [[22, 8]]);
  write('p1-fight-chase.replay', 900, sp, [
    M(3, 0, f[0], 28, 12, 'Advance'), M(3, 1, g[0], 2, 12, 'Move'),
    M(3, 1, r[0], 13, 4, 'Move'), M(90, 1, r[0], 30, 4, 'Move'),
    M(3, 1, lure[0], 15, 21, 'Move'), M(60, 1, lure[0], 30, 21, 'Move'), M(120, 1, ha[0], 14, 22, 'Move'),
    M(3, 1, v[0], 15, 8, 'Move'), M(30, 0, k[0], 0, 0, 'Attack', v[0]), M(45, 1, v[0], 30, 8, 'Move')
  ]);
}
// AI-454: an enemy that flees the way the attack-move goes. The anchor stays where the Footman left its route, and it reaches (25,12).
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[9, 12]]), g = sp.add(1, 'Blade', [[12, 12]]);
  write('p1-fight-chase-anchor.replay', 600, sp, [M(0, 1, g[0], 28, 12, 'Move'), M(0, 0, f[0], 25, 12, 'Advance')]);
}
// AI-454: a Defend that runs out at (20,12) with home (13,12). The Archer is 10 cells from home, the Grunt 7: the Footman takes the Grunt.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[20, 12]]), a = sp.add(1, 'Ranged', [[23, 12]]), g = sp.add(1, 'Blade', [[20, 14]]);
  write('p1-fight-chase-return.replay', 400, sp, [M(0, 0, f[0], 0, 0, 'Stop'), M(0, 1, a[0], 0, 0, 'Stop'), M(0, 1, g[0], 0, 0, 'Stop')], ['defend 3 ' + f[0] + ' 13 12']);
}
// AI-466: a Defend runs out 9 cells from home: the Footman walks home without taking a target it would drop again.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[20, 12]]), a = sp.add(1, 'Ranged', [[23, 12]]), g = sp.add(1, 'Blade', [[18, 14]]);
  write('p1-fight-chase-far.replay', 400, sp, [M(0, 0, f[0], 0, 0, 'Stop'), M(0, 1, a[0], 0, 0, 'Stop'), M(0, 1, g[0], 0, 0, 'Stop')], ['defend 3 ' + f[0] + ' 11 12']);
}
// AI-466: a direct Attack in the middle of an attack-move chase forgets the anchor.
{
  const sp = new Spawns(12);
  const f = sp.add(0, 'Blade', [[9, 12]]), g = sp.add(1, 'Blade', [[12, 12]]);
  write('p1-fight-chase-attack.replay', 400, sp, [M(0, 1, g[0], 28, 12, 'Move'), M(0, 0, f[0], 25, 12, 'Advance'), M(40, 0, f[0], 0, 0, 'Attack', g[0])]);
}
