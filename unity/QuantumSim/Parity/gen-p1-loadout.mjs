// AI-301c: the loadout parity scripts. Each seat recruits one hero with a loadout, the two heroes and their fodder meet in the middle of First Land,
// and both seats try to learn and cast on a fixed beat (early tries are refused on both sides alike). Run from this folder: node gen-p1-loadout.mjs
import { writeFileSync } from 'node:fs';

const TICKS = 3000;
function script({ kinds, loadouts, fodder = 10, races = 'human orc' }) {
  const rows = ['AIREPLAY 1', `setup ${races} normal nocomputer`, 'settings first-land 500 3000,3000,3000 0,0,0 0,0,0 0', `ticks ${TICKS}`, 'every 1'];
  loadouts.forEach((l, seat) => rows.push(`loadout ${seat} ${l.hero} ${l.skills.join(',')} ${l.ranks.join(',')}`));
  // fodder workers of each seat stand where the other seat's hero arrives (ids 12..); the heroes follow them in id order.
  for (let i = 0; i < fodder; i++) rows.push(`spawn 0 Worker ${19 + (i % 2)} ${5 + (i >> 1)}`);
  for (let i = 0; i < fodder; i++) rows.push(`spawn 1 Worker ${15 + (i % 2)} ${5 + (i >> 1)}`);
  const heroes = [12 + 2 * fodder, 13 + 2 * fodder];
  const cmd = (tick, seat, kind, ids, x, y, target, extra = '') => ({ tick, seat, line: `cmd ${tick} ${seat} ${kind} ${ids} ${x} ${y} 0 0 ${target} ${extra}` });
  const list = [cmd(1, 0, 'Train', 1, 0, 0, 0, kinds[0]), cmd(2, 1, 'Train', 7, 0, 0, 0, kinds[1])];
  // Every 80 ticks each hero attacks the next of the other seat's fodder (a dead one is refused), after that the other hero.
  for (let t = 250, n = 0; t < TICKS; t += 80, n++) {
    const prey = seat => (n < fodder ? 12 + fodder * (1 - seat) + n : heroes[1 - seat]);
    list.push(cmd(t, 0, 'Issue', heroes[0], 0, 0, prey(0), 'Attack'), cmd(t + 1, 1, 'Issue', heroes[1], 0, 0, prey(1), 'Attack'));
  }
  loadouts.forEach((l, seat) => {
    const kit = l.skills.filter(id => id > 10);
    for (let t = 150 + seat, n = 0; t < TICKS; t += 60, n++) {
      list.push(cmd(t, seat, 'LearnSkill', '-', 0, 0, kit.length ? kit[n % kit.length] : 20));
      // the signature, then each kit skill, one try each
      list.push(cmd(t + 10, seat, 'HeroCast', heroes[seat], seat === 0 ? 16 : 19, 7, 0));
      for (const [k, id] of kit.entries()) list.push(cmd(t + 20 + k * 7, seat, 'SkillCast', heroes[seat], seat === 0 ? 18 : 17, 7, id));
    }
  });
  list.sort((a, b) => a.tick - b.tick || a.seat - b.seat);
  return rows.concat(list.filter(c => c.tick < TICKS).map(c => c.line)).join('\n') + '\n';
}

const kit = (hero, ...skills) => ({ hero, skills: [...skills, 0, 0, 0, 0].slice(0, 4), ranks: [0, 1, 2, 3].map(i => (i < skills.length ? 1 : 0)) });
// Warden (Rallying Horn, Brace) against Warchief (Hurled Axe).
writeFileSync('p1-loadout-vanguard.replay', script({ kinds: ['Aldren the Warden', 'Gorak Ironhand'], loadouts: [kit(1, 1, 20, 21), kit(3, 1, 34)] }));
// Marksman-Captain (Quickdraw) against Tusk Raider (Scavenger).
writeFileSync('p1-loadout-pathfinder.replay', script({ kinds: ['Nera the Pathfinder', 'Vesha Emberbow'], loadouts: [kit(2, 2, 26), kit(4, 2, 36)] }));
// Both refused: an orc hero on the human seat, and a skill of another hero. Both seats must play as today.
writeFileSync('p1-loadout-rejected.replay', script({ kinds: ['Aldren the Warden', 'Gorak Ironhand'], loadouts: [kit(3, 1, 34), kit(3, 1, 20)] }));
// AI-301d: two Warchiefs with the other Orc skills (Blood Rush, Cleaving Swing, Intimidating Roar; Thick Hide, Hurled Axe). The seat that moves first
// takes most kills and so learns most, so a second script swaps the seats.
const wide = kit(3, 1, 30, 31, 33), hard = kit(3, 1, 32, 34);
writeFileSync('p1-loadout-warchief.replay', script({ races: 'orc orc', fodder: 16, kinds: ['Gorak Ironhand', 'Gorak Ironhand'], loadouts: [wide, hard] }));
writeFileSync('p1-loadout-warchief-b.replay', script({ races: 'orc orc', fodder: 16, kinds: ['Gorak Ironhand', 'Gorak Ironhand'], loadouts: [hard, wide] }));
// AI-301d: the other Human skills. Warden (Banner Plant, Last Stand, Rallying Horn) against Marksman-Captain (Pinning Shot, Quickdraw), both seat orders.
const warden = kit(1, 1, 20, 23, 24), captain = kit(2, 2, 25, 26);
writeFileSync('p1-loadout-banner.replay', script({ races: 'human human', fodder: 16, kinds: ['Aldren the Warden', 'Nera the Pathfinder'], loadouts: [warden, captain] }));
writeFileSync('p1-loadout-pinning.replay', script({ races: 'human human', fodder: 16, kinds: ['Nera the Pathfinder', 'Aldren the Warden'], loadouts: [captain, warden] }));

