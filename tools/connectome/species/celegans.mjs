// Caenorhabditis elegans hermaphrodite: 302 neurons and 95 body-wall muscles.
// Wiring: Cook et al. 2019. Synaptic signs: Fenyves et al. 2020 (NT + receptor expression, then NT-only),
// except the touch receptors' chemical output inside the tap withdrawal circuit, which follows Wicks et al. 1996,
// AWA, whose transmitter was found later (Wang C et al. 2024), glutamate onto AIA (Dobosiewicz et al. 2019) and the
// synapses of ASEL onto its first interneurons (Wang L et al. 2017), which were measured, and dopamine between
// dopaminergic cells, which meets their autoreceptor (Suo et al. 2003).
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

// Transmitters found after the table of Fenyves et al. was compiled: AWA carries the vesicular acetylcholine
// transporter (reporter allele of unc-17; Wang C et al. 2024). Its synapses take their sign by the rule of Fenyves et
// al. from the receptors of the cell they end on, which makes them inhibitory onto AIZ: AIZ carries only
// acetylcholine-gated chloride channels, the ones through which AIY inhibits it (Li et al. 2014).
const LATER_TRANSMITTERS = { AWAL: 'ACh', AWAR: 'ACh' };

// Glutamate hyperpolarises AIA, and the glutamatergic sensory neurons hold it down (Dobosiewicz, Liu & Bargmann
// 2019). AIA carries glutamate receptors of both polarities, which leaves the prediction undecided.
const GLUTAMATE_INHIBITS = /^AIA[LR]$/;

// The salt neuron that answers a rise, ASEL, excites AIY and AIA and inhibits AIB when it is lit (Wang L et al. 2017);
// onto AIB its glutamate opens chloride channels, while that of ASER, the one that answers a fall, excites it (Kuramochi
// & Doi 2019). Receptor expression cannot tell the two neurons apart: it predicts the opposite onto AIY and AIB, with
// which a worm turns back from every rise of salt.
const ASEL_ONTO = [[/^AI[AY][LR]$/, 1], [/^AIB[LR]$/, -1]];

// The eight dopaminergic cells (Sulston, Dew & Brenner 1975), which the table of Fenyves et al., made for glutamate,
// acetylcholine and GABA, leaves without a transmitter.
const DOPAMINERGIC = ['CEPDL', 'CEPDR', 'CEPVL', 'CEPVR', 'ADEL', 'ADER', 'PDEL', 'PDER'];

// Every dopaminergic cell carries the D2-like receptor DOP-2, which inhibits (Suo, Sasagawa & Ishiura 2003): dopamine
// from one of them holds another down. No fast receptor for dopamine is known, so the default would make these cells
// excite each other, and a pair with little other input then keeps itself active for good.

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
  for (const [name, nt] of Object.entries(LATER_TRANSMITTERS)) dominantNt.set(name, nt);
  for (const name of DOPAMINERGIC) if (!dominantNt.get(name)) dominantNt.set(name, 'DA');

  // Ionotropic receptor genes of each cell by transmitter and polarity, as Fenyves et al. grouped them.
  const receptorRows = sheetRows(`${cache}/celegans/fenyves/s003`, '4. Receptor type expression ');
  const receptors = new Map(receptorRows.slice(2).filter(r => r[0]).map(r => [canonicalName(String(r[0]).trim()), { Glu: [r[1], r[2]], ACh: [r[3], r[4]], GABA: [r[5], r[6]] }]));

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

  // A cell whose transmitter was found later has no row in their prediction: the same rule is applied here, a sign
  // where the target carries receptors of one polarity only for that transmitter.
  const predict = (pre, post) => {
    const known = signs.get(`${pre}>${post}`);
    if (known !== undefined || !LATER_TRANSMITTERS[pre]) return known;
    const [positive, negative] = receptors.get(post)?.[LATER_TRANSMITTERS[pre]] ?? [0, 0];
    return positive > 0 && !negative ? 1 : negative > 0 && !positive ? -1 : undefined;
  };

  const transmitterOf = name => classify(name) === NeuronClass.Muscle ? Transmitter.Unknown : TRANSMITTERS[dominantNt.get(name)] ?? Transmitter.Unknown;
  const frame = { axis: 'z', headZ: toBody([0, headY, 0]).z, tailZ: toBody([0, tailY, 0]).z };
  return { cells, toBody, signs: { predict }, transmitterOf, frame };
}

