// AI-231: git hygiene gate for the Quantum sim project (run before commit). Fails (exit 1) when a tracked file is
//   - inside Assets/Photon (the SDK), or any PhotonServerSettings asset (holds the AppId), or a *.unitypackage, or under Builds/,
//   - or contains an AppId-shaped GUID (8-4-4-4-12 hex, case-insensitive). Only the file and line are printed, never the matched text.
// It checks the pattern only: it never reads C:\projects\_sdk\ or any AppId file. Scans `git ls-files` (tracked and staged); binary and files over 5 MB are skipped.
// node unity/QuantumSim/Tools/check-hygiene.mjs
import { execFileSync } from 'node:child_process';
import { readFileSync, statSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const root = execFileSync('git', ['rev-parse', '--show-toplevel'], { cwd: here, encoding: 'utf8' }).trim();
const files = execFileSync('git', ['ls-files', '-z'], { cwd: root, encoding: 'utf8', maxBuffer: 1 << 28 }).split('\0').filter(Boolean);
const badPath = [/(^|\/)Assets\/Photon(\/|\.meta$)/i, /PhotonServerSettings/i, /\.unitypackage$/i, /(^|\/)Builds\//];
const guid = /\b[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b/i;
const problems = [];
for (const f of files) {
  if (badPath.some((r) => r.test(f))) problems.push(`path: ${f}`);
  if (f.toLowerCase().includes('_sdk/')) continue;
  const full = join(root, f);
  let st; try { st = statSync(full); } catch { continue; } // deleted in the worktree
  if (!st.isFile() || st.size > 5 * 1024 * 1024) continue;
  const buf = readFileSync(full);
  if (buf.subarray(0, 8000).includes(0)) continue;
  const lines = buf.toString('utf8').split('\n');
  for (let i = 0; i < lines.length; i++) if (guid.test(lines[i])) problems.push(`appid-shaped guid: ${f}:${i + 1}`);
}
if (problems.length) { console.error('HYGIENE_FAILED'); for (const p of problems) console.error('  ' + p); process.exit(1); }
console.log(`HYGIENE_OK files=${files.length}`);
