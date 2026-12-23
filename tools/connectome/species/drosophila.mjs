// Drosophila melanogaster adult brain, FlyWire FAFB materialization 783.
// Neurons and signed synapse counts as used by Shiu et al. 2024 (Connectivity_783.parquet); cell classes, types,
// sides and positions from the FlyWire annotation release (Schlegel et al. 2024).
// The signs in that file follow the automatic transmitter prediction (Eckstein et al. 2024). Two cell classes are
// corrected here, because the prediction contradicts what is established for them:
//  - Antennal-lobe local neurons are GABAergic or glutamatergic, both inhibitory (Wilson & Laurent 2005; Chou et al.
//    2010; Liu & Wilson 2013), apart from a small cholinergic group (Shang et al. 2007) that the annotations name.
//    The prediction calls many of them cholinergic, serotonergic or dopaminergic, so most of their synapses excite,
//    and any odour then drives the whole brain into saturated activity that never stops.
//  - Photoreceptors release histamine, which inhibits their targets (Hardie 1989); the classifier has no histamine
//    class.
import { readFileSync } from 'node:fs';
import { parquetRead } from 'hyparquet';
import { compressors } from 'hyparquet-compressors';
import { ConnectomeBuilder, NeuronClass, Side, Transmitter } from '../lib/connectome.mjs';

const VOXEL_NM = [4, 4, 40];
const SUPER_CLASS = {
  sensory: NeuronClass.Sensory, sensory_ascending: NeuronClass.Sensory, central: NeuronClass.Interneuron,
  optic: NeuronClass.Optic, visual_projection: NeuronClass.VisualProjection, visual_centrifugal: NeuronClass.VisualCentrifugal,
  descending: NeuronClass.Descending, ascending: NeuronClass.Ascending, motor: NeuronClass.Motor, endocrine: NeuronClass.Endocrine,
};
const NT = {
  acetylcholine: Transmitter.Acetylcholine, glutamate: Transmitter.Glutamate, gaba: Transmitter.GABA,
  dopamine: Transmitter.Dopamine, serotonin: Transmitter.Serotonin, octopamine: Transmitter.Octopamine,
};
// Identified in Shiu et al. 2024 (example and figure notebooks).
const MN9 = '720575940660219265';
const ANTENNAL_GROOMING_DN = ['720575940616185531', '720575940629806974'];

export function readTsv(path) {
  const lines = readFileSync(path, 'utf8').split(/\r?\n/).filter(Boolean);
  const header = lines[0].split('\t');
  return lines.slice(1).map(line => {
    const cells = line.split('\t');
    return Object.fromEntries(header.map((h, i) => [h, cells[i] ?? '']));
  });
}

export async function readEdges(path) {
  const buffer = readFileSync(path);
  const file = buffer.buffer.slice(buffer.byteOffset, buffer.byteOffset + buffer.byteLength);
  const columns = ['Presynaptic_Index', 'Postsynaptic_Index', 'Excitatory x Connectivity'];
  const chunks = { Presynaptic_Index: [], Postsynaptic_Index: [], 'Excitatory x Connectivity': [] };
  await parquetRead({
    file, columns, compressors,
    onChunk: ({ columnName, columnData, rowStart }) => chunks[columnName].push({ rowStart, columnData }),
  });
  const total = chunks.Presynaptic_Index.reduce((s, c) => s + c.columnData.length, 0);
  const assemble = (name, Type) => {
    const out = new Type(total);
    for (const { rowStart, columnData } of chunks[name]) {
      for (let i = 0; i < columnData.length; i++) out[rowStart + i] = Number(columnData[i]);
    }
    return out;
  };
  return {
    pre: assemble('Presynaptic_Index', Uint32Array),
    post: assemble('Postsynaptic_Index', Uint32Array),
    weight: assemble('Excitatory x Connectivity', Int32Array),
  };
}

