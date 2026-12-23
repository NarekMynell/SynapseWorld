// Drosophila melanogaster adult male: the brain of the male CNS connectome v1.0 (Berg et al. 2026), and of his nerve cord
// the taste cells of the legs that answer the cuticle of another fly with the ascending neurons they reach.
// The brain is whole, optic lobes included, as the female's is: the lobes work with graded potentials and are not driven
// by the eyes (what the eyes see is written into the visual projection neurons), but their background activity is part
// of what keeps a fly walking. Without them the forward neuron DNp09, whose main input is LC9, never fires.
// Left out is the rest of the nerve cord. Brain and cord close many loops, and in a network of fast synapses of one size
// some of them, once lit, keep themselves firing at the top rate for good (docs/science.md, "Limits"). So the cord is a
// model here as in the female, but for the one path through it that courtship cannot do without: an ascending neuron is
// kept if those taste cells reach it, and is given nothing but what they give it.
// Connections: those of at least MIN_SYNAPSES synapses, 4.1 of the 21.6 million pairs of these cells with two thirds of
// their synapses. The female's table has every pair down to a single synapse. With his weaker pairs in (tried from two
// synapses on) his brain was no more active in the neurons of walking, and the file five times the size.
// A synapse: this reconstruction counts 1.28 times the synapses FlyWire counts for the same connection (median over
// 3,770 connections between cell types that have as many cells in both and 300 synapses or more in FlyWire).
// Signs, as in Shiu et al.: a cell that releases GABA or glutamate inhibits, every other excites; histamine inhibits
// (Hardie 1989). The transmitter is the consensus of the release; where that is unclear, the prediction for the cell
// type, then for the cell, then what four fifths of its hemilineage use (Lacin et al. 2019), and acetylcholine for what
// is left, which sensory neurons of insects use.
// Corrections, where physiology or the female's brain contradicts what the table says:
//  - Antennal-lobe local neurons inhibit, apart from the cholinergic types (see drosophila.mjs).
//  - Those cholinergic local neurons excite the inhibitory ones through chemical synapses, and the projection neurons
//    through gap junctions, which the reconstruction does not show (Yaksi & Wilson 2010; Huang et al. 2010). Only what
//    they give the other local neurons is kept. Counted as fast excitation of full size, the 2,900 synapses each makes
//    on its like and the 2,400 on projection neurons (1,350 each in FlyWire) keep the lobe firing at 370 Hz by itself.
//  - The ascending neurons vAB3 (AN09B017, in seven types) are predicted glutamatergic; stimulated, they excite P1 and
//    mAL (Clowney et al. 2015), and the legs' taste cells of either kind activate mAL through them (Kallman et al. 2015).
//  - Those taste cells excite what they reach, whatever is predicted for them (Kallman et al. 2015).
//  - The table does not say where a synapse lies, and descending neurons meet again in the cord, which is not simulated.
//    What one type of them gives another is kept up to what FlyWire, which ends at the neck, counts between the same
//    two types, times 1.28: one pair here has 770 synapses each way and 55 in FlyWire, and holds itself at 170 Hz.
//  - The cells of a type that excite one another keep themselves firing once they are lit, if they give each other more
//    than the after-hyperpolarisation of the model takes away: more than HELD synapses a cell. FR1 has 480 a cell
//    here and 80 in FlyWire, and holds itself and what it drives at 100 to 140 Hz. Such a type is cut down to what
//    FlyWire counts within it, times 1.28, where it has more than that.
//  - Two cells that each fire the other with one spike are a switch that never goes off again in a network of fast
//    synapses that neither fail nor tire: the two GNG117 cells, with 940 synapses each way, hold the motor neuron of the
//    proboscis at 65 Hz for good once anything has lit them. One spike fires a rested cell from FIRES synapses on (a
//    synapse lifts it by 0.157 of its size at the most, and 7 mV are needed). Where both directions of a pair reach
//    that, both are cut to half of it.
// Positions: the brain as it was imaged, turned into the frame of the body. A sensory neuron has no cell body in the
// tissue and stands where its nerve enters; what comes up from the cord stands where the neck joins the brain.
import { readFileSync } from 'node:fs';
import { FeatherFile } from '../lib/feather.mjs';
import { readEdges as readFlyWireEdges, readTsv } from './drosophila.mjs';
import { ConnectomeBuilder, NeuronClass, Side, Transmitter } from '../lib/connectome.mjs';

