import { writeFileSync } from 'node:fs';

// AI-502 keep training, both seats: turns between two soldiers, waiting for population, gold saved for the soldier whose turn it is,
// cancel and demolish turning it off, refused orders.
const cmd = (tick, seat, kind, ids, extra = '', on = 0, x = 0, y = 0) => `cmd ${tick} ${seat} ${kind} ${ids} ${x} ${y} 0 0 ${on} ${extra || '-'}`;
const keep = (tick, seat, kind, on = 1) => cmd(tick, seat, 'KeepTraining', '-', kind, on);
const lines = [
  'AIREPLAY 1',
  'setup human orc normal nocomputer',
  'settings first-land 500 600,600,300 0,0,0 0,0,0 0',
  'ticks 1500',
  'every 5',
  cmd(1, 0, 'Build', 2, 'Barracks', 0, 9, 9),
  cmd(1, 1, 'Build', 8, 'War Barracks', 0, 26, 9),
  keep(2, 0, 'Footman'), // refused: no finished Barracks
  keep(2, 0, 'Grunt'), // refused: not this race
  cmd(3, 0, 'Build', 3, 'Farm', 0, 9, 16),
  cmd(3, 1, 'Build', 9, 'Boar Farm', 0, 26, 16),
  keep(5, 0, 'Peasant'),
  keep(5, 0, 'Scout'),
  keep(5, 1, 'Peon'),
  cmd(30, 0, 'CancelNewest', 1), // the Peasant or Scout in the queue: that one switches off
  keep(150, 0, 'Peasant'),
  keep(300, 1, 'Peon', 0),
  cmd(400, 0, 'Build', 4, 'Farm', 0, 11, 16),
  keep(420, 0, 'Peasant', 0),
  keep(420, 0, 'Scout', 0),
  keep(430, 0, 'Footman'),
  keep(430, 0, 'Pikeman'),
  keep(430, 1, 'Grunt'),
  keep(430, 1, 'Cleaver'),
  cmd(700, 0, 'CancelNewest', 12),
  keep(720, 0, 'Footman'),
  cmd(900, 0, 'Build', 2, 'Farm', 0, 7, 7),
  cmd(900, 1, 'Build', 8, 'Boar Farm', 0, 28, 7),
  cmd(1200, 0, 'Demolish', 12),
  keep(1300, 1, 'Grunt', 0),
];
writeFileSync(new URL('p1-keep-training.replay', import.meta.url), lines.join('\n') + '\n');