export async function buildDrosophila(cache) {
  const ids = readFileSync(`${cache}/drosophila/Completeness_783.csv`, 'utf8').split(/\r?\n/).slice(1)
    .filter(Boolean).map(line => line.split(',')[0]);
  const annotations = new Map(readTsv(`${cache}/drosophila/neuron_annotations.tsv`).map(a => [a.root_id, a]));

  const raw = ids.map(id => {
    const a = annotations.get(id);
    const p = a ? [Number(a.pos_x) * VOXEL_NM[0], Number(a.pos_y) * VOXEL_NM[1], Number(a.pos_z) * VOXEL_NM[2]] : null;
    return { id, a, p };
  });
  const annotated = raw.filter(r => r.a && Number.isFinite(r.p[0]));
  const missing = raw.length - annotated.length;

  // Orientation from anatomy: left vs right annotation, gustatory (ventral SEZ) vs ocellar (dorsal),
  // olfactory receptor neurons (anterior antennal lobe) vs Kenyon cells (posterior calyx).
  const mean = (rows, axis) => rows.reduce((s, r) => s + r.p[axis], 0) / rows.length;
  const where = f => annotated.filter(r => f(r.a));
  const xSign = Math.sign(mean(where(a => a.side === 'right'), 0) - mean(where(a => a.side === 'left'), 0));
  const ySign = Math.sign(mean(where(a => a.cell_sub_class === 'ocellar' || a.cell_class === 'ocellar'), 1) - mean(where(a => a.cell_class === 'gustatory'), 1));
  const zSign = Math.sign(mean(where(a => a.cell_class === 'olfactory'), 2) - mean(where(a => a.cell_class === 'Kenyon_Cell'), 2));
  const centre = [0, 1, 2].map(axis => mean(annotated, axis));
  const toBody = p => ({
    x: xSign * (p[0] - centre[0]) * 1e-6,
    y: ySign * (p[1] - centre[1]) * 1e-6,
    z: zSign * (p[2] - centre[2]) * 1e-6,
  });

  const builder = new ConnectomeBuilder({
    species: 'drosophila',
    scientificName: 'Drosophila melanogaster',
    stage: 'adult female brain (FAFB)',
    dataset: 'FlyWire v783, Shiu et al. 2024 neuron set',
    orientation: { xSign, ySign, zSign },
    unannotatedNeurons: missing,
    credits: [
      'Dorkenwald S et al. (2024) Neuronal wiring diagram of an adult brain. Nature 634:124-138',
      'Schlegel P et al. (2024) Whole-brain annotation and multi-connectome cell typing of Drosophila. Nature 634:139-152',
      'Shiu PK et al. (2024) A Drosophila computational brain model reveals sensorimotor processing. Nature 634:210-219',
      'Matsliah A et al. (2024) Neuronal parts list and wiring diagram for a visual system. Nature 634:166-180',
      'Eckstein N et al. (2024) Neurotransmitter classification from electron microscopy images at synaptic sites in Drosophila melanogaster. Cell 187:2574-2594',
    ],
  });

  for (const r of raw) {
    const a = r.a;
    const body = a && Number.isFinite(r.p[0]) ? toBody(r.p) : { x: 0, y: 0, z: 0 };
    builder.addNeuron({
      name: '',
      type: a?.cell_type || a?.hemibrain_type || '',
      cls: SUPER_CLASS[a?.super_class] ?? NeuronClass.Unknown,
      side: a?.side === 'left' ? Side.Left : a?.side === 'right' ? Side.Right : Side.None,
      nt: NT[a?.top_nt] ?? Transmitter.Unknown,
      ...body,
    });
  }
  builder.externalIds = ids;

  const edges = await readEdges(`${cache}/drosophila/Connectivity_783.parquet`);
  const corrected = applyKnownTransmitters(raw, edges);
  builder.setChemicalArrays(edges.pre, edges.post, edges.weight);
  builder.meta.notes = { edgesRead: edges.pre.length, ...corrected };

  addGroups(builder, raw);
  builder.meta.retina = retinotopy(builder, raw);
  return builder;
}

const TRANSMITTERS = new Set(['acetylcholine', 'gaba', 'glutamate', 'histamine', 'dopamine', 'serotonin', 'octopamine', 'tyramine']);

// First transmitter named in the curated field; entries such as "gaba-negative" are exclusions, not transmitters.
function knownTransmitter(text) {
  for (const token of (text || '').split(/[;,]/)) {
    const name = token.trim().toLowerCase();
    if (TRANSMITTERS.has(name)) return name;
  }
  return '';
}