// AI-301d2: each new skill has a directed scenario in each seat. The caster
// earns one point from four stationary workers before the target walks in.
// From that cell the commands try a miss, one cell beyond reach, the inclusive
// range edge, and an immediate recast. The replay then runs past the effect.
function directedSkill(seat, id, hero, range) {
  const race = hero >= 3 ? 'orc' : 'human';
  const role = hero === 1 || hero === 3 ? 'Vanguard' : 'Pathfinder';
  const sig = hero === 1 || hero === 3 ? 1 : 2;
  const foe = 1 - seat, dir = seat === 0 ? 1 : -1;
  const x = seat === 0 ? 10 : 25, y = 12, edge = x + range * dir;
  const rows = ['AIREPLAY 1', `setup ${race} ${race} normal nocomputer`,
    'settings first-land 500 3000,3000,3000 0,0,0 0,0,0 0', 'ticks 630', 'every 1',
    `loadout ${seat} ${hero} ${sig},${id},0,0 1,1,0,0`, `spawn ${seat} ${role} ${x} ${y}`];
  for (let i = 0; i < 4; i++) rows.push(`spawn ${foe} Worker ${x - dir} ${y}`);
  // The target stays on the range edge. Fire Pot also has a blast-radius victim.
  if (id !== 27) rows.push(`spawn ${foe} Worker ${edge} ${y + 9}`);
  if (id === 35) rows.push(`spawn ${foe} Worker ${edge + dir} ${y + 10}`);
  const orders = [];
  function cmd(t, team, kind, ids, cx, cy, target, order = '') {
    orders.push({ t, row: `cmd ${t} ${team} ${kind} ${ids} ${cx} ${cy} 0 0 ${target} ${order}`.trimEnd() });
  }
  for (const [team, ids] of [[0, '5,6'], [1, '11'], [foe, id === 27 ? '13,14,15,16' : id === 35 ? '13,14,15,16,17,18' : '13,14,15,16,17'], [seat, '12']])
    for (const unit of ids.split(',')) cmd(0, team, 'Issue', unit, 0, 0, 0, 'Stop');
  cmd(2, seat, 'SkillCast', 12, edge, y, id);
  for (let i = 0; i < 4; i++) cmd(10 + i * 80, seat, 'Issue', 12, 0, 0, 13 + i, 'Attack');
  cmd(315, seat, 'Issue', 12, 0, 0, 0, 'Stop');
  if (id !== 27) {
    cmd(320, foe, 'Issue', 17, edge, y, 0, 'Move');
    cmd(408, foe, 'Issue', 17, 0, 0, 0, 'Stop');
  }
  if (id === 35) {
    cmd(320, foe, 'Issue', 18, edge, y + 2, 0, 'Move');
    cmd(409, foe, 'Issue', 18, 0, 0, 0, 'Stop');
  }
  cmd(410, seat, 'LearnSkill', '-', 0, 0, id);
  if (id !== 37) {
    if ([22, 29, 35, 38, 39].includes(id)) cmd(411, seat, 'SkillCast', 12, x, y + 3, id);
    cmd(412, seat, 'SkillCast', 12, edge + dir, y, id);
  } else {
    cmd(413, seat, 'Issue', 12, 0, 0, 17, 'Attack');
  }
  // AI-301j: an axe aimed far from its target, or at coordinates that would wrap, is refused by both
  if (id === 34) for (const [ax, ay] of [[x - dir, y], [x + dir, y], [2147483647, y], [-2147483648 + x, y], [x, 2147483647]]) cmd(413, seat, 'SkillCast', 12, ax, ay, id);
  cmd(414, seat, 'SkillCast', 12, edge, y, id);
  cmd(415, seat, 'SkillCast', 12, edge, y, id);
  if (id === 28 || id === 39) cmd(416, foe, 'Issue', 17, edge, y + 4, 0, 'Move');
  if (id === 29 || id === 38 || id === 37) cmd(418, seat, 'Issue', 12, 0, 0, 17, 'Attack');
  if (id === 37) cmd(416, seat, 'Issue', 12, x, y + 3, 0, 'Move');
  orders.sort((a, b) => a.t - b.t);
  return rows.concat(orders.map(o => o.row)).join('\n') + '\n';
}

