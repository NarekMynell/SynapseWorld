// Converts the cached datasets into StreamingAssets/Connectomes/*.cnx and writes a provenance manifest.
import { mkdir, writeFile } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import { buildCelegans } from './species/celegans.mjs';
import { buildCelegansMale } from './species/celegans-male.mjs';
import { buildCiona } from './species/ciona.mjs';
import { buildPlatynereis } from './species/platynereis.mjs';
import { buildDrosophila } from './species/drosophila.mjs';
import { SOURCES } from './sources.mjs';

const CACHE = new URL('./.cache', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1');
const OUT = new URL('../../Assets/StreamingAssets/Connectomes/', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1');
const only = process.argv.slice(2);
const builders = { celegans: buildCelegans, 'celegans-male': buildCelegansMale, ciona: buildCiona, platynereis: buildPlatynereis, drosophila: buildDrosophila };

await mkdir(OUT, { recursive: true });
const manifest = { generated: new Date().toISOString().slice(0, 10), sources: SOURCES.map(s => ({ file: s.file, url: s.url, credit: s.credit })), species: {} };
for (const [name, build] of Object.entries(builders)) {
  if (only.length && !only.includes(name)) continue;
  const started = Date.now();
  const builder = await build(CACHE);
  const { bytes, meta } = builder.serialize();
  await writeFile(`${OUT}${name}.cnx`, bytes);
  const sha256 = createHash('sha256').update(bytes).digest('hex');
  manifest.species[name] = { file: `${name}.cnx`, bytes: bytes.length, sha256, neurons: meta.neuronCount, chemicalEdges: meta.chemicalEdges, gapEntries: meta.gapEntries };
  const classes = {};
  builder.neurons.forEach(n => { classes[n.cls] = (classes[n.cls] ?? 0) + 1; });
  console.log(`${name}: ${meta.neuronCount} cells, ${meta.chemicalEdges} chemical, ${meta.gapEntries} gap, ${(bytes.length / 1e6).toFixed(2)} MB, ${((Date.now() - started) / 1000).toFixed(1)} s`);
  console.log(`  classes ${JSON.stringify(classes)} groups ${[...builder.groups].map(([k, v]) => `${k}:${v.length}`).join(' ')}`);
  console.log(`  notes ${JSON.stringify(meta.notes ?? {})} ${JSON.stringify(meta.orientation ?? meta.orientationAxes ?? '')}`);
}
if (!only.length) await writeFile(`${OUT}provenance.json`, JSON.stringify(manifest, null, 2));
