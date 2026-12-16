// Caenorhabditis elegans hermaphrodite: 302 neurons and 95 body-wall muscles.
// Wiring: Cook et al. 2019. Synaptic signs: Fenyves et al. 2020 (NT + receptor expression, then NT-only),
// except the touch receptors' chemical output inside the tap withdrawal circuit, which follows Wicks et al. 1996.
// Positions and neurite morphology: OpenWorm c302 / CElegansNeuroML.
import { readFileSync, readdirSync } from 'node:fs';
import * as XLSX from 'xlsx';
import { ConnectomeBuilder, NeuronClass, Side, Transmitter, frameTransform } from '../lib/connectome.mjs';

const MUSCLE = /^(d|v)BWM(L|R)(\d+)$/;
const MOTOR_INDEXED = /^(AS|DA|DB|DD|VA|VB|VC|VD)0?(\d+)$/;

// Cook names VA01 / dBWML1 become OpenWorm names VA1 / MDL01.
export function canonicalName(name) {
  const muscle = MUSCLE.exec(name);
  if (muscle) return `M${muscle[1].toUpperCase()}${muscle[2]}${muscle[3].padStart(2, '0')}`;
  const motor = MOTOR_INDEXED.exec(name);
  if (motor) return `${motor[1]}${Number(motor[2])}`;
  return name;
}

// The gentle-touch receptors excite their own command pathway through gap junctions and act on the opposing one
// through chemical synapses. Expression data alone predicts those chemical synapses as excitatory, which would
// make a touch at the head drive the animal forward. Laser ablations show the anterior touch response running
// through AVD and AVB (Chalfie et al. 1985), and the polarity search of Wicks, Roehrig & Rankin (1996) calls the
// chemical synapses of ALM, AVM and PLM inhibitory within this circuit. Only those synapses are overridden.
const TOUCH_RECEPTORS = /^(ALM[LR]|AVM|PLM[LR])$/;
const TAP_CIRCUIT_TARGETS = /^(AVA[LR]|AVB[LR]|AVD[LR]|PVC[LR]|DVA|PVD[LR])$/;

const TRANSMITTERS = {
  ACh: Transmitter.Acetylcholine, Glu: Transmitter.Glutamate, GABA: Transmitter.GABA, DA: Transmitter.Dopamine,
  '5-HT': Transmitter.Serotonin, '5HT': Transmitter.Serotonin, Ser: Transmitter.Serotonin, OA: Transmitter.Octopamine,
  Oct: Transmitter.Octopamine, TA: Transmitter.Tyramine, Tyr: Transmitter.Tyramine,
};

function sensoryClass(name) {
  return /^(A[DFQSW][A-Z]*|ALM|AVM|PLM|PVM|PVD|FLP|BAG|URX|URY|URB|URA|CEP|OLQ|OLL|IL1|IL2|PHA|PHB|PHC|PDE|ADE|SDQ|PQR|AQR|ASE|ASG|ASH|ASI|ASJ|ASK|AWA|AWB|AWC|AFD|ADL)/.test(name);
}

function classify(name) {
  if (/^M[DV][LR]\d\d$/.test(name)) return NeuronClass.Muscle;
  if (/^(AS|DA|DB|DD|VA|VB|VC|VD)\d+$/.test(name) || /^(RMD|RME|RMF|RMG|RMH|SMB|SMD|URA|IL1|RIM|SAB|SIA|SIB|HSN)/.test(name)) return NeuronClass.Motor;
  if (/^(ALM|AVM|PLM|PVM|PVD|FLP|BAG|URX|AQR|PQR|CEP|OLQ|OLL|IL2|PHA|PHB|PHC|PDE|ADE|SDQ|ASE|ASG|ASH|ASI|ASJ|ASK|AWA|AWB|AWC|AFD|ADL|URY|URB|DVA|PVR|ALN|PLN)/.test(name)) return NeuronClass.Sensory;
  return NeuronClass.Interneuron;
}

