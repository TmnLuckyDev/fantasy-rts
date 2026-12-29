// AI-517: seat 1 builds a wall line that seat 0 cannot see; a soldier and a worker of seat 0 are sent past it. Their path is the straight one until
// the wall comes into sight, then goes round it, and the wall stays known when they are sent again. Run from this folder: node gen-p1-walls.mjs
import { writeFileSync } from 'node:fs';

const rows = ['AIREPLAY 1', 'setup human orc normal nocomputer', 'settings first-land 500 3000,3000,3000 0,0,0 0,0,0 0', 'ticks 3600', 'every 5',
  'cmd 1 1 Issue 11 24 12 0 0 0 Move',
  'cmd 200 1 BuildWallLine 8 23 8 23 17 0 -', 'cmd 250 1 Issue 11 34 6 0 0 0 Move',
  'cmd 1500 0 Issue 5 25 12 0 0 0 Move', 'cmd 1500 0 Issue 4 25 15 0 0 0 Move',
  'cmd 2200 0 Issue 5 6 12 0 0 0 Move', 'cmd 2200 0 Issue 4 8 15 0 0 0 Move',
  'cmd 2900 0 Issue 5 25 12 0 0 0 Move', 'cmd 2900 0 Issue 4 25 15 0 0 0 Move'];
writeFileSync('p1-walls-unseen.replay', rows.join('\n') + '\n');
