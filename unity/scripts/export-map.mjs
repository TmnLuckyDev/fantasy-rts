// AI-117a: deterministic export of Phaser map data (src/shared/map.ts, match-settings.ts) to a line-based text file.
// Usage: node unity/scripts/export-map.mjs [out.txt]   (default unity/Assets/AshAndIron/Maps/Resources/AshAndIronMaps/ashford-classic.map.txt)
// Format: docs/team/ai-117a-map-data.md. Only map-making code is read; nothing in src/ is changed.
import { writeFileSync, mkdirSync } from 'node:fs'
import { dirname, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'
import { ashfordClassic, mapForSettings, mapIds, TILE } from '../../src/shared/map.ts'
import { defaultMatchSettings } from '../../src/shared/match-settings.ts'

const here = dirname(fileURLToPath(import.meta.url))
// AI-162: `node export-map.mjs <mapId> [out]` exports ashford-expanded, pinewatch-vale, ironbreak-pass or twinmere-basin as the
// Phaser fixed-start map (mapForSettings with the default settings, no seed: bases and mirrored deposits placed). With no id
// the first argument is the output path and the Classic map is exported exactly as before (AI-117a bytes unchanged).
const dir = resolve(here, '../Assets/AshAndIron/Maps/Resources/AshAndIronMaps')
const files = { 'ashford-original': 'ashford-classic', 'ashford-expanded': 'ashford-expanded', 'pinewatch-vale': 'pinewatch-vale', 'ironbreak-pass': 'ironbreak-pass', 'twinmere-basin': 'twinmere-basin' }
const id = mapIds.includes(process.argv[2]) ? process.argv[2] : 'ashford-original'
if (id !== process.argv[2] && process.argv[2] && process.argv[2] in files === false && /^[a-z]+-[a-z]+$/.test(process.argv[2])) throw new Error(`unknown or unsupported map id ${process.argv[2]}`)
const outArg = id === process.argv[2] ? process.argv[3] : process.argv[2]
if (!(id in files)) throw new Error(`map ${id} is not exported`)
const out = resolve(outArg ?? resolve(dir, files[id] + '.map.txt'))
const settings = defaultMatchSettings(id)
const map = id === 'ashford-original' ? ashfordClassic : mapForSettings(settings)
const glyph = { grass: 'g', road: 'r', forest: 'f', water: 'w', rock: 'k', bridge: 'b', mine: 'm', quarry: 'q' }
const { width, height, tiles } = map
const lines = ['ashiron-map 1', `id ${map.id}`, `name ${map.name}`, `size ${width} ${height}`,
  'legend g=grass r=road f=forest w=water k=rock b=bridge m=mine q=quarry']
for (let y = 0; y < height; y++) {
  lines.push(`row ${y} ${tiles.slice(y * width, (y + 1) * width).map(t => glyph[t] ?? (() => { throw new Error(`tile ${t}`) })()).join('')}`)
}
for (const faction of ['human', 'orc']) {
  const p = map.bases[faction]
  lines.push(`base ${faction} ${Math.floor(p.x / TILE)} ${Math.floor(p.y / TILE)}`)
}
// stock -1 and workers -1 mean unlimited (Phaser settings null).
const lim = v => v === null ? -1 : v
for (const [resource, tile] of [['gold', 'mine'], ['stone', 'quarry'], ['wood', 'forest']]) {
  const s = settings.sources[resource]
  lines.push(`source ${resource} ${tile} perhalf=${s.count} stock=${lim(s.stock)} workers=${lim(s.workers)}`)
}
for (const [resource, tile] of [['gold', 'mine'], ['stone', 'quarry']]) {
  for (let i = 0; i < tiles.length; i++) if (tiles[i] === tile) lines.push(`deposit ${resource} ${i % width} ${Math.floor(i / width)}`)
}
const fnv = text => { let h = 0x811c9dc5; for (const b of Buffer.from(text, 'utf8')) { h ^= b; h = Math.imul(h, 0x01000193) >>> 0 } return h.toString(16).padStart(8, '0') }
lines.push(`checksum fnv1a32 ${fnv(lines.join('\n') + '\n')}`)
mkdirSync(dirname(out), { recursive: true })
writeFileSync(out, lines.join('\n') + '\n')
console.log(`AI117A_MAP_EXPORTED ${out} lines=${lines.length} checksum=${lines.at(-1).split(' ')[2]}`)
