import { build } from 'esbuild';
import { chromium } from 'playwright';
import { mkdir, writeFile } from 'node:fs/promises';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = fileURLToPath(new URL('../../', import.meta.url));
const out = join(root, 'unity', 'Assets', 'AshAndIron', 'Resources', 'AshAndIron', 'ReferenceArt');
const bundle = await build({
  stdin: {
    resolveDir: root,
    sourcefile: 'export-reference-art.ts',
    contents: `
      import { terrainTexture } from './src/client/art.ts';
      import { landmarkArt } from './unity/scripts/landmark-art.ts';
      import { entityTexture } from './src/client/sprites.ts';

      window.exportReferenceArt = () => {
        const files = {};
        const png = surface => surface.toDataURL('image/png').split(',')[1];
        const meadow = {
          name: 'Unity meadow swatch', width: 8, height: 8,
          tiles: Array(64).fill('grass'), bases: {},
        };
        files['meadow'] = png(terrainTexture(meadow, 0, 0, 8, 8));
        for (const kind of ['forest', 'rock', 'mine', 'quarry']) {
          const variants = kind === 'forest' || kind === 'rock' ? 3 : 1;
          for (let variant = 0; variant < variants; variant += 1) {
            files[kind + '-' + variant] = png(landmarkArt(kind, variant));
          }
        }
        for (const faction of ['human', 'orc']) {
          for (const kind of ['headquarters', 'barracks', 'farm', 'worker', 'blade', 'vanguard', 'pathfinder']) {
            const frames = kind === 'worker' || kind === 'blade' || kind === 'vanguard' || kind === 'pathfinder' ? 2 : 1;
            for (let frame = 0; frame < frames; frame += 1) {
              // Unity draws the worker's active and stowed tools as separate sprites.
              files[faction + '-' + kind + '-' + frame] = png(entityTexture(faction, kind, frame, 0, false));
            }
          }
        }
        return files;
      };
    `,
  },
  bundle: true,
  platform: 'browser',
  write: false,
});

const browser = await chromium.launch();
try {
  const page = await browser.newPage();
  await page.addScriptTag({ content: bundle.outputFiles[0].text });
  const files = await page.evaluate(() => window.exportReferenceArt());
  await mkdir(out, { recursive: true });
  const entries = Object.entries(files).filter(([name]) => {
    if (process.argv.includes('--workers')) return /^(human|orc)-worker-/.test(name);
    if (process.argv.includes('--landmarks')) return /^(forest|rock|mine|quarry)-/.test(name);
    return true;
  });
  await Promise.all(entries.map(([name, data]) =>
    writeFile(join(out, `${name}.png`), Buffer.from(data, 'base64'))));
  console.log(`Exported ${entries.length} original Ash & Iron textures for Unity.`);
} finally {
  await browser.close();
}