// The sign a connection has in the simulation: predicted where a prediction exists, else from the transmitter; the touch
// receptors act on the opposing command pathway as inhibitors, ASEL acts on its interneurons as measured, other glutamate
// inhibits AIA, and dopamine inhibits the cells that release it (see above).
export function signOf(pre, post, transmitter, signs, target) {
  const predicted = signs.predict(pre, post);
  const sign = predicted ?? (transmitter === Transmitter.GABA ? -1 : 1);
  const lit = pre === 'ASEL' ? ASEL_ONTO.find(([cell]) => cell.test(post))?.[1] : undefined;
  if (lit) return { sign: lit, predicted: true, turned: false, measured: false, autoreceptor: false, salt: lit !== sign };
  const opposing = TOUCH_RECEPTORS.test(pre) && TAP_CIRCUIT_TARGETS.test(post);
  const measured = transmitter === Transmitter.Glutamate && GLUTAMATE_INHIBITS.test(post);
  const autoreceptor = transmitter === Transmitter.Dopamine && target === Transmitter.Dopamine;
  return {
    sign: opposing || measured || autoreceptor ? -1 : sign, predicted: predicted !== undefined || measured || autoreceptor,
    turned: opposing && sign > 0, measured: measured && sign > 0, autoreceptor, salt: false,
  };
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
      'Wang C et al. (2024) A neurotransmitter atlas of C. elegans males and hermaphrodites. eLife 13:RP95402',
      'Dobosiewicz M, Liu Q, Bargmann CI (2019) Reliability of an interneuron response depends on an integrated sensory state. eLife 8:e50566',
      'Wang L et al. (2017) A gustatory neural circuit of Caenorhabditis elegans generates memory-dependent behaviors in Na+ chemotaxis. J Neurosci 37:2097-2111',
      'Kuramochi M, Doi M (2019) An excitatory/inhibitory switch from asymmetric sensory neurons defines postsynaptic tuning for a rapid response to NaCl in Caenorhabditis elegans. Front Mol Neurosci 11:484',
      'Li Z, Liu J, Zheng M, Xu XZS (2014) Encoding of both analog- and digital-like behavioral outputs by one C. elegans interneuron. Cell 159:751-765',
      'Sulston J, Dew M, Brenner S (1975) Dopaminergic neurons in the nematode Caenorhabditis elegans. J Comp Neurol 163:215-226',
      'Suo S, Sasagawa N, Ishiura S (2003) Cloning and characterization of a Caenorhabditis elegans D2-like dopamine receptor. J Neurochem 86:869-878',
      'Gleeson P et al. (2018) c302: a multiscale framework for modelling the nervous system of C. elegans. Phil Trans R Soc B 373:20170379',
    ],
  });

  for (const cell of cells) {
    const body = toBody(cell.p);
    builder.addNeuron({ name: cell.name, ...describe(cell.name), nt: transmitterOf(cell.name), ...body });
  }

  let unsigned = 0;
  let touchCircuitEdges = 0, touchCircuitSynapses = 0;
  let glutamateOntoAiaEdges = 0, glutamateOntoAiaSynapses = 0;
  let autoreceptorEdges = 0, autoreceptorSynapses = 0;
  let saltEdges = 0, saltSynapses = 0;
  const edges = readFileSync(`${cache}/celegans/herm_full_edgelist.csv`, 'utf8').split(/\r?\n/).slice(1).filter(Boolean);
  for (const line of edges) {
    const [rawPre, rawPost, rawWeight, type] = line.split(',').map(s => s.trim());
    const pre = canonicalName(rawPre), post = canonicalName(rawPost);
    if (!builder.byName.has(pre) || !builder.byName.has(post)) continue;
    const weight = Number(rawWeight);
    const a = builder.indexOf(pre), b = builder.indexOf(post);
    if (type === 'electrical') { builder.addGap(a, b, weight); continue; }

    const { sign, predicted, turned, measured, autoreceptor, salt } = signOf(pre, post, builder.neurons[a].nt, signs, builder.neurons[b].nt);
    if (!predicted) unsigned++;
    if (turned) { touchCircuitEdges++; touchCircuitSynapses += weight; }
    if (measured) { glutamateOntoAiaEdges++; glutamateOntoAiaSynapses += weight; }
    if (autoreceptor) { autoreceptorEdges++; autoreceptorSynapses += weight; }
    if (salt) { saltEdges++; saltSynapses += weight; }
    builder.addChemical(a, b, sign * weight);
  }

  builder.morphology = cells.map(cell => readMorphology(cache, cell.name, toBody));
  addGroups(builder);
  builder.meta.notes = {
    chemicalWithoutPredictedSign: unsigned, touchCircuitEdgesMadeInhibitory: touchCircuitEdges, touchCircuitSynapsesMadeInhibitory: touchCircuitSynapses,
    glutamateOntoAiaEdgesMadeInhibitory: glutamateOntoAiaEdges, glutamateOntoAiaSynapsesMadeInhibitory: glutamateOntoAiaSynapses,
    dopamineAutoreceptorEdges: autoreceptorEdges, dopamineAutoreceptorSynapses: autoreceptorSynapses,
    aselEdgesTurnedAsMeasured: saltEdges, aselSynapsesTurnedAsMeasured: saltSynapses,
  };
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
