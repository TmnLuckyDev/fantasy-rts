import { writeFileSync } from 'node:fs';

// First Land: hold identical controls for each defending seat while its Hall fires.
// The out-of-range blade stands four cells away, outside the three-cell circle.
for (const seat of [0, 1]) {
  const enemy = 1 - seat;
  const x = seat === 0 ? 5 : 30;
  const dir = seat === 0 ? 1 : -1;
  const turn = n => seat === 0 ? n : 35 - n;
  const lines = [
    'AIREPLAY 1',
    'setup orc orc normal nocomputer',
    'settings first-land 500 180,110,60 0,0,0 0,0,0 0',
    'ticks 45',
    'every 1',
    `spawn ${enemy} Blade ${x} 10`, // 12, range edge
    `spawn ${enemy} Blade ${x} 9`, // 13, out of range
    `spawn ${enemy} Worker ${x + dir} 13`, // 14, close and ignored
    `spawn ${seat} Heavy ${turn(16)} 12`, // 15, Ogre
    `spawn ${enemy} Blade ${turn(17)} 12`, // 16, primary
    `spawn ${seat} Blade ${turn(17)} 11`, // 17, ally
    `spawn ${enemy} Blade ${turn(18)} 13`, // 18, one secondary
    `spawn ${enemy} Blade ${turn(18)} 12`, // 19, second adjacent enemy
    `spawn ${enemy} Blade ${turn(19)} 12`, // 20, outside splash
  ];
  const stop = (team, id) => lines.push(`cmd 0 ${team} Issue ${id} 0 0 0 0 0 Stop`);
  for (const id of [5, 6]) stop(0, id);
  stop(1, 11);
  for (const id of [12, 13, 14, 16, 18, 19, 20]) stop(enemy, id);
  stop(seat, 15);
  stop(seat, 17);
  lines.push(`cmd 2 ${seat} Issue 15 0 0 0 0 16 Attack`);
  writeFileSync(new URL(`p1-hall-ogre-seat-${seat}.replay`, import.meta.url), lines.join('\n') + '\n');
}

// Ashford's forest conceals the Blade exactly three cells from the Hall until the Scout approaches.
const fog = [
  'AIREPLAY 1',
  'setup dwarf elf normal nocomputer',
  'settings ashford-original 500 180,110,60 0,0,0 0,0,0 0',
  'ticks 65',
  'every 1',
  'spawn 1 Blade 6 8',
  'spawn 0 Scout 11 8',
];
for (const id of [5, 6, 12, 13, 14, 15]) fog.push(`cmd 0 0 Issue ${id} 0 0 0 0 0 Stop`);
for (const id of [11, 16, 17, 18, 19, 20, 21]) fog.push(`cmd 0 1 Issue ${id} 0 0 0 0 0 Stop`);
fog.push('cmd 8 0 Issue 22 9 8 0 0 0 Move');
writeFileSync(new URL('p1-hall-ogre-fog.replay', import.meta.url), fog.join('\n') + '\n');