// Makes the output of the two corrected classes inhibitory and reports how much changed.
function applyKnownTransmitters(raw, edges) {
  const inhibitory = new Uint8Array(raw.length);
  let histaminergic = 0, localNeurons = 0;
  raw.forEach((r, i) => {
    if (!r.a) return;
    const known = knownTransmitter(r.a.known_nt);
    if (known === 'histamine') { inhibitory[i] = 1; histaminergic++; }
    else if (r.a.cell_class === 'ALLN' && known !== 'acetylcholine' && known !== 'octopamine') { inhibitory[i] = 1; localNeurons++; }
  });
  let flippedEdges = 0, flippedSynapses = 0;
  for (let k = 0; k < edges.pre.length; k++) {
    if (!inhibitory[edges.pre[k]]) continue;
    const w = edges.weight[k];
    if (w > 0) { edges.weight[k] = -w; flippedEdges++; flippedSynapses += w; }
  }
  return { histaminergicCells: histaminergic, antennalLobeLocalNeuronsInhibitory: localNeurons, signCorrectedEdges: flippedEdges, signCorrectedSynapses: flippedSynapses };
}

function addGroups(b, raw) {
  const select = f => raw.map((r, i) => (r.a && f(r.a) ? i : -1)).filter(i => i >= 0);
  const bySide = (name, f) => {
    for (const side of ['left', 'right']) {
      const members = select(a => a.side === side && f(a));
      if (members.length) b.addGroup(`${name}.${side[0].toUpperCase()}`, members);
    }
  };

  b.addGroup('grn.sugar', select(a => a.cell_class === 'gustatory' && (a.cell_sub_class === 'sugar' || a.cell_sub_class === 'sugar/low_salt')));
  b.addGroup('grn.bitter', select(a => a.cell_class === 'gustatory' && a.cell_sub_class === 'bitter'));
  b.addGroup('grn.water', select(a => a.cell_class === 'gustatory' && a.cell_sub_class === 'water'));
  b.addGroup('grn.salt', select(a => a.cell_class === 'gustatory' && a.cell_sub_class === 'high_salt/heavy_metal'));
  b.addGroup('grn.lowsalt', select(a => a.cell_class === 'gustatory' && a.cell_sub_class === 'sugar/low_salt'));

  const glomeruli = new Set(raw.filter(r => r.a?.cell_type?.startsWith('ORN_')).map(r => r.a.cell_type));
  for (const g of [...glomeruli].sort()) b.addGroup(`orn.${g.slice(4)}`, select(a => a.cell_type === g));

  for (const type of ['R1-6', 'R7', 'R8']) bySide(`photo.${type}`, a => a.cell_class === 'visual' && a.cell_type === type);
  bySide('photo.ocellar', a => a.cell_class === 'visual' && a.cell_sub_class === 'ocellar');
  b.addGroup('jo.auditory', select(a => a.cell_class === 'mechanosensory' && a.cell_sub_class === 'auditory'));
  bySide('jo.windgravity', a => a.cell_class === 'mechanosensory' && a.cell_sub_class === 'wind_gravity');
  b.addGroup('mechano.bristle', select(a => a.cell_class === 'mechanosensory' && /bristle|grooming/.test(a.cell_sub_class)));
  b.addGroup('mechano.tastepeg', select(a => a.cell_class === 'mechanosensory' && a.cell_sub_class === 'taste peg'));
  b.addGroup('thermo.hot', select(a => a.cell_class === 'thermosensory' && a.cell_sub_class === 'heating'));
  b.addGroup('thermo.cold', select(a => a.cell_class === 'thermosensory' && a.cell_sub_class === 'cold'));
  b.addGroup('hygro.dry', select(a => a.cell_class === 'hygrosensory' && a.cell_sub_class === 'dry'));
  b.addGroup('hygro.moist', select(a => a.cell_class === 'hygrosensory' && (a.cell_sub_class === 'moist' || a.cell_sub_class === 'evaporative_cooling')));

  for (const dn of ['DNp01', 'MDN', 'DNa01', 'DNa02', 'DNp09', 'DNg100', 'DNg97', 'DNb05', 'DNg13', 'DNp02', 'DNp04', 'DNp06', 'DNp11', 'DNp15', 'DNg11', 'DNa15', 'DNb02', 'DNg01', 'DNa03', 'DNp07', 'DNp10']) {
    bySide(`dn.${dn}`, a => a.cell_type === dn && a.super_class === 'descending');
  }
  for (const family of ['DNg12', 'DNg02']) {
    bySide(`dn.${family}`, a => (a.cell_type || '').startsWith(family) && a.super_class === 'descending');
  }
  // Visual projection neurons that carry looming out of the optic lobe (Ache et al. 2019; Klapoetke et al. 2017).
  for (const type of ['LC4', 'LPLC2']) bySide(`vpn.${type}`, a => a.cell_type === type);
  const idIndex = new Map(raw.map((r, i) => [r.id, i]));
  b.addGroup('motor.MN9', [idIndex.get(MN9)]);
  b.addGroup('dn.antennalGrooming', ANTENNAL_GROOMING_DN.map(id => idIndex.get(id)));
}

