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
