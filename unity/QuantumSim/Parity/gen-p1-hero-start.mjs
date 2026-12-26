// AI-459: the starting-hero parity scripts. Each side starts with a hero (`heroes <seat0>,<seat1>`: 0 = the first hero, 1 = the second); the five
// scripts cover all five races and both kinds on three maps: the start cells and ids, the population limit of 14, moving, casting, the refusal of a
// second hero and, on First Land, the death of a starting hero and its replacement. Run from this folder: node gen-p1-hero-start.mjs
import { writeFileSync } from 'node:fs';

const HERO = {
  human: ['Aldren the Warden', 'Nera the Pathfinder'], orc: ['Gorak Ironhand', 'Vesha Emberbow'], dwarf: ['Durgan Stoneheart', 'Bromm Thunderforge'],
  elf: ['Faelar Swiftwind', 'Aelindra Dawnsong'], undead: ['Vorrak the Deathlord', 'Malachar the Lich'],
};
const WORKER = { human: 'Peasant', orc: 'Peon', dwarf: 'Delver', elf: 'Grove Tender', undead: 'Thrall' };

function script({ name, map, races, heroes, kill }) {
  const firstLand = map === 'first-land', ticks = 1600;
  const rows = ['AIREPLAY 1', `setup ${races.join(' ')} normal nocomputer`, `settings ${map} 500 3000,3000,3000 0,0,0 0,0,0 0`, `ticks ${ticks}`, 'every 1', `heroes ${heroes.join(',')}`];
  // ids: First Land 1..11 roster, 12 and 13 heroes; a map 1..20 roster, 21 and 22 heroes.
  const hero = firstLand ? [12, 13] : [21, 22], halls = [1, 7];
  if (kill) for (let i = 0; i < 10; i++) rows.push(`spawn 1 Blade ${10 + (i % 2)} ${7 + (i >> 1)}`);
  const list = [];
  const cmd = (tick, seat, kind, ids, x, y, target, extra = '') => list.push({ tick, seat, line: `cmd ${tick} ${seat} ${kind} ${ids} ${x} ${y} 0 0 ${target} ${extra}` });
  for (const seat of [0, 1]) {
    const race = races[seat];
    cmd(2 + seat, seat, 'Train', halls[seat], 0, 0, 0, HERO[race][1 - heroes[seat]]); // refused: one hero at a time
    for (let n = 0; n < 6; n++) cmd(10 + n * 2 + seat, seat, 'Train', halls[seat], 0, 0, 0, WORKER[race]); // fills the limit of 14
    cmd(700 + seat, seat, 'Train', halls[seat], 0, 0, 0, HERO[race][heroes[seat]]);
    cmd(1100 + seat, seat, 'Train', halls[seat], 0, 0, 0, HERO[race][1 - heroes[seat]]);
  }
  if (kill) {
    // Seat 1's blades fall on seat 0's hero; seat 0's hero casts while it lives.
    for (let t = 30, n = 0; t < 680; t += 40, n++) {
      cmd(t, 1, 'IssueGroup', Array.from({ length: 10 }, (_, i) => 14 + i).join(','), 0, 0, hero[0], 'Attack');
      cmd(t + 5, 0, 'HeroCast', hero[0], firstLand ? 7 : 0, firstLand ? 11 : 0, 0);
    }
  } else {
    for (const seat of [0, 1]) {
      cmd(40 + seat, seat, 'Issue', hero[seat], map === 'first-land' ? (seat ? 22 : 13) : (seat ? 60 : 20), 11, 0, 'Move');
      for (let t = 100; t < 600; t += 90) cmd(t + seat, seat, 'HeroCast', hero[seat], 0, 0, 0);
    }
  }
  list.sort((a, b) => a.tick - b.tick || a.seat - b.seat);
  writeFileSync(`p1-hero-start-${name}.replay`, rows.concat(list.map(c => c.line)).join('\n') + '\n');
}

script({ name: 'human-orc', map: 'first-land', races: ['human', 'orc'], heroes: [0, 1], kill: true });
script({ name: 'dwarf-elf', map: 'first-land', races: ['dwarf', 'elf'], heroes: [1, 0], kill: true });
script({ name: 'undead-human', map: 'first-land', races: ['undead', 'human'], heroes: [0, 1], kill: true });
script({ name: 'orc-dwarf', map: 'ashford-original', races: ['orc', 'dwarf'], heroes: [1, 1], kill: false });
script({ name: 'elf-undead', map: 'pinewatch-vale', races: ['elf', 'undead'], heroes: [0, 0], kill: false });
