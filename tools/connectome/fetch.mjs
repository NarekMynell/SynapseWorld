// Downloads every published dataset the simulator is built from into .cache/.
// Re-running is cheap: files already present are skipped.
import { mkdir, writeFile, access, readFile } from 'node:fs/promises';
import { dirname, join } from 'node:path';
import { SOURCES } from './sources.mjs';

const CACHE = new URL('./.cache/', import.meta.url).pathname.replace(/^\/([A-Za-z]:)/, '$1');
const CATMAID = 'https://catmaid.jekelylab.ex.ac.uk';
const CATMAID_PROJECT = 11;

async function exists(path) {
  try { await access(path); return true; } catch { return false; }
}

async function download(url, path) {
  if (await exists(path)) return false;
  const response = await fetch(url);
  if (!response.ok) throw new Error(`${response.status} ${url}`);
  await mkdir(dirname(path), { recursive: true });
  await writeFile(path, Buffer.from(await response.arrayBuffer()));
  return true;
}

async function fetchJson(url, init) {
  for (let attempt = 1; ; attempt++) {
    const response = await fetch(url, init);
    if (response.ok) return response.json();
    if (attempt === 4) throw new Error(`${response.status} ${url}`);
    await new Promise(r => setTimeout(r, 1000 * attempt));
  }
}

async function fetchStaticSources() {
  for (const source of SOURCES) {
    const fresh = await download(source.url, join(CACHE, source.file));
    console.log(`${fresh ? 'downloaded' : 'cached    '} ${source.file}`);
  }
}

async function fetchWormMorphologies() {
  const listing = await fetchJson('https://api.github.com/repos/openworm/CElegansNeuroML/contents/CElegans/generatedNeuroML2?ref=master');
  const cells = listing.filter(f => f.name.endsWith('.cell.nml'));
  let fresh = 0;
  for (const cell of cells) {
    if (await download(cell.download_url, join(CACHE, 'celegans/morphology', cell.name))) fresh++;
  }
  console.log(`worm morphologies: ${cells.length} files (${fresh} new)`);
}

async function inParallel(items, limit, worker) {
  let next = 0;
  const runners = Array.from({ length: limit }, async () => {
    while (next < items.length) await worker(items[next++]);
  });
  await Promise.all(runners);
}

async function fetchPlatynereisSkeletons() {
  const skidsFile = join(CACHE, 'platynereis/connectome_skids.csv');
  const skids = (await readFile(skidsFile, 'utf8')).split(/\r?\n/).map(s => s.trim()).filter(s => /^\d+$/.test(s));

  let fresh = 0;
  await inParallel(skids, 4, async skid => {
    const path = join(CACHE, 'platynereis/skeletons', `${skid}.json`);
    if (await exists(path)) return;
    const name = await fetchJson(`${CATMAID}/${CATMAID_PROJECT}/skeleton/${skid}/neuronname`);
    const detail = await fetchJson(`${CATMAID}/${CATMAID_PROJECT}/skeletons/${skid}/compact-detail?with_tags=true`);
    detail.push({ name: name.neuronname });
    await mkdir(dirname(path), { recursive: true });
    await writeFile(path, JSON.stringify(detail));
    fresh++;
  });
  console.log(`platynereis skeletons: ${skids.length} (${fresh} new)`);
}

await fetchStaticSources();
await fetchWormMorphologies();
await fetchPlatynereisSkeletons();
console.log('done');