for (const [id, hero, range] of [[22, 1, 4], [27, 2, 5], [28, 2, 4], [29, 2, 4],
  [34, 3, 4], [35, 4, 4], [37, 4, 1], [38, 4, 3], [39, 4, 4]]) {
  for (const seat of [0, 1])
    writeFileSync(`p1-loadout-skill-${id}-seat-${seat}.replay`, directedSkill(seat, id, hero, range));
}

// AI-301i: a normal match's Standard kit (`heroes` + `kit standard`, no loadout rows) in both seats. The starting heroes (ids 12, 13) kill the other
// seat's fodder (ids 14..), learn each kit skill when a point is there and cast on a fixed beat; early and aimless tries are refused on both sides alike.
function standardKit(races, heroes) {
  const fodder = 16, ticks = 3000, kits = { human: [[20, 21, 23], [26, 27, 28]], orc: [[30, 32, 34], [35, 36, 37]] };
  const rows = ['AIREPLAY 1', `setup ${races.join(' ')} normal nocomputer`, 'settings first-land 500 3000,3000,3000 0,0,0 0,0,0 0', `ticks ${ticks}`, 'every 1',
    `heroes ${heroes.join(',')}`, 'kit standard'];
  for (let i = 0; i < fodder; i++) rows.push(`spawn 0 Worker ${19 + (i % 2)} ${5 + (i >> 1)}`);
  for (let i = 0; i < fodder; i++) rows.push(`spawn 1 Worker ${15 + (i % 2)} ${5 + (i >> 1)}`);
  const list = [];
  const cmd = (tick, seat, kind, ids, x, y, target, extra = '') => list.push({ tick, seat, line: `cmd ${tick} ${seat} ${kind} ${ids} ${x} ${y} 0 0 ${target} ${extra}`.trimEnd() });
  for (const seat of [0, 1]) {
    const hero = 12 + seat, kit = kits[races[seat]][heroes[seat]];
    for (let t = 20 + seat, n = 0; t < ticks; t += 80, n++)
      cmd(t, seat, 'Issue', hero, 0, 0, n < fodder ? 14 + fodder * (1 - seat) + n : 13 - seat, 'Attack');
    for (let t = 150 + seat, n = 0; t < ticks; t += 60, n++) {
      cmd(t, seat, 'LearnSkill', '-', 0, 0, kit[n % kit.length]);
      for (const [k, id] of kit.entries())
        for (const [j, dx] of [0, 2, 4].entries()) cmd(t + 20 + k * 7 + j, seat, 'SkillCast', hero, (seat ? 19 : 16) + (seat ? -dx : dx), 6 + (n % 8), id);
        // a Fire Pot needs someone under it: also the cells the other seat's fodder stands on
        if (kit.includes(35)) for (let m = 0; m < fodder; m++) cmd(t + 45 + m % 12, seat, 'SkillCast', hero, (seat ? 19 : 15) + (m % 2), 5 + (m >> 1), 35);
    }
  }
  list.sort((a, b) => a.tick - b.tick || a.seat - b.seat);
  return rows.concat(list.filter(c => c.tick < ticks).map(c => c.line)).join('\n') + '\n';
}
writeFileSync('p1-kit-standard-wardens.replay', standardKit(['human', 'orc'], [0, 0]));
writeFileSync('p1-kit-standard-shooters.replay', standardKit(['human', 'orc'], [1, 1]));
writeFileSync('p1-kit-standard-orc-first.replay', standardKit(['orc', 'human'], [0, 1]));
writeFileSync('p1-kit-standard-human-first.replay', standardKit(['human', 'orc'], [0, 1]));
