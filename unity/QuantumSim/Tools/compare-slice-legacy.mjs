// AI-224 (Q-2): compares the oracle and the Quantum parity summaries block by block.
// node compare-summary.mjs <oracle.txt> <quantum.txt> [--pos N] [--gold N] [--hp N] [--from TICK]
// --defend-as-idle: an oracle unit in the Defend response (counterattack after being hit) matches a Quantum Idle unit; Defend borrows `cargo` as its anchor cell, so cargo is not compared then.
// Tolerances (defaults are exact): --pos = Chebyshev cells per unit, --gold = bank gold, --hp = hit points. Counts, orders, cargo and the
// accepted/rejected tallies are always exact. Ticks before --from (default 1: tick 0 differs by construction, extras spawn in the first step) are skipped.
import { readFileSync } from 'node:fs';

const [, , oraclePath, quantumPath, ...rest] = process.argv;
const opt = (name, def) => { const i = rest.indexOf(name); return i >= 0 ? Number(rest[i + 1]) : def; };
const defendAsIdle = rest.includes('--defend-as-idle'); let defendBlocks = 0;
const tol = { pos: opt('--pos', 0), gold: opt('--gold', 0), hp: opt('--hp', 0) }, from = opt('--from', 1);

function parse(path) {
  const blocks = new Map(); let cur = null;
  for (const line of readFileSync(path, 'utf8').split('\n')) {
    if (line.startsWith('SUMMARY')) { const m = /tick=(\d+) accepted=(\d+) rejected=(\d+)/.exec(line); cur = { tick: +m[1], accepted: +m[2], rejected: +m[3], teams: [], units: new Map(), blds: new Map() }; blocks.set(cur.tick, cur); }
    else if (!cur || line.startsWith('#') || line === '') continue;
    else if (line.startsWith('team')) { const m = /team(\d) units=(\d+) buildings=(\d+) ready=(\d+) gold=(-?\d+) wood=(-?\d+) stone=(-?\d+)/.exec(line); cur.teams[+m[1]] = m.slice(2).map(Number); }
    else if (line.startsWith('U ')) { const m = /U (\d+) t(\d) (\w+) hp=(-?\d+) at=(\d+),(\d+) order=(\w+) cargo=(\d+)/.exec(line); cur.units.set(+m[1], { team: +m[2], role: m[3], hp: +m[4], x: +m[5], y: +m[6], order: m[7], cargo: +m[8] }); }
    else if (line.startsWith('B ')) { const m = /B (\d+) t(\d) (\w+) hp=(-?\d+) at=(\d+),(\d+) state=(\w+) work=(\d+)/.exec(line); cur.blds.set(+m[1], { team: +m[2], role: m[3], hp: +m[4], x: +m[5], y: +m[6], state: m[7], work: +m[8] }); }
  }
  return blocks;
}

const oracle = parse(oraclePath), quantum = parse(quantumPath);
let diffs = 0, blocksCompared = 0, maxPos = 0, maxGold = 0, maxHp = 0; const rows = [];
for (const [tick, o] of oracle) {
  const q = quantum.get(tick); if (!q || tick < from) continue; blocksCompared++; const d = [];
  if (o.accepted !== q.accepted || o.rejected !== q.rejected) d.push(`accepted/rejected ${o.accepted}/${o.rejected} vs ${q.accepted}/${q.rejected}`);
  for (let t = 0; t < 2; t++) {
    const a = o.teams[t], b = q.teams[t];
    ['units', 'buildings', 'ready'].forEach((n, i) => { if (a[i] !== b[i]) d.push(`team${t} ${n} ${a[i]} vs ${b[i]}`); });
    const g = Math.abs(a[3] - b[3]); maxGold = Math.max(maxGold, g); if (g > tol.gold) d.push(`team${t} gold ${a[3]} vs ${b[3]}`);
    if (a[4] !== b[4] || a[5] !== b[5]) d.push(`team${t} wood/stone ${a[4]}/${a[5]} vs ${b[4]}/${b[5]}`);
  }
  for (const [id, u] of o.units) {
    const v = q.units.get(id); if (!v) { d.push(`unit ${id} missing in quantum`); continue; }
    const p = Math.max(Math.abs(u.x - v.x), Math.abs(u.y - v.y)); maxPos = Math.max(maxPos, p); if (p > tol.pos) d.push(`unit ${id} at ${u.x},${u.y} vs ${v.x},${v.y}`);
    const h = Math.abs(u.hp - v.hp); maxHp = Math.max(maxHp, h); if (h > tol.hp) d.push(`unit ${id} hp ${u.hp} vs ${v.hp}`);
    if (defendAsIdle && u.order === 'Defend' && v.order === 'Idle') { defendBlocks++; continue; }
    if (u.order !== v.order || u.cargo !== v.cargo) d.push(`unit ${id} order/cargo ${u.order}/${u.cargo} vs ${v.order}/${v.cargo}`);
  }
  for (const id of q.units.keys()) if (!o.units.has(id)) d.push(`unit ${id} extra in quantum`);
  for (const [id, b] of o.blds) { const v = q.blds.get(id); if (!v) { d.push(`building ${id} missing`); continue; } if (b.hp !== v.hp || b.state !== v.state || b.x !== v.x || b.y !== v.y || b.work !== v.work) d.push(`building ${id} ${JSON.stringify(b)} vs ${JSON.stringify(v)}`); }
  for (const id of q.blds.keys()) if (!o.blds.has(id)) d.push(`building ${id} extra in quantum`);
  diffs += d.length; rows.push({ tick, d });
}
for (const r of rows) console.log(`tick ${String(r.tick).padStart(5)}  ${r.d.length === 0 ? 'EQUAL' : r.d.length + ' diff(s): ' + r.d.slice(0, 4).join('; ')}`);
const final = [...oracle.keys()].pop(), fo = oracle.get(final), fq = quantum.get(final);
console.log(`defendAsIdleUnitBlocks=${defendBlocks}`);
console.log(`blocks=${blocksCompared} diffs=${diffs} maxPosCells=${maxPos} maxGoldDiff=${maxGold} maxHpDiff=${maxHp} tolerance=${JSON.stringify(tol)}`);
console.log(`final tick ${final}: oracle team0 ${fo.teams[0].join('/')} team1 ${fo.teams[1].join('/')} | quantum team0 ${fq?.teams[0]?.join('/')} team1 ${fq?.teams[1]?.join('/')}`);
console.log(diffs === 0 ? 'PARITY_EQUAL' : 'PARITY_DIFFERENCES');
process.exit(diffs === 0 && blocksCompared > 0 ? 0 : 1);
