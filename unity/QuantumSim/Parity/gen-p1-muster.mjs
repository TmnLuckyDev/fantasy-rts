// AI-497: the muster scripts. A player's new soldiers each take a cell of their own near the rally point: first with no rally (in front of the
// building), then with a set rally, then with the rally behind a building, on three maps. Run from this folder: node gen-p1-muster.mjs
import { writeFileSync } from 'node:fs';

const SCRIPTS = {
  ashford: { map: 'ashford-original', races: ['human', 'orc'], seats: [
    { barracks: ['Barracks', 2, 6, 8], farm: ['Farm', 3, 8, 8], soldier: 'Footman', rally: [12, 10] },
    { barracks: ['War Barracks', 8, 84, 27], farm: ['Boar Farm', 9, 84, 29], soldier: 'Grunt', rally: [78, 28] }] },
  pinewatch: { map: 'pinewatch-vale', races: ['elf', 'orc'], seats: [
    { barracks: ['Blade Circle', 2, 6, 3], farm: ['Seed Grove', 3, 4, 5], soldier: 'Thorn Guard', rally: [9, 6] }] },
  'first-land': { map: 'first-land', races: ['human', 'orc'], seats: [
    { barracks: ['Barracks', 2, 9, 9], farm: ['Farm', 3, 9, 16], soldier: 'Footman', rally: [9, 10] }] },
};

for (const [name, s] of Object.entries(SCRIPTS)) {
  const rows = ['AIREPLAY 1', `setup ${s.races.join(' ')} normal nocomputer`, `settings ${s.map} 500 3000,3000,3000 0,0,0 0,0,0 0`, 'ticks 2600', 'every 5'];
  const list = [];
  const cmd = (tick, seat, kind, ids, x, y, extra = '-') => list.push({ tick, seat, line: `cmd ${tick} ${seat} ${kind} ${ids} ${x} ${y} 0 0 0 ${extra}` });
  s.seats.forEach((p, seat) => {
    const built = (name === 'first-land' ? 12 : 21) + seat * 2; // ids: the buildings in the order of the Build commands
    for (const [kind, worker, x, y] of [p.barracks, p.farm]) cmd(1 + seat, seat, 'Build', worker, x, y, kind);
    for (let n = 0; n < 5; n++) cmd(600 + n * 2 + seat, seat, 'Train', built, 0, 0, p.soldier);
    cmd(1100 + seat, seat, 'RallySet', built, p.rally[0], p.rally[1]);
    for (let n = 0; n < 5; n++) cmd(1110 + n * 2 + seat, seat, 'Train', built, 0, 0, p.soldier);
    const [, , fx, fy] = p.farm;
    cmd(1650 + seat, seat, 'RallySet', built, fx, fy + 1);
    for (let n = 0; n < 4; n++) cmd(1660 + n * 2 + seat, seat, 'Train', built, 0, 0, p.soldier);
  });
  list.sort((a, b) => a.tick - b.tick || a.seat - b.seat);
  writeFileSync(`p1-muster-${name}.replay`, rows.concat(list.map(c => c.line)).join('\n') + '\n');
}

// AI-510: an enemy worker that seat 0 cannot see walks to the cell of seat 0's rally before the soldiers are trained. They go where they would go without it.
const unseen = ['AIREPLAY 1', 'setup human orc normal nocomputer', 'settings first-land 500 3000,3000,3000 0,0,0 0,0,0 0', 'ticks 1300', 'every 5',
  'cmd 1 0 Build 2 9 9 0 0 0 Barracks', 'cmd 1 1 Issue 8 22 6 0 0 0 Move', 'cmd 2 0 Build 3 9 16 0 0 0 Farm', 'cmd 600 0 RallySet 12 22 6 0 0 0 -',
  ...[0, 1, 2].map(n => `cmd ${610 + n * 2} 0 Train 12 0 0 0 0 0 Footman`)];
writeFileSync('p1-muster-unseen.replay', unseen.join('\n') + '\n');
