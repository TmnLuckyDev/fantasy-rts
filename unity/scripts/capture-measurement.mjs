#!/usr/bin/env node
// AI-025: capture AI025 telemetry from a Unity Web build in the B-REF harness (Playwright Chromium, 420x740, DPR 1, touch).
// Result is "Unity Web emulated mobile viewport" evidence only, never device evidence.
//   node unity/scripts/capture-measurement.mjs http://127.0.0.1:4180/?d20=1 out.log [--timeout-s 420] [--command start@12,end@80]
// Commands use SendMessage on the runtime object. The stock template keeps unityInstance local, so the capture
// rewrites index.html in flight to publish it as window.unityInstance (the build on disk is not modified).
import { chromium } from 'playwright';
import { writeFileSync } from 'node:fs';
import { parseArgs } from 'node:util';

const { values, positionals } = parseArgs({ allowPositionals: true, options: { 'timeout-s': { type: 'string' }, command: { type: 'string' } } });
const [url, out] = positionals;
if (!url || !out) { console.error('usage: capture-measurement.mjs <url> <out.log> [--timeout-s N] [--command start@12,end@80]'); process.exit(2); }
const deadline = Date.now() + Number(values['timeout-s'] ?? 420) * 1000;
const commands = (values.command ?? '').split(',').filter(Boolean).map(c => { const [name, at] = c.split('@'); return { name, at: Number(at) * 1000, sent: false }; });

const browser = await chromium.launch({ headless: true });
const context = await browser.newContext({ viewport: { width: 420, height: 740 }, deviceScaleFactor: 1, hasTouch: true });
const page = await context.newPage();
const lines = [];
let windowEnded = false;
page.on('console', message => {
  const text = message.text();
  if (!text.includes('AI025 ')) return;
  lines.push(text);
  if (/AI025 M WINDOW_END /.test(text)) windowEnded = true;
});
await page.route(u => u.pathname === '/' || u.pathname.endsWith('/index.html'), async route => {
  const response = await route.fetch();
  const body = (await response.text()).replace('.then((unityInstance) => {', '.then((unityInstance) => { window.unityInstance = unityInstance;');
  await route.fulfill({ response, body });
});
const started = Date.now();
await page.goto(url, { waitUntil: 'domcontentloaded', timeout: 30000 });
const info = await page.evaluate(() => {
  const gl = document.createElement('canvas').getContext('webgl');
  const ext = gl && gl.getExtension('WEBGL_debug_renderer_info');
  return { renderer: ext ? gl.getParameter(ext.UNMASKED_RENDERER_WEBGL) : 'unknown', userAgent: navigator.userAgent };
});
while (Date.now() < deadline && !windowEnded) {
  for (const c of commands) {
    if (!c.sent && Date.now() - started >= c.at) {
      c.sent = true;
      await page.evaluate(name => window.unityInstance?.SendMessage('Ash & Iron First Match', 'MeasureCommand', name), c.name);
    }
  }
  await page.waitForTimeout(500);
}
await page.waitForTimeout(1500);
writeFileSync(out, `# capture ${new Date().toISOString()} url=${url} harness=B-REF 420x740 DPR1 touch renderer=${info.renderer}\n# ${info.userAgent}\n` + lines.join('\n') + '\n');
console.log(`captured ${lines.length} console messages, window ended=${windowEnded}, renderer=${info.renderer}`);
await browser.close();
process.exit(windowEnded ? 0 : 1);
