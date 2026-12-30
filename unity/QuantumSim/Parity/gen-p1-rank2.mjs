// AI-535: rank 2 of the Standard kits. Six scripts, one per pairing (Warden with Tusk Raider, Warchief with Marksman-Captain) and priority: the hero of each seat learns
// its skill number v, takes rank 2 of it at level 3, then learns the other two. So every one of the twelve skills is cast (or works) at rank 2 by one
// of the scripts, and each script casts at rank 1 first. Early, refused and repeated orders are refused on both sides alike.
// Run from this folder: node gen-p1-rank2.mjs
import { writeFileSync } from 'node:fs';

const TICKS = 3600, FODDER = 24, RANK2 = 100;
function script(pair, v) {
  const races = pair === 0 ? ['human', 'orc'] : ['orc', 'human'];
  const heroes = [0, 1]; // seat 0 the Vanguard, seat 1 the Pathfinder
  const kits = pair === 0 ? [[20, 21, 23], [35, 36, 37]] : [[30, 32, 34], [26, 27, 28]];
  const rows = ['AIREPLAY 1', `setup ${races.join(' ')} normal nocomputer`, 'settings first-land 500 3000,3000,3000 0,0,0 0,0,0 0', `ticks ${TICKS}`, 'every 1',
    `heroes ${heroes.join(',')}`, 'kit standard'];
  for (let i = 0; i < FODDER; i++) rows.push(`spawn 0 Worker ${19 + (i % 2)} ${5 + (i >> 1)}`);
  for (let i = 0; i < FODDER; i++) rows.push(`spawn 1 Worker ${15 + (i % 2)} ${5 + (i >> 1)}`);
  const list = [];
  const cmd = (tick, seat, kind, ids, x, y, target, extra = '') => list.push({ tick, seat, line: `cmd ${tick} ${seat} ${kind} ${ids} ${x} ${y} 0 0 ${target} ${extra}`.trimEnd() });
  for (const seat of [0, 1]) {
    const hero = 12 + seat, kit = kits[seat], first = kit[v];
    for (let t = seat ? 100 : 20, n = 0; t < TICKS; t += 80, n++) // the Pathfinder starts later, or the Vanguard never reaches level 3
      cmd(t, seat, 'Issue', hero, 0, 0, n < FODDER ? 14 + FODDER * (1 - seat) + n : 13 - seat, 'Attack');
    for (let t = 150 + seat, n = 0; t < TICKS; t += 60, n++) {
      for (const order of [first, RANK2 + first, kit[(v + 1) % 3], kit[(v + 2) % 3], RANK2 + kit[(v + 1) % 3]])
        cmd(t, seat, 'LearnSkill', '-', 0, 0, order);
      for (const [k, id] of kit.entries())
        for (const [j, dx] of [0, 2, 4].entries()) cmd(t + 20 + k * 7 + j, seat, 'SkillCast', hero, (seat ? 19 : 16) + (seat ? -dx : dx), 6 + (n % 8), id);
      // a Fire Pot needs someone under it: also the cells the other seat's fodder stands on
      if (kit.includes(35)) for (let m = 0; m < FODDER; m++) cmd(t + 45 + m % 12, seat, 'SkillCast', hero, (seat ? 19 : 15) + (m % 2), 5 + (m >> 1), 35);
    }
  }
  list.sort((a, b) => a.tick - b.tick || a.seat - b.seat);
  return rows.concat(list.filter(c => c.tick < TICKS).map(c => c.line)).join('\n') + '\n';
}
for (const [pair, name] of [[0, 'warden-raider'], [1, 'warchief-captain']])
  for (const v of [0, 1, 2]) writeFileSync(`p1-rank2-${name}-${v}.replay`, script(pair, v));
