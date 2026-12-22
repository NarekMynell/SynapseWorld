// Caenorhabditis elegans male: the cells he shares with the hermaphrodite, his 93 own neurons, the body-wall muscles and
// the muscles of his tail. Wiring: Cook et al. 2019, adjacency matrices of the adult male (SI 5, corrected July 2020).
// Signs of shared connections as in the hermaphrodite; his own neurons inhibit where they use GABA (Gendrel et al. 2016)
// and excite otherwise. His own neurons have no published coordinates: each stands where its ganglion is, and is marked
// as schematic.
import { readFileSync } from 'node:fs';
import * as XLSX from 'xlsx';
import { ConnectomeBuilder, NeuronClass, Side, Transmitter } from '../lib/connectome.mjs';
import { addGroups, canonicalName, describe, readMorphology, readShared, signOf } from './celegans.mjs';

const RAY = /^R([1-9])([AB])([LR])$/;
const OWN = /^(CEM[DV][LR]|MCM[LR]|R[1-9][AB][LR]|PHD[LR]|HO[AB]|PC[ABC][LR]|SP[CDV][LR]|PV[VXYZ]|DV[EF]|DX[1-4]|EF[1-4]|PDC|PGA|C[AP]0\d)$/;
// Muscles of the tail: diagonal, anal and oblique ones that press the tail on the mate, those of the spicules, and the gonad.
const TAIL_MUSCLE = /^(dgl|ail|aob|pob|pol|cdl|dsp|vsp|dsr|vsr|ad|sph|gec|ger)[LR]\d?$|^mu_(anal|sph)$/;
const GABA = /^(CP09|EF[1-4]|R2A[LR]|R6A[LR]|R9B[LR])$/;
const DOPAMINE = /^R[579]A[LR]$/;
const GLUTAMATE = /^(HOA|PCA[LR]|PVV|R5B[LR]|PHD[LR])$/;

function matrix(book, sheet) {
  const rows = XLSX.utils.sheet_to_json(book.Sheets[sheet], { header: 1, defval: null });
  const posts = rows[2];
  const edges = [];
  for (const row of rows.slice(3)) {
    const pre = row?.[2];
    if (!pre) continue;
    for (let c = 3; c < row.length; c++) if (posts[c] && typeof row[c] === 'number' && row[c] > 0) edges.push([String(pre).trim(), String(posts[c]).trim(), row[c]]);
  }
  return edges;
}

function ownTransmitter(name) {
  if (GABA.test(name)) return Transmitter.GABA;
  if (DOPAMINE.test(name)) return Transmitter.Dopamine;
  if (GLUTAMATE.test(name)) return Transmitter.Glutamate;
  return Transmitter.Acetylcholine;
}

function ownClass(name) {
  if (name === 'gonad' || TAIL_MUSCLE.test(name)) return NeuronClass.Muscle;
  if (/^(CEM|R[1-9][AB]|PHD|HO|PC[ABC]|SPD|SPV)/.test(name)) return NeuronClass.Sensory;
  if (/^(CA|CP|SPC)/.test(name)) return NeuronClass.Motor;
  return NeuronClass.Interneuron;
}

// s runs from the nose (0) to the tail (1); across is in millimetres, ventral down.
function ownPlace(name) {
  const side = /L\d?$/.test(name) ? -1 : /R\d?$/.test(name) ? 1 : 0;
  const ray = RAY.exec(name);
  if (ray) return { s: 0.885 + Number(ray[1]) * 0.011, x: side * 0.03, y: ray[2] === 'A' ? 0.004 : -0.012 };
  if (/^CEMD/.test(name)) return { s: 0.085, x: side * 0.02, y: 0.02 };
  if (/^CEMV/.test(name)) return { s: 0.085, x: side * 0.02, y: -0.02 };
  if (/^MCM/.test(name)) return { s: 0.11, x: side * 0.025, y: 0.005 };
  const cord = /^C([AP])0(\d)$/.exec(name);
  if (cord) return { s: 0.28 + Number(cord[2]) * 0.066 + (cord[1] === 'P' ? 0.012 : 0), x: 0, y: -0.03 };
  if (/^HO/.test(name)) return { s: 0.905, x: 0, y: -0.028 + (name === 'HOB' ? 0.008 : 0) };
  if (/^PC/.test(name)) return { s: 0.925 + 'ABC'.indexOf(name[2]) * 0.008, x: side * 0.012, y: -0.02 };
  if (/^SP/.test(name)) return { s: 0.915 + 'CDV'.indexOf(name[2]) * 0.01, x: side * 0.014, y: 0.004 };
  if (/^(dsp|vsp|dsr|vsr)/.test(name)) return { s: 0.90, x: side * 0.012, y: name[0] === 'd' ? 0.006 : -0.004 };
  if (/^dgl/.test(name)) return { s: 0.80 + Number(name.at(-1)) * 0.015, x: side * 0.028, y: -0.008 };
  if (name === 'gonad') return { s: 0.72, x: 0, y: -0.008 };
  const order = ['PVV', 'PVX', 'PVY', 'PVZ', 'PDC', 'PGA', 'DVE', 'DVF', 'DX1', 'DX2', 'DX3', 'DX4', 'EF1', 'EF2', 'EF3', 'EF4'].indexOf(name);
  if (order >= 0) return { s: 0.885 + (order % 8) * 0.007, x: (order % 3 - 1) * 0.008, y: order < 6 ? -0.024 : 0.018 };
  return { s: 0.93, x: side * 0.02, y: -0.01 };
}