const DIR = 'drosophila-male';
const ANNOTATIONS = 'body-annotations-male-cns-v1.0-minconf-0.5.feather';
const TRANSMITTERS = 'body-neurotransmitters-male-cns-v1.0.feather';
const WEIGHTS = 'connectome-weights-male-cns-v1.0-minconf-0.5-traced-only.feather';
// How many synapses this reconstruction counts where FlyWire counts one.
const PER_FLYWIRE_SYNAPSE = 1.28;
const MIN_SYNAPSES = 6;
// From how many synapses one spike fires a cell at rest: 7 mV over 0.157 of 0.275 mV / 1.28 each.
const FIRES = 208;
// How many synapses a cell may get from the others of its type before the type holds itself: each spike takes 0.3 mV
// for 0.3 s, and a synapse a second gives 0.275 mV / 1.28 for 5 ms.
const HELD = 84;
const VOXEL_MM = 8e-6;
// How far around its nerve root a sensory neuron is set, mm.
const ROOT_SPREAD = 0.014;

const CLASS = {
  ol_intrinsic: NeuronClass.Optic, ol_sensory: NeuronClass.Sensory,
  cb_sensory: NeuronClass.Sensory, sensory_ascending: NeuronClass.Sensory, sensory_descending: NeuronClass.Sensory, vnc_sensory: NeuronClass.Sensory,
  cb_intrinsic: NeuronClass.Interneuron, visual_projection: NeuronClass.VisualProjection, visual_centrifugal: NeuronClass.VisualCentrifugal,
  descending_neuron: NeuronClass.Descending, efferent_descending: NeuronClass.Descending, ascending_neuron: NeuronClass.Ascending,
  cb_motor: NeuronClass.Motor, cb_endocrine: NeuronClass.Endocrine, cb_efferent: NeuronClass.Endocrine,
};
// Of the cord: the taste cells of the legs that answer a fly's cuticle, and the ascending neurons.
const CUTICLE = { putative_ppk25: 'female', putative_ppk23: 'male' };
const LEG_NERVES = new Set(['ProLN', 'MesoLN', 'MetaLN']);
const legTaste = cell => cell.superclass === 'vnc_sensory' && CUTICLE[cell.receptorType] !== undefined && LEG_NERVES.has(cell.entryNerve);
const ascending = cell => cell.superclass === 'ascending_neuron';
const inBrain = cell => !legTaste(cell) && !ascending(cell);
const NT = {
  acetylcholine: Transmitter.Acetylcholine, glutamate: Transmitter.Glutamate, gaba: Transmitter.GABA, dopamine: Transmitter.Dopamine,
  serotonin: Transmitter.Serotonin, octopamine: Transmitter.Octopamine, histamine: Transmitter.Histamine,
};
const INHIBITS = new Set([Transmitter.GABA, Transmitter.Glutamate, Transmitter.Histamine]);
const FAST = new Set([Transmitter.Acetylcholine, Transmitter.Glutamate, Transmitter.GABA]);
// Shang et al. 2007, as named in the FlyWire annotations.
const CHOLINERGIC_LOCAL = new Set(['lLN1_bc', 'lLN2T_b', 'lLN2T_c', 'lLN2X03']);
const VAB3 = /^AN09B017[a-g]$/;
const LEGS = [['L1', 'ProLN', 'L'], ['L2', 'MesoLN', 'L'], ['L3', 'MetaLN', 'L'], ['R1', 'ProLN', 'R'], ['R2', 'MesoLN', 'R'], ['R3', 'MetaLN', 'R']];

