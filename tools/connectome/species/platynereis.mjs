// Platynereis dumerilii three-day-old larva: whole-body connectome including effector cells (muscles, ciliary bands,
// glands) from Verasztó et al. 2025. Soma positions and simplified arbours from the public CATMAID reconstruction.
import { readFileSync, readdirSync } from 'node:fs';
import { ConnectomeBuilder, NeuronClass, Side, Transmitter } from '../lib/connectome.mjs';

const CILIARY = /^(prototroch|paratroch|akrotroch|metatroch|crescentcell|ciliated|telotroch|apical)/i;

function transmitterOf(phenotype) {
  const p = (phenotype ?? '').toLowerCase();
  if (p.includes('cholinergic')) return Transmitter.Acetylcholine;
  if (p.includes('glutamatergic')) return Transmitter.Glutamate;
  if (p.includes('serotonergic')) return Transmitter.Serotonin;
  if (p.includes('dopaminergic')) return Transmitter.Dopamine;
  if (p.includes('adrenergic')) return Transmitter.Octopamine;
  if (p.trim()) return Transmitter.Peptide;
  return Transmitter.Unknown;
}

function classOf(name, tableClass) {
  if (/^MUS/.test(name)) return NeuronClass.Muscle;
  if (CILIARY.test(name)) return NeuronClass.Effector;
  if (tableClass === 'Sensory neuron') return NeuronClass.Sensory;
  if (tableClass === 'Interneuron') return NeuronClass.Interneuron;
  if (tableClass === 'Motor neuron') return NeuronClass.Motor;
  if (/^(SN|PRC|eyespot|CR|.*CR\b)|PRC/.test(name)) return NeuronClass.Sensory;
  if (/^(MN|MC|cMN|Ser-h1|Loop)/.test(name)) return NeuronClass.Motor;
  if (/^IN/.test(name)) return NeuronClass.Interneuron;
  if (/^(covercell|EC|flat|gland|pigment|spin|.*PU|.*PB)/.test(name)) return NeuronClass.Effector;
  return NeuronClass.Unknown;
}

function sideOf(name) {
  const token = name.split(' ')[0].split('_').pop();
  if (token === name.split(' ')[0]) return Side.None;
  if (/^[a-z]{0,2}l\d*$/.test(token)) return Side.Left;
  if (/^[a-z]{0,2}r\d*$/.test(token)) return Side.Right;
  return Side.None;
}

// Keeps roots, branch points, tips and a node every `step` nm along unbranched stretches.
function nameKey(name) {
  return name.split(';')[0].toLowerCase().replace(/clock/g, '').replace(/[^a-z0-9]/g, '');
}

function simplify(nodes, step) {
  const byId = new Map(nodes.map(n => [n[0], n]));
  const children = new Map();
  for (const n of nodes) if (n[1] !== null) { if (!children.has(n[1])) children.set(n[1], []); children.get(n[1]).push(n[0]); }
  const root = nodes.find(n => n[1] === null);
  if (!root) return [];
  const kept = [];
  const stack = [[root[0], -1, 0]];
  while (stack.length) {
    const [id, parentKept, travelled] = stack.pop();
    const n = byId.get(id);
    const kids = children.get(id) ?? [];
    const keep = parentKept < 0 || kids.length !== 1 || travelled >= step;
    let parent = parentKept, distance = travelled;
    if (keep) { kept.push({ p: [n[3], n[4], n[5]], parent: parentKept }); parent = kept.length - 1; distance = 0; }
    for (const k of kids) {
      const c = byId.get(k);
      stack.push([k, parent, distance + Math.hypot(c[3] - n[3], c[4] - n[4], c[5] - n[5])]);
    }
  }
  return kept;
}