// Retinotopic coordinates of photoreceptor terminals: per eye and type, the terminal sheet is flattened onto its
// two principal axes. The axis that follows the body's dorsoventral axis gives elevation; the other gives azimuth,
// mirrored for R7/R8 whose medulla terminals lie beyond the first optic chiasm.
function retinotopy(builder, raw) {
  const out = { index: [], elevation: [], azimuth: [] };
  for (const type of ['R1-6', 'R7', 'R8']) {
    for (const side of ['left', 'right']) {
      const members = raw.map((r, i) => i).filter(i => raw[i].a?.cell_type === type && raw[i].a?.side === side && raw[i].a?.cell_class === 'visual');
      if (members.length < 10) continue;
      const pts = members.map(i => builder.neurons[i]);
      const c = ['x', 'y', 'z'].map(k => pts.reduce((s, p) => s + p[k], 0) / pts.length);
      const centred = pts.map(p => [p.x - c[0], p.y - c[1], p.z - c[2]]);
      const axes = principalAxes(centred);
      // Pick the in-sheet axis most aligned with body Y for elevation.
      const [a1, a2] = [axes[0], axes[1]];
      const elevationAxis = Math.abs(a1[1]) > Math.abs(a2[1]) ? a1 : a2;
      const azimuthAxis = elevationAxis === a1 ? a2 : a1;
      const eSign = Math.sign(elevationAxis[1]) || 1;
      const zSign = (Math.sign(azimuthAxis[2]) || 1) * (type === 'R1-6' ? 1 : -1);
      const project = (v, axis) => v[0] * axis[0] + v[1] * axis[1] + v[2] * axis[2];
      const es = centred.map(v => eSign * project(v, elevationAxis));
      const as = centred.map(v => zSign * project(v, azimuthAxis));
      const range = values => { const s = [...values].sort((x, y) => x - y); return [s[Math.floor(s.length * 0.02)], s[Math.floor(s.length * 0.98)]]; };
      const [eMin, eMax] = range(es), [aMin, aMax] = range(as);
      members.forEach((index, k) => {
        out.index.push(index);
        out.elevation.push(+(clamp(-1 + 2 * (es[k] - eMin) / (eMax - eMin))).toFixed(3));
        out.azimuth.push(+(clamp(-1 + 2 * (as[k] - aMin) / (aMax - aMin))).toFixed(3));
      });
    }
  }
  return out;
}

function clamp(v) { return Math.max(-1, Math.min(1, v)); }

// Eigenvectors of the 3x3 covariance (power iteration with deflation), largest first.
function principalAxes(points) {
  const cov = [[0, 0, 0], [0, 0, 0], [0, 0, 0]];
  for (const p of points) for (let i = 0; i < 3; i++) for (let j = 0; j < 3; j++) cov[i][j] += p[i] * p[j];
  const axes = [];
  for (let k = 0; k < 2; k++) {
    let v = [1, 0.5, 0.25];
    for (let it = 0; it < 200; it++) {
      let w = [0, 1, 2].map(i => cov[i][0] * v[0] + cov[i][1] * v[1] + cov[i][2] * v[2]);
      for (const a of axes) { const d = w[0] * a[0] + w[1] * a[1] + w[2] * a[2]; w = w.map((x, i) => x - d * a[i]); }
      const n = Math.hypot(...w) || 1;
      v = w.map(x => x / n);
    }
    axes.push(v);
  }
  return axes;
}