// The rows of a table that pass, with the named columns.
function read(path, names, keep) {
  const file = new FeatherFile(path);
  const rows = [];
  for (let i = 0; i < file.batches.length; i++) {
    const batch = file.batch(i, names);
    for (let k = 0; k < batch.length; k++) {
      if (!keep(batch, k)) continue;
      const row = {};
      for (const name of names) row[name] = batch[name][k] ?? null;
      rows.push(row);
    }
  }
  file.close();
  return rows;
}

function readCells(cache) {
  const names = ['bodyId', 'type', 'flywireType', 'superclass', 'class', 'subclass', 'somaSide', 'rootSide', 'somaNeuromere', 'receptorType',
    'entryNerve', 'exitNerve', 'somaLocation', 'tosomaLocation', 'itoleeHl', 'trumanHl'];
  const cells = read(`${cache}/${DIR}/${ANNOTATIONS}`, names, (b, k) => CLASS[b.superclass[k]] !== undefined);
  for (const cell of cells) cell.bodyId = Number(cell.bodyId);
  return cells.filter(cell => cell.superclass !== 'vnc_sensory' || legTaste(cell));
}

// The transmitter of every cell, and how it was come by.
function assignTransmitters(cache, cells) {
  const byBody = new Map(cells.map(c => [c.bodyId, c]));
  const names = ['body', 'consensus_nt', 'celltype_predicted_nt', 'predicted_nt'];
  const how = { consensus: 0, type: 0, cell: 0, hemilineage: 0, sensory: 0, assumed: 0 };
  for (const row of read(`${cache}/${DIR}/${TRANSMITTERS}`, names, (b, k) => byBody.has(Number(b.body[k])))) {
    const cell = byBody.get(Number(row.body));
    for (const [source, value] of [['consensus', row.consensus_nt], ['type', row.celltype_predicted_nt], ['cell', row.predicted_nt]]) {
      if (cell.nt === undefined && NT[value] !== undefined) { cell.nt = NT[value]; how[source]++; }
    }
  }

  const lineage = cell => { const name = cell.itoleeHl || cell.trumanHl; return name && name !== 'TBD' && !name.startsWith('putative') ? name : null; };
  const counts = new Map();
  for (const cell of cells) {
    const name = lineage(cell);
    if (!name || !FAST.has(cell.nt)) continue;
    const tally = counts.get(name) ?? new Map();
    tally.set(cell.nt, (tally.get(cell.nt) ?? 0) + 1);
    counts.set(name, tally);
  }

  for (const cell of cells) {
    if (cell.nt !== undefined) continue;
    const tally = counts.get(lineage(cell));
    if (tally) {
      const total = [...tally.values()].reduce((a, b) => a + b, 0);
      const [most, share] = [...tally].sort((a, b) => b[1] - a[1])[0];
      if (total >= 10 && share >= 0.8 * total) { cell.nt = most; how.hemilineage++; continue; }
    }

    cell.nt = Transmitter.Acetylcholine;
    how[CLASS[cell.superclass] === NeuronClass.Sensory ? 'sensory' : 'assumed']++;
  }

  return how;
}

// The connections kept: among the cells of the brain, from the legs' taste cells to ascending neurons, and from the
// ascending neurons those reach into the brain.
function readEdges(cache, cells) {
  const index = new Map(cells.map((c, i) => [BigInt(c.bodyId), i]));
  const leg = cells.map(legTaste), up = cells.map(ascending);
  const file = new FeatherFile(`${cache}/${DIR}/${WEIGHTS}`);
  let pre = [], post = [], weight = [];
  let synapses = 0, kept = 0;
  for (let i = 0; i < file.batches.length; i++) {
    const batch = file.batch(i, ['body_pre', 'body_post', 'weight']);
    for (let k = 0; k < batch.length; k++) {
      const a = index.get(BigInt(batch.body_pre[k]));
      if (a === undefined) continue;
      const b = index.get(BigInt(batch.body_post[k]));
      if (b === undefined || leg[b] || up[b] !== leg[a]) continue;
      const w = Number(batch.weight[k]);
      synapses += w;
      if (w < MIN_SYNAPSES) continue;
      kept += w;
      pre.push(a); post.push(b); weight.push(w);
    }
  }
  file.close();

  const reached = new Uint8Array(cells.length);
  for (let k = 0; k < pre.length; k++) if (leg[pre[k]]) reached[post[k]] = 1;
  const stays = k => !up[pre[k]] || reached[pre[k]];
  const order = pre.map((_, k) => k).filter(stays);
  [pre, post, weight] = [pre, post, weight].map(list => order.map(k => list[k]));
  return { pre, post, weight, synapses, kept };
}