export function buildCelegansMale(cache) {
  const { cells, toBody, signs, transmitterOf, frame } = readShared(cache);
  const book = XLSX.read(readFileSync(`${cache}/celegans/SI5_adjacency_2020.xlsx`));
  const chemical = matrix(book, 'male chemical');
  const electrical = matrix(book, 'male gap jn symmetric');

  const builder = new ConnectomeBuilder({
    species: 'celegans-male',
    scientificName: 'Caenorhabditis elegans',
    stage: 'adult male',
    bodyLengthMm: 0.85,
    positionFrame: frame,
    credits: [
      'Cook SJ et al. (2019) Whole-animal connectomes of both Caenorhabditis elegans sexes. Nature 571:63-71',
      'Fenyves BG et al. (2020) Synaptic polarity and sign-balance prediction using gene expression data in the C. elegans chemical synapse neuronal connectome network. PLoS Comput Biol 16:e1007974',
      'Gendrel M, Atlas EG, Hobert O (2016) A cellular and regulatory map of the GABAergic nervous system of C. elegans. eLife 5:e17686',
      'Serrano-Saiz E et al. (2017) A neurotransmitter atlas of the Caenorhabditis elegans male nervous system reveals sexually dimorphic neurotransmitter usage. Genetics 206:1251-1269',
      'Wang C et al. (2024) A neurotransmitter atlas of C. elegans males and hermaphrodites. eLife 13:RP95402',
      'Dobosiewicz M, Liu Q, Bargmann CI (2019) Reliability of an interneuron response depends on an integrated sensory state. eLife 8:e50566',
      'Wang L et al. (2017) A gustatory neural circuit of Caenorhabditis elegans generates memory-dependent behaviors in Na+ chemotaxis. J Neurosci 37:2097-2111',
      'Kuramochi M, Doi M (2019) An excitatory/inhibitory switch from asymmetric sensory neurons defines postsynaptic tuning for a rapid response to NaCl in Caenorhabditis elegans. Front Mol Neurosci 11:484',
      'Suo S, Sasagawa N, Ishiura S (2003) Cloning and characterization of a Caenorhabditis elegans D2-like dopamine receptor. J Neurochem 86:869-878',
    ],
  });

  const named = new Set([...chemical, ...electrical].flatMap(([a, b]) => [canonicalName(a), canonicalName(b)]));
  const shared = cells.filter(c => named.has(c.name));
  for (const cell of shared) builder.addNeuron({ name: cell.name, ...describe(cell.name), nt: transmitterOf(cell.name), ...toBody(cell.p) });
  let schematic = 0;
  for (const name of [...named].filter(n => !builder.byName.has(n) && (OWN.test(n) || TAIL_MUSCLE.test(n) || n === 'gonad')).sort()) {
    const { s, x, y } = ownPlace(name);
    const cls = ownClass(name);
    builder.addNeuron({
      name, type: name.replace(/[LR]\d?$/, '').replace(/0\d$/, ''), cls, side: /L\d?$/.test(name) ? Side.Left : /R\d?$/.test(name) ? Side.Right : Side.None,
      nt: cls === NeuronClass.Muscle ? Transmitter.Unknown : ownTransmitter(name), x, y, z: frame.headZ + (frame.tailZ - frame.headZ) * s,
    });
    schematic++;
  }

  let unsigned = 0;
  for (const [rawPre, rawPost, weight] of chemical) {
    const pre = canonicalName(rawPre), post = canonicalName(rawPost);
    if (!builder.byName.has(pre) || !builder.byName.has(post)) continue;
    const a = builder.indexOf(pre);
    const b = builder.indexOf(post);
    const { sign, predicted } = signOf(pre, post, builder.neurons[a].nt, signs, builder.neurons[b].nt);
    if (!predicted) unsigned++;
    builder.addChemical(a, b, sign * weight);
  }
  for (const [rawPre, rawPost, weight] of electrical) {
    const pre = canonicalName(rawPre), post = canonicalName(rawPost);
    if (builder.byName.has(pre) && builder.byName.has(post)) builder.addGap(builder.indexOf(pre), builder.indexOf(post), weight);
  }

  builder.morphology = builder.neurons.map(n => (OWN.test(n.name) ? [] : readMorphology(cache, n.name, toBody)));
  addGroups(builder);
  const where = re => builder.neurons.map((n, i) => (re.test(n.name) ? i : -1)).filter(i => i >= 0);
  builder.addGroup('mate.scent', where(/^CEM/));
  builder.addGroup('mate.rays', where(RAY));
  builder.addGroup('mate.hook', where(/^HO[AB]$/));
  builder.addGroup('mate.postcloacal', where(/^PC[ABC][LR]$/));
  builder.addGroup('mate.spicule', where(/^SP[DV][LR]$/));
  builder.addGroup('mate.backing', where(/^PV[XY]$/));
  builder.addGroup('mate.protractor', where(/^(dsp|vsp)[LR]$/));
  builder.addGroup('mate.spiculemotor', where(/^SPC[LR]$/));
  builder.addGroup('mate.gonad', where(/^gonad$/));
  builder.addGroup('mate.press', where(/^(dgl[LR]\d|MV[LR](1[6-9]|2\d))$/));
  builder.addGroup('mate.lift', where(/^MD[LR](1[6-9]|2\d)$/));
  builder.meta.notes = { cellsPlacedByGanglion: schematic, chemicalWithoutPredictedSign: unsigned };
  return builder;
}