const UNPAIRED = new Set(['AVL', 'PVR', 'RIR', 'AQR', 'PQR', 'AVM', 'PVM', 'DVA', 'DVB', 'DVC', 'RIS', 'RIH', 'PVT', 'ALA', 'AVG', 'PDA', 'PDB', 'RID', 'M4', 'M5', 'I3', 'I4', 'I5', 'I6', 'MI']);

function typeOf(name) {
  const muscle = /^M([DV])[LR]\d\d$/.exec(name);
  if (muscle) return `BWM-${muscle[1]}`;
  if (UNPAIRED.has(name)) return name;
  const motor = /^(AS|DA|DB|DD|VA|VB|VC|VD)\d+$/.exec(name);
  if (motor) return motor[1];
  return name.replace(/(D|V)?(L|R)$/, '');
}

function side(name) {
  if (UNPAIRED.has(name)) return Side.None;
  if (/^M[DV]L/.test(name)) return Side.Left;
  if (/^M[DV]R/.test(name)) return Side.Right;
  if (/^(AS|DA|DB|DD|VA|VB|VC|VD)\d+$/.test(name)) return Side.None;
  if (/(D|V)?L$/.test(name) && name.length > 2) return Side.Left;
  if (/(D|V)?R$/.test(name) && name.length > 2) return Side.Right;
  return Side.None;
}

function sheetRows(path, sheet) {
  const book = XLSX.read(readFileSync(path));
  return XLSX.utils.sheet_to_json(book.Sheets[sheet], { header: 1 });
}

// What both sexes share: where the cells are, which transmitter each uses, and the predicted sign of each connection.
export function readShared(cache) {
  const nml = readFileSync(`${cache}/celegans/c302_A_Full.net.nml`, 'utf8');
  const cells = [...nml.matchAll(/<population id="([^"]+)"[\s\S]*?<location x="([^"]+)" y="([^"]+)" z="([^"]+)"/g)]
    .map(m => ({ name: m[1], p: [Number(m[2]), Number(m[3]), Number(m[4])] }));

  // OpenWorm frame: x left(+), y anterior(-) to posterior(+), z dorsal(+), micrometres.
  const ys = cells.map(c => c.p[1]);
  const headY = Math.min(...ys), tailY = Math.max(...ys);
  const toBody = frameTransform({
    scale: 0.001, origin: [0, (headY + tailY) / 2, 0],
    axes: { x: { from: 0, sign: -1 }, y: { from: 2, sign: 1 }, z: { from: 1, sign: -1 } },
  });

  const ntRows = sheetRows(`${cache}/celegans/fenyves/s003`, '1. NT expr');
  const dominantNt = new Map(ntRows.slice(1).filter(r => r[0]).map(r => [canonicalName(String(r[0]).trim()), String(r[1] ?? '').trim()]));

  // Predicted polarity per connection: NT+receptor first, NT-only second.
  const signs = new Map();
  const nrRows = sheetRows(`${cache}/celegans/fenyves/s003`, '5. Sign prediction');
  for (const r of nrRows.slice(2)) {
    if (!r[0] || !r[3]) continue;
    const polarity = String(r[16] ?? '').trim();
    if (polarity === '+' || polarity === '-') signs.set(`${canonicalName(String(r[0]).trim())}>${canonicalName(String(r[3]).trim())}`, polarity === '+' ? 1 : -1);
  }
  const ntOnly = sheetRows(`${cache}/celegans/fenyves/s004`, 'Connectome');
  for (const r of ntOnly.slice(1)) {
    const key = `${canonicalName(String(r[0]).trim())}>${canonicalName(String(r[2]).trim())}`;
    const polarity = String(r[5] ?? '').trim();
    if (!signs.has(key) && (polarity === '+' || polarity === '-')) signs.set(key, polarity === '+' ? 1 : -1);
  }

  const transmitterOf = name => classify(name) === NeuronClass.Muscle ? Transmitter.Unknown : TRANSMITTERS[dominantNt.get(name)] ?? Transmitter.Unknown;
  const frame = { axis: 'z', headZ: toBody([0, headY, 0]).z, tailZ: toBody([0, tailY, 0]).z };
  return { cells, toBody, signs, transmitterOf, frame };
}