// What FlyWire counts: from one type of descending neuron to another, and within every type for each of its cells.
async function flyWireCounts(cache) {
  const ids = readFileSync(`${cache}/drosophila/Completeness_783.csv`, 'utf8').split(/\r?\n/).slice(1).filter(Boolean).map(line => line.split(',')[0]);
  const annotations = new Map(readTsv(`${cache}/drosophila/neuron_annotations.tsv`).map(a => [a.root_id, a]));
  const type = ids.map(id => { const a = annotations.get(id); return a ? a.cell_type || a.hemibrain_type : ''; });
  const descends = ids.map(id => annotations.get(id)?.super_class === 'descending');
  const edges = await readFlyWireEdges(`${cache}/drosophila/Connectivity_783.parquet`);
  const between = new Map(), within = new Map(), cells = new Map();
  for (const t of type) if (t) cells.set(t, (cells.get(t) ?? 0) + 1);
  for (let k = 0; k < edges.pre.length; k++) {
    const a = type[edges.pre[k]], b = type[edges.post[k]];
    if (!a || !b) continue;
    if (descends[edges.pre[k]] && descends[edges.post[k]]) between.set(`${a}>${b}`, (between.get(`${a}>${b}`) ?? 0) + Math.abs(edges.weight[k]));
    if (a === b && edges.weight[k] > 0) within.set(a, (within.get(a) ?? 0) + edges.weight[k]);
  }
  for (const [t, total] of within) within.set(t, total / cells.get(t));
  return { descending: new Set(type.filter((t, i) => t && descends[i])), between, types: new Set(cells.keys()), within };
}

// Takes from what descending neurons give each other the share that lies in the cord, by the count of FlyWire.
function leaveCordToTheCord(cells, wiring, flyWire) {
  const type = cells.map(c => (c.superclass === 'descending_neuron' ? c.flywireType || c.type || '' : ''));
  const known = k => flyWire.descending.has(type[wiring.pre[k]]) && flyWire.descending.has(type[wiring.post[k]]);
  const here = new Map();
  for (let k = 0; k < wiring.pre.length; k++) {
    if (!known(k)) continue;
    const pair = `${type[wiring.pre[k]]}>${type[wiring.post[k]]}`;
    here.set(pair, (here.get(pair) ?? 0) + wiring.weight[k]);
  }

  let taken = 0;
  for (let k = 0; k < wiring.pre.length; k++) {
    if (!known(k)) continue;
    const pair = `${type[wiring.pre[k]]}>${type[wiring.post[k]]}`;
    const share = PER_FLYWIRE_SYNAPSE * (flyWire.between.get(pair) ?? 0) / here.get(pair);
    if (share >= 1) continue;
    const less = Math.round(wiring.weight[k] * share);
    taken += wiring.weight[k] - less;
    wiring.weight[k] = less;
  }

  return taken;
}

// Cuts the types that excite themselves more than the model holds down to what FlyWire counts within them.
function holdSelfExcitation(cells, wiring, excites, flyWire) {
  const type = cells.map(c => c.flywireType || c.type || '');
  const count = new Map(), here = new Map();
  for (const t of type) if (t) count.set(t, (count.get(t) ?? 0) + 1);
  const own = k => type[wiring.pre[k]] && type[wiring.pre[k]] === type[wiring.post[k]] && excites[wiring.pre[k]] && wiring.pre[k] !== wiring.post[k];
  for (let k = 0; k < wiring.pre.length; k++) if (own(k)) here.set(type[wiring.pre[k]], (here.get(type[wiring.pre[k]]) ?? 0) + wiring.weight[k]);
  const share = new Map();
  for (const [t, total] of here) {
    const each = total / count.get(t), allowed = PER_FLYWIRE_SYNAPSE * (flyWire.within.get(t) ?? 0);
    if (each > HELD && each > allowed && flyWire.types.has(t)) share.set(t, Math.max(allowed, 0) / each);
  }

  let taken = 0;
  for (let k = 0; k < wiring.pre.length; k++) {
    if (!own(k) || !share.has(type[wiring.pre[k]])) continue;
    const less = Math.round(wiring.weight[k] * share.get(type[wiring.pre[k]]));
    taken += wiring.weight[k] - less;
    wiring.weight[k] = less;
  }

  return { types: share.size, synapses: taken };
}

const sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const unit = a => { const n = Math.hypot(...a) || 1; return a.map(v => v / n); };
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const mean = points => { const s = [0, 0, 0]; for (const p of points) { s[0] += p[0]; s[1] += p[1]; s[2] += p[2]; } return s.map(v => v / Math.max(1, points.length)); };

// A number between -1 and 1 that is always the same for the same cell.
function scatter(id, salt) {
  let h = Math.imul(id ^ (salt * 0x9E3779B1), 0x85EBCA6B);
  h ^= h >>> 15; h = Math.imul(h, 0xC2B2AE35); h ^= h >>> 13;
  return ((h >>> 0) / 0xFFFFFFFF) * 2 - 1;
}

// Where every cell lies in the body, mm about the middle of the brain; and how the brain was turned.
function place(cells, cordward) {
  for (const cell of cells) {
    const at = inBrain(cell) ? cell.somaLocation ?? cell.tosomaLocation : null;
    cell.at = at ? at.map(v => v * VOXEL_MM) : null;
    cell.side = cell.somaSide === 'L' || cell.somaSide === 'R' ? cell.somaSide : cell.rootSide === 'L' || cell.rootSide === 'R' ? cell.rootSide : null;
  }

  const where = f => cells.filter(c => c.at && f(c)).map(c => c.at);
  const centre = mean(where(() => true));
  const right = sub(mean(where(c => c.somaSide === 'R')), mean(where(c => c.somaSide === 'L')));
  // Forward in the body: from the Kenyon cells, which lie behind, to the projection neurons of the antennal lobes.
  const along = sub(mean(where(c => c.class === 'ALPN')), mean(where(c => c.class === 'Kenyon_Cell')));
  // Up in the body: away from the cord, which hangs on the underside of the brain.
  const above = sub(centre, cordward.map(v => v * VOXEL_MM));
  // The tissue lies along the axes of the picture: each direction of the body is the axis its landmarks point along most.
  const taken = new Set();
  const axis = v => {
    const order = [0, 1, 2].filter(a => !taken.has(a)).sort((a, b) => Math.abs(v[b]) - Math.abs(v[a]));
    taken.add(order[0]);
    const e = [0, 0, 0];
    e[order[0]] = Math.sign(v[order[0]]);
    return { e, sure: +(Math.abs(v[order[0]]) / (Math.hypot(...v) || 1)).toFixed(2) };
  };
  const x = axis(right), z = axis(along), y = axis(above);
  const frame = { centre, right: x.e, up: y.e, forward: z.e, sure: [x.sure, y.sure, z.sure] };
  const toBody = at => { const d = sub(at, centre); return [dot(d, x.e), dot(d, y.e), dot(d, z.e)]; };

  // Where the nerves enter: at the antennal lobe, on top of the brain and under the motor neurons of the mouthparts for
  // the nerves of the antenna, the ocelli and the mouthparts; lower still, in the middle, for what comes up the neck.
  const body = cells.map(c => (c.at ? toBody(c.at) : null));
  const at = f => mean(cells.map((c, i) => (body[i] && f(c) ? body[i] : null)).filter(Boolean));
  const roots = new Map();
  const root = cell => {
    const key = inBrain(cell) ? `${cell.entryNerve}|${cell.side}` : 'neck';
    if (roots.has(key)) return roots.get(key);
    const sided = c => !cell.side || c.somaSide === cell.side;
    let p;
    if (key === 'neck' || cell.superclass === 'sensory_ascending') {
      p = at(c => c.superclass === 'cb_motor');
      p = [0, p[1] - 0.07, p[2] - 0.03];
    } else if (cell.entryNerve === 'AN') {
      p = at(c => sided(c) && c.class === 'ALPN');
      p = [p[0], p[1], p[2] + 0.04];
    } else if (cell.entryNerve === 'ON') {
      p = at(c => c.class === 'Kenyon_Cell');
      p = [0, p[1] + 0.06, p[2] + 0.1];
    } else {
      p = at(c => sided(c) && c.superclass === 'cb_motor');
      p = [p[0], p[1] - 0.04, p[2]];
    }

    roots.set(key, p);
    return p;
  };

  // A cell of the brain whose cell body was not found stands among the others of its type on its side.
  const kin = new Map();
  cells.forEach((cell, i) => {
    if (!body[i] || !cell.type) return;
    const key = `${cell.type}|${cell.side}`;
    const sum = kin.get(key) ?? [0, 0, 0, 0];
    for (let a = 0; a < 3; a++) sum[a] += body[i][a];
    sum[3]++;
    kin.set(key, sum);
  });
  let atRoot = 0, amongKin = 0, unplaced = 0;
  const middle = at(() => true);
  cells.forEach((cell, i) => {
    if (body[i]) { cell.body = body[i]; return; }
    const rooted = CLASS[cell.superclass] === NeuronClass.Sensory && cell.superclass !== 'ol_sensory' || !inBrain(cell);
    const own = kin.get(`${cell.type}|${cell.side}`);
    const p = rooted ? root(cell) : own ? own.slice(0, 3).map(v => v / own[3]) : middle;
    if (rooted) atRoot++; else if (own) amongKin++; else unplaced++;
    cell.body = [0, 1, 2].map(a => p[a] + (rooted ? ROOT_SPREAD : 3 * ROOT_SPREAD) * scatter(cell.bodyId, a + 1));
  });
  return { frame, atRoot, amongKin, unplaced };
}

