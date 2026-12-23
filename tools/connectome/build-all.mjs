// Converts the cached datasets into StreamingAssets/Connectomes/*.cnx and writes a provenance manifest.
import { mkdir, readdir, rm, writeFile } from 'node:fs/promises';
import { createHash } from 'node:crypto';
import { buildCelegans } from './species/celegans.mjs';
import { buildCelegansMale } from './species/celegans-male.mjs';
import { buildCiona } from './species/ciona.mjs';
import { buildPlatynereis } from './species/platynereis.mjs';
import { buildDrosophila } from './species/drosophila.mjs';
import { buildDrosophilaMale } from './species/drosophila-male.mjs';
import { SOURCES } from './sources.mjs';

const CACHE = new URL('./.cache', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1');
const OUT = new URL('../../Assets/StreamingAssets/Connectomes/', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1');
const only = process.argv.slice(2);
const builders = { celegans: buildCelegans, 'celegans-male': buildCelegansMale, ciona: buildCiona, platynereis: buildPlatynereis, drosophila: buildDrosophila,
  'drosophila-male': buildDrosophilaMale };

await mkdir(OUT, { recursive: true });
const manifest = { generated: new Date().toISOString().slice(0, 10), sources: SOURCES.map(s => ({ file: s.file, url: s.url, credit: s.credit })), species: {} };
for (const [name, build] of Object.entries(builders)) {
  if (only.length && !only.includes(name)) continue;
  const started = Date.now();
  const builder = await build(CACHE);
  const { pieces, meta } = builder.serialize();
  // name.cnx, name.1.cnx, name.2.cnx ...; what is left of a longer one goes.
  const files = pieces.map((_, i) => i ? `${name}.${i}.cnx` : `${name}.cnx`);
  for (const old of await readdir(OUT)) if (old.startsWith(`${name}.`) && old.endsWith('.cnx') && !files.includes(old)) await rm(OUT + old);
  const hash = createHash('sha256');
  for (const [i, piece] of pieces.entries()) {
    await writeFile(OUT + files[i], piece);
    hash.update(piece);
  }
  const size = pieces.reduce((sum, piece) => sum + piece.length, 0);
  manifest.species[name] = { files, bytes: size, sha256: hash.digest('hex'), neurons: meta.neuronCount, chemicalEdges: meta.chemicalEdges, gapEntries: meta.gapEntries };
  const classes = {};
  builder.neurons.forEach(n => { classes[n.cls] = (classes[n.cls] ?? 0) + 1; });
  console.log(`${name}: ${meta.neuronCount} cells, ${meta.chemicalEdges} chemical, ${meta.gapEntries} gap, ${(size / 1e6).toFixed(2)} MB in ${files.length}, ${((Date.now() - started) / 1000).toFixed(1)} s`);
  console.log(`  classes ${JSON.stringify(classes)} groups ${[...builder.groups].map(([k, v]) => `${k}:${v.length}`).join(' ')}`);
  console.log(`  notes ${JSON.stringify(meta.notes ?? {})} ${JSON.stringify(meta.orientation ?? meta.orientationAxes ?? '')}`);
}
if (!only.length) await writeFile(`${OUT}provenance.json`, JSON.stringify(manifest, null, 2));