export function buildPlatynereis(cache) {
  const lines = readFileSync(`${cache}/platynereis/full_connectome_adjacency_matrix.csv`, 'utf8').split(/\r?\n/).filter(Boolean);
  const header = lines[0].split(',').slice(1).map(s => s.replace(/"/g, ''));
  const rows = lines.slice(1).map(l => l.split(','));

  const skeletons = new Map();
  for (const file of readdirSync(`${cache}/platynereis/skeletons`)) {
    const data = JSON.parse(readFileSync(`${cache}/platynereis/skeletons/${file}`, 'utf8'));
    const name = data[data.length - 1].name;
    const skid = file.replace('.json', '');
    const entry = { skid, nodes: data[0], tags: data[2] ?? {} };
    skeletons.set(name, entry);
    skeletons.set(nameKey(name), entry);
    skeletons.set(`#${skid}`, entry);
  }
  // Matrix labels predate some CATMAID renames (prototroch_5A is now prototroch_5clock_A).
  const skeletonOf = name => skeletons.get(name) ?? skeletons.get(nameKey(name)) ?? skeletons.get(`#${/(\d{4,})\s*$/.exec(name.split(';')[0])?.[1]}`);

  const table = readFileSync(`${cache}/platynereis/neuronal_celltypes_table.csv`, 'utf8').split(/\r?\n/).slice(1).filter(Boolean);
  const bySkid = new Map();
  for (const line of table) {
    const cells = line.match(/("([^"]*)"|[^,]*)(,|$)/g).map(c => c.replace(/,$/, '').replace(/^"|"$/g, ''));
    const [typeName, , , cls, , , phenotype] = cells;
    for (const skid of (cells[10] ?? '').split(/\s+/).filter(Boolean)) bySkid.set(skid, { typeName, cls, phenotype });
  }

  const keep = header.map((name, i) => ({ name, i })).filter(({ name }) => !/^(fragment|SHORTfrg|SHORTFRG)/i.test(name));

  // Orientation: left/right named cells, dorsal vs ventral longitudinal muscles, prototroch vs pygidial cells.
  const somaOf = name => {
    const s = skeletonOf(name);
    if (!s) return null;
    const somaId = s.tags.soma?.[0];
    const node = (somaId !== undefined && s.nodes.find(n => n[0] === somaId)) || s.nodes.find(n => n[1] === null);
    return node ? [node[3], node[4], node[5]] : null;
  };
  const centroid = names => {
    const pts = names.map(somaOf).filter(Boolean);
    return [0, 1, 2].map(a => pts.reduce((s, p) => s + p[a], 0) / pts.length);
  };
  const left = centroid(keep.map(k => k.name).filter(n => sideOf(n) === Side.Left));
  const right = centroid(keep.map(k => k.name).filter(n => sideOf(n) === Side.Right));
  const dorsal = centroid(keep.map(k => k.name).filter(n => /^MUSlongD/.test(n)));
  const ventral = centroid(keep.map(k => k.name).filter(n => /^MUSlongV/.test(n)));
  const apical = centroid(keep.map(k => k.name).filter(n => /^(PRC|eyespot|SNaant|antCR|SNapic)/.test(n)));
  const posterior = centroid(keep.map(k => k.name).filter(n => /pyg/i.test(n)));
  const all = centroid(keep.map(k => k.name));
  const axisOf = (a, b) => { const d = [0, 1, 2].map(i => b[i] - a[i]); const m = d.map(Math.abs); const k = m.indexOf(Math.max(...m)); return { from: k, sign: Math.sign(d[k]) }; };
  const ax = { x: axisOf(left, right), y: axisOf(ventral, dorsal), z: axisOf(posterior, apical) };
  // The fixed specimen holds its head bent up by 23 degrees against the trunk (the angle between the planes of its
  // prototroch and its paratrochs) and its tail a little to one side. Both bends are taken out, the head's about the
  // neck, so that the cells lie in the straight body of the living animal.
  const ease = t => { const u = Math.min(1, Math.max(0, t)); return u * u * (3 - 2 * u); };
  const centre = [0.0739, 0.1097, 0.0783];
  const neck = [0.098, 0.076];
  const bend = Math.atan2(0.392, 0.919);
  const toBody = p => {
    const [x, y, z] = p.map(v => v * 1e-6);
    const dy = y - neck[0], dz = z - neck[1];
    const a = bend * ease((0.018 - dz * 0.96 - dy * 0.28) / 0.045);
    const c = Math.cos(a), s = Math.sin(a);
    const body = {
      x: ax.x.sign * (x - centre[0]),
      y: ax.y.sign * (neck[0] + dy * c - dz * s - centre[1]),
      z: ax.z.sign * (neck[1] + dy * s + dz * c - centre[2]),
    };
    body.x -= 0.014 * ease((-0.02 - body.z) / 0.055);
    return body;
  };

  const builder = new ConnectomeBuilder({
    species: 'platynereis',
    scientificName: 'Platynereis dumerilii',
    stage: 'three-day-old nectochaete larva',
    bodyLengthMm: 0.19,
    orientationAxes: ax,
    credits: [
      'Verasztó C et al. (2025) Whole-body connectome of a segmented annelid larva. eLife (Reviewed Preprint RP97964)',
      'Jasek S et al. (2022) Desmosomal connectomics of all somatic muscles in an annelid larva. eLife 11:e71231',
      'Randel N et al. (2015) Inter-individual stereotypy of the Platynereis larval visual connectome. eLife 4:e08069',
      'Verasztó C et al. (2017) Ciliomotor circuitry underlying whole-body coordination of ciliary activity in the Platynereis larva. eLife 6:e26000',
      'Bezares-Calderón LA et al. (2018) Neural circuitry of a polycystin-mediated hydrodynamic startle response for predator avoidance. eLife 7:e36262',
    ],
  });

  const prefixOf = n => n.replace(/[_ \-;].*$/, '').replace(/\d+$/, '');
  const prefixCentroids = new Map();
  for (const { name } of keep) { const p = somaOf(name); if (!p) continue; const k = prefixOf(name); const c = prefixCentroids.get(k) ?? { s: [0, 0, 0], n: 0 }; c.s = c.s.map((v, i) => v + p[i]); c.n++; prefixCentroids.set(k, c); }
  let fallbackOrdinal = 0;
  const fallbackPosition = name => {
    const c = prefixCentroids.get(prefixOf(name));
    const base = c ? toBody(c.s.map(v => v / c.n)) : { x: 0, y: 0, z: 0 };
    const a = (fallbackOrdinal++) * 2.39996;
    return { x: base.x + 0.008 * Math.cos(a), y: base.y + 0.008 * Math.sin(a), z: base.z };
  };
  const morphology = [];
  let placed = 0;
  for (const { name } of keep) {
    const s = skeletonOf(name);
    const table = s ? bySkid.get(s.skid) : null;
    const soma = somaOf(name);
    if (soma) placed++;
    const body = soma ? toBody(soma) : fallbackPosition(name);
    const cls = classOf(name, table?.cls);
    builder.addNeuron({
      name, type: table?.typeName ?? name.replace(/[_ ].*$/, ''), cls, side: sideOf(name),
      nt: cls === NeuronClass.Muscle || cls === NeuronClass.Effector ? Transmitter.Unknown : transmitterOf(table?.phenotype),
      ...body,
    });
    morphology.push(s ? simplify(s.nodes, 2500).map(k => ({ ...toBody(k.p), parent: k.parent })) : []);
  }
  builder.morphology = morphology;

  const indexOfColumn = new Map(keep.map((k, j) => [k.i, j]));
  let synapses = 0;
  for (const row of rows) {
    const preName = row[0].replace(/"/g, '');
    if (!builder.byName.has(preName)) continue;
    const pre = builder.indexOf(preName);
    for (let c = 1; c < row.length; c++) {
      const count = Number(row[c]);
      if (!count) continue;
      const post = indexOfColumn.get(c - 1);
      if (post === undefined) continue;
      builder.addChemical(pre, post, count);
      synapses += count;
    }
  }
  builder.meta.notes = { synapses, cellsWithSoma: placed, cells: keep.length };

  const where = f => builder.neurons.map((n, i) => (f(n) ? i : -1)).filter(i => i >= 0);
  builder.addGroup('photo.adultEye', where(n => /^PRC_/.test(n.name)));
  builder.addGroup('photo.eyespot', where(n => /eyespot/i.test(n.name)));
  builder.addGroup('mechano.collar', where(n => /CR/.test(n.name) && n.cls === NeuronClass.Sensory));
  builder.addGroup('mechano.chaetal', where(n => /^chaeMech/.test(n.name)));
  builder.addGroup('sensory.all', where(n => n.cls === NeuronClass.Sensory));
  builder.addGroup('cilia.prototroch', where(n => /^prototroch/.test(n.name)));
  builder.addGroup('cilia.other', where(n => n.cls === NeuronClass.Effector && CILIARY.test(n.name) && !/^prototroch/.test(n.name)));
  builder.addGroup('muscle.chaetal', where(n => /^MUS(ac|chae)/.test(n.name)));
  builder.addGroup('muscle.longitudinal', where(n => /^MUSlong/.test(n.name)));
  builder.addGroup('muscle.all', where(n => n.cls === NeuronClass.Muscle));
  builder.addGroup('motor.ciliomotor', where(n => /^(MC|Ser-h1|Loop|cMN)/.test(n.name)));
  return builder;
}