// The sign a connection has in the simulation: predicted where a prediction exists, else from the transmitter; the touch
// receptors act on the opposing command pathway as inhibitors (see above).
export function signOf(pre, post, transmitter, signs) {
  const predicted = signs.get(`${pre}>${post}`);
  const sign = predicted ?? (transmitter === Transmitter.GABA ? -1 : 1);
  const opposing = TOUCH_RECEPTORS.test(pre) && TAP_CIRCUIT_TARGETS.test(post);
  return { sign: opposing ? -1 : sign, predicted: predicted !== undefined, turned: opposing && sign > 0 };
}

export function describe(name) {
  return { type: typeOf(name), cls: classify(name), side: side(name) };
}

export function buildCelegans(cache) {
  const { cells, toBody, signs, transmitterOf, frame } = readShared(cache);

  const builder = new ConnectomeBuilder({
    species: 'celegans',
    scientificName: 'Caenorhabditis elegans',
    stage: 'adult hermaphrodite',
    bodyLengthMm: 1.0,
    positionFrame: frame,
    credits: [
      'Cook SJ et al. (2019) Whole-animal connectomes of both Caenorhabditis elegans sexes. Nature 571:63-71',
      'Fenyves BG et al. (2020) Synaptic polarity and sign-balance prediction using gene expression data in the C. elegans chemical synapse neuronal connectome network. PLoS Comput Biol 16:e1007974',
      'Wicks SR, Roehrig CJ, Rankin CH (1996) A dynamic network simulation of the nematode tap withdrawal circuit: predictions concerning synaptic function using behavioral criteria. J Neurosci 16:4017-4031',
      'Chalfie M et al. (1985) The neural circuit for touch sensitivity in Caenorhabditis elegans. J Neurosci 5:956-964',
      'Gleeson P et al. (2018) c302: a multiscale framework for modelling the nervous system of C. elegans. Phil Trans R Soc B 373:20170379',
    ],
  });

  for (const cell of cells) {
    const body = toBody(cell.p);
    builder.addNeuron({ name: cell.name, ...describe(cell.name), nt: transmitterOf(cell.name), ...body });
  }

  let unsigned = 0;
  let touchCircuitEdges = 0, touchCircuitSynapses = 0;
  const edges = readFileSync(`${cache}/celegans/herm_full_edgelist.csv`, 'utf8').split(/\r?\n/).slice(1).filter(Boolean);
  for (const line of edges) {
    const [rawPre, rawPost, rawWeight, type] = line.split(',').map(s => s.trim());
    const pre = canonicalName(rawPre), post = canonicalName(rawPost);
    if (!builder.byName.has(pre) || !builder.byName.has(post)) continue;
    const weight = Number(rawWeight);
    const a = builder.indexOf(pre), b = builder.indexOf(post);
    if (type === 'electrical') { builder.addGap(a, b, weight); continue; }

    const { sign, predicted, turned } = signOf(pre, post, builder.neurons[a].nt, signs);
    if (!predicted) unsigned++;
    if (turned) { touchCircuitEdges++; touchCircuitSynapses += weight; }
    builder.addChemical(a, b, sign * weight);
  }

  builder.morphology = cells.map(cell => readMorphology(cache, cell.name, toBody));
  addGroups(builder);
  builder.meta.notes = { chemicalWithoutPredictedSign: unsigned, touchCircuitEdgesMadeInhibitory: touchCircuitEdges, touchCircuitSynapsesMadeInhibitory: touchCircuitSynapses };
  return builder;
}

