// AI-366 guard: every Train/Build kind in the given replays must exist in rules-export.json (kindByRole), so a rename cannot silently turn a script into all-rejected commands.
// node check-replay-kinds.mjs <rules-export.json> <replay>...   exit 0 ok, 1 unknown kind.
import fs from 'node:fs';
const [, , rulesPath, ...files] = process.argv;
const rules = JSON.parse(fs.readFileSync(rulesPath, 'utf8'));
const known = new Set(Object.values(rules).flatMap(r => Array.isArray(r?.kindByRole) ? r.kindByRole : []));
for (const r of Object.values(rules)) if (r && typeof r === 'object') for (const v of Object.values(r)) if (Array.isArray(v?.kindByRole)) v.kindByRole.forEach(k => known.add(k));
const walk = o => { if (o && typeof o === 'object') { if (Array.isArray(o.kindByRole)) o.kindByRole.forEach(k => known.add(k)); for (const v of Object.values(o)) walk(v); } };
walk(rules);
let bad = 0, checked = 0;
for (const f of files) for (const [i, line] of fs.readFileSync(f, 'utf8').split(/\r?\n/).entries()) {
  const t = line.trim().split(/\s+/);
  if (t[0] !== 'cmd' || (t[3] !== 'Train' && t[3] !== 'Build')) continue;
  const kind = t.slice(10).join(' '); checked++;
  if (!known.has(kind)) { console.log(`UNKNOWN_KIND ${f}:${i + 1} ${t[3]} "${kind}"`); bad++; }
}
console.log(bad ? `REPLAY_KINDS_FAILED unknown=${bad}` : `REPLAY_KINDS_OK checked=${checked}`);
process.exit(bad ? 1 : 0);
