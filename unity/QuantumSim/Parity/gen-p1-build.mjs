// AI-238: emits the AI-221 replay inputs for construction and production parity.
import { writeFileSync } from 'node:fs';

const command = (tick, seat, kind, ids = '-', extra = '-', x = 0, y = 0, x2 = 0, y2 = 0, target = 0) =>
  [tick, seat, kind, ids, x, y, x2, y2, target, extra].join(' ');
const build = (tick, seat, worker, kind, x, y) => command(tick, seat, 'Build', worker, kind, x, y);
const train = (tick, seat, producer, kind) => command(tick, seat, 'Train', producer, kind);
const order = (tick, seat, id, type, x = 0, y = 0, target = 0) => command(tick, seat, 'Issue', id, type, x, y, 0, 0, target);

function write(name, races, map, ticks, rows) {
  const replay = ['AIREPLAY 1', `setup ${races} normal nocomputer`, `settings ${map} 500 1000,1000,1000 0,0,0 0,0,0 0`,
    `ticks ${ticks}`, 'every 5', ...rows.map(row => 'cmd ' + row)].join('\n') + '\n';
  writeFileSync(new URL(`p1-build-${name}.replay`, import.meta.url), replay);
}

write('first-land', 'human orc', 'first-land', 1170, [
  build(1, 0, 2, 'Barracks', 9, 9), build(1, 0, 3, 'Farm', 9, 16), build(1, 0, 4, 'Blacksmith', 11, 16),
  order(2, 0, 3, 'Stop'), order(2, 0, 4, 'Stop'), command(2, 0, 'QueueBuild', '3,13,14'),
  train(3, 0, 1, 'Peasant'), command(3, 0, 'ScoutTrain'), command(3, 0, 'CancelNewest', 1),
  command(6, 0, 'RallySet', 1, '-', 5, 7), order(10, 0, 2, 'Repair', 0, 0, 12),
  build(25, 0, 4, 'Settlement', 10, 18), command(45, 0, 'CancelFoundation', 15), build(48, 0, 4, 'Settlement', 10, 18),
  command(130, 0, 'RallyClear', 1),
  train(220, 0, 12, 'Footman'), train(220, 0, 12, 'Pikeman'), command(220, 0, 'CancelNewest', 12),
  train(221, 0, 12, 'Pikeman'), command(222, 0, 'RallySet', 12, '-', 12, 9),
  command(400, 0, 'BuildWallLine', 2, '-', 12, 12, 14, 12),
  command(525, 0, 'Dismiss', 17), train(575, 0, 12, 'Footman'), command(576, 0, 'Demolish', 12),
  // Hold the Human army back while the Grunt damages the Hall. Then two workers compete for the repair assignment.
  order(600, 0, 5, 'Stop'), order(600, 0, 6, 'Stop'), order(600, 0, 18, 'Stop'), order(600, 0, 22, 'Stop'),
  order(600, 1, 11, 'Move', 8, 13), order(910, 1, 11, 'Attack', 0, 0, 1), order(970, 1, 11, 'Stop'),
  command(975, 0, 'IssueGroup', '2,3', 'Repair', 0, 0, 0, 0, 1)
]);

write('ashford', 'dwarf undead', 'ashford-original', 660, [
  build(1, 1, 8, 'Crypt', 84, 27), build(1, 1, 9, 'Graveyard', 84, 29),
  train(2, 1, 7, 'Thrall'), train(3, 1, 7, 'Grave Wisp'),
  command(4, 1, 'RallySet', 7, '-', 85, 30),
  build(5, 0, 3, 'Iron Barracks', 6, 8), build(5, 0, 2, 'Deep Mine', 8, 15),
  command(10, 1, 'IssueGroup', '8,9', 'Build', 21, -1), command(11, 1, 'QueueBuild', '10,21,22'),
  train(230, 1, 21, 'Skeleton Warrior'), train(231, 1, 21, 'Bone Archer'), train(232, 1, 21, 'Ghoul'),
  command(235, 1, 'CancelNewest', 21), train(242, 0, 23, 'Ironbreaker'),
  command(244, 1, 'RallySet', 21, '-', 85, 25),
  command(550, 1, 'Demolish', 22)
]);

write('pinewatch', 'elf orc', 'pinewatch-vale', 720, [
  build(1, 0, 2, 'Blade Circle', 6, 3), build(1, 0, 3, 'Sacred Tree', 4, 5),
  order(2, 0, 2, 'Stop'), command(3, 0, 'IssueGroup', '2,4', 'Build', 21, -1),
  build(4, 0, 4, 'Settlement', 4, 9), train(5, 0, 1, 'Grove Tender'),
  command(6, 0, 'RallySet', 1, '-', 5, 9), command(7, 0, 'ScoutTrain'), command(8, 0, 'ScoutCancel'),
  build(140, 0, 3, 'Ranger Lodge', 9, 3),
  train(220, 0, 21, 'Bladedancer'), train(222, 0, 21, 'Thorn Guard'), order(275, 0, 4, 'Gather'),
  train(340, 0, 24, 'Sylvan Archer'), command(345, 0, 'RallySet', 24, '-', 9, 1),
  train(350, 0, 24, 'Forest Sentinel'), command(351, 0, 'CancelNewest', 24)
]);