export function readMorphology(cache, name, toBody) {
  let text;
  try { text = readFileSync(`${cache}/celegans/morphology/${name}.cell.nml`, 'utf8'); } catch { return []; }
  const segments = [...text.matchAll(/<segment id="(\d+)"[^>]*>([\s\S]*?)<\/segment>/g)].map(m => {
    const parent = /<parent segment="(\d+)"/.exec(m[2]);
    const distal = /<distal x="([^"]+)" y="([^"]+)" z="([^"]+)"/.exec(m[2]);
    const proximal = /<proximal x="([^"]+)" y="([^"]+)" z="([^"]+)"/.exec(m[2]);
    return { id: Number(m[1]), parent: parent ? Number(parent[1]) : -1,
      distal: distal.slice(1).map(Number), proximal: proximal ? proximal.slice(1).map(Number) : null };
  });
  const local = new Map();
  const points = [];
  for (const s of segments) {
    let parentPoint = s.parent >= 0 ? local.get(s.parent) ?? -1 : -1;
    if (s.parent < 0 && s.proximal) {
      points.push({ ...toBody(s.proximal), parent: -1 });
      parentPoint = points.length - 1;
    }
    points.push({ ...toBody(s.distal), parent: parentPoint });
    local.set(s.id, points.length - 1);
  }
  return points;
}

export function addGroups(b) {
  const pick = names => names.filter(n => b.byName.has(n)).map(n => b.indexOf(n));
  const all = b.neurons.map((n, i) => ({ ...n, i }));
  const byPrefix = re => all.filter(n => re.test(n.name)).map(n => n.i);

  b.addGroup('touch.anterior', pick(['ALML', 'ALMR', 'AVM']));
  b.addGroup('touch.posterior', pick(['PLML', 'PLMR', 'PVM']));
  b.addGroup('touch.harsh', pick(['PVDL', 'PVDR', 'FLPL', 'FLPR']));
  b.addGroup('touch.nose', pick(['ASHL', 'ASHR', 'FLPL', 'FLPR', 'OLQDL', 'OLQDR', 'OLQVL', 'OLQVR', 'IL1DL', 'IL1DR', 'IL1L', 'IL1R', 'IL1VL', 'IL1VR']));
  b.addGroup('salt.on', pick(['ASEL']));
  b.addGroup('salt.off', pick(['ASER']));
  b.addGroup('odor.awa', pick(['AWAL', 'AWAR']));
  b.addGroup('odor.awb', pick(['AWBL', 'AWBR']));
  b.addGroup('odor.awc', pick(['AWCL', 'AWCR']));
  b.addGroup('nociception', pick(['ASHL', 'ASHR', 'ADLL', 'ADLR']));
  b.addGroup('thermo.afd', pick(['AFDL', 'AFDR']));
  b.addGroup('oxygen', pick(['URXL', 'URXR', 'AQR', 'PQR']));
  b.addGroup('co2', pick(['BAGL', 'BAGR']));
  b.addGroup('light', pick(['ASJL', 'ASJR', 'ASKL', 'ASKR', 'ASHL', 'ASHR', 'AWBL', 'AWBR']));
  b.addGroup('food.mechano', pick(['CEPDL', 'CEPDR', 'CEPVL', 'CEPVR', 'ADEL', 'ADER', 'PDEL', 'PDER']));
  b.addGroup('pheromone', pick(['ASKL', 'ASKR', 'ADLL', 'ADLR', 'ASIL', 'ASIR']));
  b.addGroup('food.chemo', pick(['ASIL', 'ASIR', 'ADFL', 'ADFR', 'ASGL', 'ASGR']));
  b.addGroup('proprio.dorsal', byPrefix(/^DB\d$/));
  b.addGroup('proprio.ventral', byPrefix(/^VB\d+$/));
  b.addGroup('command.forward', pick(['AVBL', 'AVBR', 'PVCL', 'PVCR']));
  b.addGroup('command.reverse', pick(['AVAL', 'AVAR', 'AVDL', 'AVDR', 'AVEL', 'AVER']));
  b.addGroup('feeding.pharynx', pick(['MCL', 'MCR', 'M3L', 'M3R', 'M4', 'NSML', 'NSMR']));
  b.addGroup('muscle.dorsal', byPrefix(/^MD[LR]\d\d$/));
  b.addGroup('muscle.ventral', byPrefix(/^MV[LR]\d\d$/));
}