function addGroups(b, cells) {
  const select = f => cells.map((c, i) => (f(c) ? i : -1)).filter(i => i >= 0);
  const add = (name, members) => { if (members.length) b.addGroup(name, members); };
  const bySide = (name, f) => { for (const side of ['L', 'R']) add(`${name}.${side}`, select(c => c.side === side && f(c))); };
  const typed = (...types) => c => types.includes(c.type);
  const taste = c => c.class === 'gustatory' && c.subclass === 'labellar bristle';

  add('grn.sugar', select(c => taste(c) && (c.type === 'LB3c' || c.type === 'LB3b')));
  add('grn.bitter', select(c => taste(c) && /^LB1[a-d]$/.test(c.type ?? '')));
  add('grn.water', select(c => taste(c) && c.type === 'LB3a'));
  add('grn.salt', select(c => taste(c) && c.type === 'LB3d'));
  add('grn.lowsalt', select(c => taste(c) && c.type === 'LB3b'));
  // The cells of the legs' taste bristles that answer the cuticle of a fly (Thistle et al. 2012; Toda et al. 2012): those
  // with ppk25 the female's, those with ppk23 alone the male's (Kallman et al. 2015), as the reconstruction names them.
  for (const [leg, nerve, side] of LEGS) {
    for (const [receptor, whose] of Object.entries(CUTICLE)) {
      add(`grn.cuticle.${whose}.${leg}`, select(c => legTaste(c) && c.receptorType === receptor && c.entryNerve === nerve && c.rootSide === side));
    }
  }

  // Photoreceptors are not driven: as receptors they stay silent.
  for (const [name, type] of [['R1-6', 'R1-R6'], ['R7', 'R7'], ['R8', 'R8']]) bySide(`photo.${name}`, c => c.superclass === 'ol_sensory' && (c.type ?? '').startsWith(type));
  bySide('photo.other', c => c.superclass === 'ol_sensory' && !/^R(1-R6|7|8)/.test(c.type ?? ''));
  const glomeruli = new Set(cells.filter(c => c.type?.startsWith('ORN_')).map(c => c.type));
  for (const g of [...glomeruli].sort()) add(`orn.${g.slice(4)}`, select(c => c.type === g));

  const antenna = c => c.class === 'mechanosensory';
  add('jo.auditory', select(c => antenna(c) && c.subclass === 'auditory'));
  bySide('jo.windgravity', c => antenna(c) && c.subclass === 'wind_gravity');
  add('mechano.bristle', select(c => antenna(c) && (c.type?.startsWith('BM') || c.subclass === 'grooming')));
  add('mechano.tastepeg', select(c => antenna(c) && c.type?.startsWith('TPMN')));
  add('thermo.hot', select(typed('TRN_VP2')));
  add('thermo.cold', select(typed('TRN_VP3a', 'TRN_VP3b')));
  add('hygro.dry', select(typed('HRN_VP4')));
  add('hygro.moist', select(typed('HRN_VP5', 'HRN_VP1d')));

  const descending = c => c.superclass === 'descending_neuron';
  for (const dn of ['DNp01', 'MDN', 'DNa01', 'DNa02', 'DNp09', 'DNg100', 'DNg97', 'DNb05', 'DNg13', 'DNp02', 'DNp04', 'DNp06', 'DNp11', 'DNp15', 'DNg11',
    'DNa15', 'DNb02', 'DNg01', 'DNa03', 'DNp07', 'DNp10', 'DNp13', 'pIP10', 'pMP2', 'aSP22']) bySide(`dn.${dn}`, c => descending(c) && c.type === dn);
  for (const family of ['DNg12', 'DNg02']) bySide(`dn.${family}`, c => descending(c) && (c.type ?? '').startsWith(family));
  // Hampel et al. 2015; the two types Shiu et al. 2024 name in the female.
  add('dn.antennalGrooming', select(c => descending(c) && (c.type === 'DNg62' || c.type === 'DNge078')));
  add('motor.MN9', select(c => c.superclass === 'cb_motor' && c.type === 'MN9'));
  for (const type of ['LC4', 'LPLC2', 'LC10a', 'LC9']) bySide(`vpn.${type}`, c => c.superclass === 'visual_projection' && c.type === type);
  // For display: the P1 cluster (pC1 of the male), the inhibitory mAL, and what comes up from the taste of a fly.
  bySide('court.P1', c => /^pC1_/.test(c.type ?? ''));
  bySide('court.mAL', c => /^mAL_m/.test(c.type ?? ''));
  add('court.vAB3', select(c => VAB3.test(c.type ?? '')));
  add('court.ascending', select(ascending));
}

