import { spawn } from 'node:child_process';
import { createHash, randomUUID } from 'node:crypto';
import { readFile, rename, rm, writeFile } from 'node:fs/promises';
import { tmpdir } from 'node:os';
import { join } from 'node:path';
import { createInterface } from 'node:readline';

const checkpointAt = 85;
const cacheDurationMs = 45_000;
const projectKey = createHash('sha256').update(new URL('../', import.meta.url).href).digest('hex').slice(0, 16);
const cachePath = join(tmpdir(), `ash-and-iron-codex-usage-${projectKey}.json`);

async function fetchUsageWindows() {
  const executable = process.platform === 'win32' ? 'codex.exe' : 'codex';
  const server = spawn(executable, ['app-server', '--listen', 'stdio://'], {
    stdio: ['pipe', 'pipe', 'ignore'],
    windowsHide: true,
  });
  const lines = createInterface({ input: server.stdout });
  const send = (message) => server.stdin.write(`${JSON.stringify(message)}\n`);
  let timeout;

  try {
    return await new Promise((resolve, reject) => {
      timeout = setTimeout(() => reject(new Error('Codex usage request timed out.')), 5_000);
      server.once('error', reject);
      server.once('exit', () => reject(new Error('Codex app server exited before returning usage.')));
      server.stdin.on('error', reject);

      lines.on('line', (line) => {
        let response;
        try {
          response = JSON.parse(line);
        } catch {
          return;
        }

        if (response.id === 1 && response.result) {
          send({ method: 'initialized' });
          send({ id: 2, method: 'account/rateLimits/read' });
        } else if (response.id === 2 && response.result) {
          const { rateLimits, rateLimitsByLimitId } = response.result;
          const buckets = Object.entries(rateLimitsByLimitId ?? {});
          if (buckets.length === 0 && rateLimits) {
            buckets.push([rateLimits.limitId ?? 'codex', rateLimits]);
          }
          const windows = buckets.flatMap(([bucket, limits]) =>
            ['primary', 'secondary'].flatMap((window) => {
              const usedPercent = limits?.[window]?.usedPercent;
              return Number.isFinite(usedPercent) ? [{ bucket, window, usedPercent }] : [];
            }),
          );
          resolve(windows);
        } else if ((response.id === 1 || response.id === 2) && response.error) {
          reject(new Error('Codex did not return quota data for this session.'));
        }
      });

      send({
        id: 1,
        method: 'initialize',
        params: { clientInfo: { name: 'ash-and-iron-team', version: '1.0.0' } },
      });
    });
  } finally {
    clearTimeout(timeout);
    lines.close();
    server.kill();
  }
}

async function readUsageWindows(useCache) {
  if (useCache) {
    const cached = await readFile(cachePath, 'utf8').then(JSON.parse).catch(() => null);
    const age = Date.now() - cached?.checkedAt;
    if (age >= 0 && age < cacheDurationMs && Array.isArray(cached.windows)) {
      return cached.windows;
    }
  }

  const windows = await fetchUsageWindows().catch(() => []);
  const pendingPath = `${cachePath}.${randomUUID()}`;
  try {
    await writeFile(pendingPath, JSON.stringify({ checkedAt: Date.now(), windows }));
    await rename(pendingPath, cachePath);
  } catch {
    await rm(pendingPath, { force: true }).catch(() => {});
  }
  return windows;
}

const hookEvent = process.argv[2] === '--hook' ? process.argv[3] : undefined;
// Drain the hook input. This check needs no prompt, transcript or tool payload.
if (hookEvent) process.stdin.resume();

const windows = await readUsageWindows(Boolean(hookEvent));
const highUsage = windows.some(({ usedPercent }) => usedPercent >= checkpointAt);
const checkpointMessage = `A Codex quota window is at least ${checkpointAt}% used. Stop starting Ash & Iron assignments. If you coordinate the team, ask every active role to checkpoint and wrap up. If you own an assignment, record progress, validation, blockers and the exact next action under its ID, then hand off. Keep unfinished work open in docs/team/backlog.md and update docs/team/checkpoint.md.`;

if (hookEvent) {
  if (highUsage) {
    console.log(JSON.stringify({
      hookSpecificOutput: { hookEventName: hookEvent, additionalContext: checkpointMessage },
    }));
  }
} else if (windows.length === 0) {
  console.log('Codex quota data is unavailable. Follow the team checkpoint routine and use any client usage warning.');
  process.exitCode = 1;
} else {
  for (const { bucket, window, usedPercent } of windows) {
    console.log(`${bucket} ${window} window is ${usedPercent}% used.`);
  }
  console.log(highUsage ? checkpointMessage : `Team checkpoint threshold is ${checkpointAt}% used.`);
}
