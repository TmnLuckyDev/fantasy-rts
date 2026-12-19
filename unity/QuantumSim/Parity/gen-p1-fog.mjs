// AI-240: generate the two-seat scouting and forest concealment replays.
import { writeFileSync } from 'node:fs';

function write(name, setup, map, ticks, every, rows) {
  const replay = ['AIREPLAY 1', `setup ${setup} normal nocomputer`,
    `settings ${map} 500 180,110,60 0,0,0 0,0,0 0`,
    `ticks ${ticks}`, `every ${every}`, ...rows];
  writeFileSync(new URL(name, import.meta.url), replay.join('\n') + '\n');
}

// Each seat explores and can retain memory independently. The Elf scouts have 10-cell sight.
// The same foundation site is requested before scouting and after the scouts have left.
write('p1-fog-scouting.replay', 'elf human', 'ashford-original', 240, 2, [
  'spawn 0 Scout 9 14',
  'spawn 0 Scout 8 14',
  'spawn 1 Scout 78 25',
  'cmd 0 0 Build 2 20 10 0 0 0 Sacred Tree',
  'cmd 1 0 IssueGroup 21,22 0 0 0 0 0 Explore',
  'cmd 1 1 Issue 23 0 0 0 0 0 Explore',
  'cmd 65 0 Issue 21 9 14 0 0 0 Move',
  'cmd 65 0 Issue 22 8 14 0 0 0 Move',
  'cmd 65 1 Issue 23 78 25 0 0 0 Move',
  'cmd 170 0 Build 2 20 10 0 0 0 Sacred Tree'
]);

// The Elf at (3,17) is next to First Land's fixed wood deposit. Its cell is already visible to
// Human, but the Scouts start outside detection range. When a Scout reaches (6,17), Attack works.
write('p1-fog-elf-ambush.replay', 'human elf', 'first-land', 100, 1, [
  'spawn 1 Blade 3 17',
  'spawn 0 Scout 10 17',
  'cmd 1 0 Issue 5 0 0 0 0 12 Attack',
  'cmd 2 0 Issue 13 6 17 0 0 0 Move',
  'cmd 33 0 Issue 5 0 0 0 0 12 Attack',
  'cmd 60 0 Issue 13 10 17 0 0 0 Move'
]);