export async function buildDrosophilaMale(cache) {
  const all = readCells(cache);
  const transmitters = assignTransmitters(cache, all);
  const wiring = readEdges(cache, all);
  const flyWire = await flyWireCounts(cache);
  const inCord = leaveCordToTheCord(all, wiring, flyWire);

  // A cell that no kept connection reaches or leaves has no part in the network.
  const wired = new Uint8Array(all.length);
  for (let k = 0; k < wiring.pre.length; k++) if (wiring.weight[k] > 0) wired[wiring.pre[k]] = wired[wiring.post[k]] = 1;
  const renumber = new Int32Array(all.length).fill(-1);
  const cells = all.filter((_, i) => wired[i]);
  let next = 0;
  all.forEach((_, i) => { if (wired[i]) renumber[i] = next++; });
  // The cord lies toward the cell bodies of what was left out of it.
  const placed = place(cells, mean(all.filter(c => !inBrain(c) && c.somaLocation).map(c => c.somaLocation)));

  const builder = new ConnectomeBuilder({
    species: 'drosophila-male',
    scientificName: 'Drosophila melanogaster',
    stage: 'adult male brain',
    dataset: 'Male CNS v1.0: the brain, and the legs\' taste of a fly',
    credits: [
      'Berg S et al. (2026) Sexual dimorphism in the complete Drosophila male central nervous system connectome. Cell 189:5504-5526',
      'Eckstein N et al. (2024) Neurotransmitter classification from electron microscopy images at synaptic sites in Drosophila melanogaster. Cell 187:2574-2594',
      'Shiu PK et al. (2024) A Drosophila computational brain model reveals sensorimotor processing. Nature 634:210-219',
    ],
  });

  for (const cell of cells) {
    builder.addNeuron({
      name: '', type: cell.type || cell.flywireType || '', cls: CLASS[cell.superclass],
      side: cell.side === 'L' ? Side.Left : cell.side === 'R' ? Side.Right : Side.None, nt: cell.nt,
      x: cell.body[0], y: cell.body[1], z: cell.body[2],
    });
  }
  builder.externalIds = cells.map(c => c.bodyId);

  const lateral = cell => cell.class === 'ALLN' && CHOLINERGIC_LOCAL.has(cell.type);
  const receptor = cell => CLASS[cell.superclass] === NeuronClass.Sensory;
  let localInhibitory = 0, madeExcitatory = 0, lateralLeftOut = 0, toSelf = 0;
  const sign = all.map(cell => {
    if (VAB3.test(cell.type ?? '')) { madeExcitatory++; return 1; }
    if (legTaste(cell)) return 1;
    if (cell.class === 'ALLN' && cell.nt !== Transmitter.Octopamine && !CHOLINERGIC_LOCAL.has(cell.type)) {
      if (!INHIBITS.has(cell.nt)) localInhibitory++;
      return -1;
    }

    return INHIBITS.has(cell.nt) ? -1 : 1;
  });
  // A receptor is not fired by synapses in the model, so those of its type cannot hold it.
  const held = holdSelfExcitation(all, wiring, all.map((cell, i) => sign[i] > 0 && !receptor(cell)), flyWire);
  const pre = [], post = [], weight = [];
  for (let k = 0; k < wiring.pre.length; k++) {
    const a = wiring.pre[k], b = wiring.post[k];
    // Shiu et al. have no cell that synapses on itself.
    if (a === b) { toSelf++; continue; }
    if (wiring.weight[k] === 0) continue;
    if (lateral(all[a]) && (all[b].class !== 'ALLN' || lateral(all[b]))) { lateralLeftOut += wiring.weight[k]; continue; }
    pre.push(renumber[a]);
    post.push(renumber[b]);
    weight.push(sign[a] * wiring.weight[k]);
  }
  const strong = new Map();
  for (let k = 0; k < pre.length; k++) if (weight[k] >= FIRES) strong.set(pre[k] * cells.length + post[k], k);
  let switches = 0;
  for (const [key, k] of strong) {
    const back = strong.get(post[k] * cells.length + pre[k]);
    if (back === undefined || pre[k] > post[k]) continue;
    weight[k] = weight[back] = FIRES >> 1;
    switches++;
  }
  builder.setChemicalArrays(Uint32Array.from(pre), Uint32Array.from(post), Int32Array.from(weight));
  addGroups(builder, cells);
  builder.meta.notes = {
    cellsRead: all.length, cellsWithoutAKeptConnection: all.length - cells.length, minSynapses: MIN_SYNAPSES,
    synapsesKept: +(wiring.kept / wiring.synapses).toFixed(3), transmitterFrom: transmitters,
    antennalLobeLocalNeuronsInhibitory: localInhibitory, vAB3Excitatory: madeExcitatory,
    synapsesOfCholinergicLocalNeuronsLeftOut: lateralLeftOut, connectionsOfACellWithItself: toSelf,
    synapsesBetweenDescendingNeuronsLeftToTheCord: inCord, pairsThatFireEachOtherCut: switches,
    typesCutToTheirSelfExcitationInFlyWire: held.types, synapsesTakenFromThem: held.synapses,
    cellsPlacedAtNerveRoot: placed.atRoot, cellsPlacedAmongTheirType: placed.amongKin, cellsPlacedAtTheMiddle: placed.unplaced, frame: placed.frame,
    legTasteCells: cells.filter(legTaste).length, ascendingNeuronsReached: cells.filter(ascending).length,
  };
  return builder;
}
