// Ciona intestinalis swimming larva: CNS and peripheral neurons reconstructed by Ryan, Lu & Meinertzhagen 2016.
// Transmitter identities per cell type follow Kourakis et al. 2019, Bostwick et al. 2020 and Nishino et al. 2010;
// types without a published identity keep Transmitter.Unknown and are treated as excitatory by the simulator.
import { readFileSync } from 'node:fs';
import * as XLSX from 'xlsx';
import { ConnectomeBuilder, NeuronClass, Side, Transmitter } from '../lib/connectome.mjs';

const T = Transmitter;
const PR3_IDS = new Set(['lens6', 'lens7', '84', '101', '110', '113', '114']);

// Schematic soma placement along the larval body (mm, +Z anterior), from the regions named by Ryan et al. 2016.
const REGION_Z = [
  [/anterior BV|lens|ocellus|coronet/i, 0.215], [/mid BV/i, 0.19], [/posterior BV|PBV/i, 0.165], [/neck/i, 0.135],
  [/MG|motor ganglion/i, 0.10], [/CNC|tail/i, -0.05],
];

function sheet(path) {
  const book = XLSX.read(readFileSync(path));
  return XLSX.utils.sheet_to_json(book.Sheets[book.SheetNames[0]], { header: 1 });
}

function describe(name, summaryType) {
  const n = String(name);
  if (/^pr\d+$/.test(n)) return { type: 'PR-I', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/^pr[a-g]$/.test(n)) return { type: 'PR-II', cls: NeuronClass.Sensory, nt: T.GABA };
  if (PR3_IDS.has(n)) return { type: 'PR-III', cls: NeuronClass.Sensory, nt: T.Unknown };
  if (/^coronet/.test(n)) return { type: 'Coronet', cls: NeuronClass.Sensory, nt: T.Dopamine };
  if (/^Ant\d$/.test(n)) return { type: 'Antenna', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/^pns\d+$/.test(n)) return { type: 'Papilla', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/^ATEN\d$/.test(n)) return { type: 'aATEN', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/^pn[abcf]$/.test(n)) return { type: 'pATEN', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/^pn[huxz]$/.test(n)) return { type: 'DCEN', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/^BTN/.test(n)) return { type: 'BTN', cls: NeuronClass.Sensory, nt: T.Unknown };
  if (/^MGIN/.test(n)) return { type: 'MGIN', cls: NeuronClass.Interneuron, nt: T.Acetylcholine };
  if (/^ACIN/.test(n)) return { type: 'ACIN', cls: NeuronClass.Interneuron, nt: T.Glycine };
  if (/^MN\d/.test(n)) return { type: 'MN', cls: NeuronClass.Motor, nt: T.Acetylcholine };
  if (/^ddN/.test(n)) return { type: 'ddN', cls: NeuronClass.Interneuron, nt: T.Unknown };
  if (/^AMG/.test(n)) return { type: 'AMG', cls: NeuronClass.Interneuron, nt: T.Unknown };
  if (/^Em\d/.test(n)) return { type: 'Eminens', cls: NeuronClass.Interneuron, nt: T.Unknown };
  if (/^PMG/.test(n)) return { type: 'PMGN', cls: NeuronClass.Interneuron, nt: T.Unknown };
  const t = String(summaryType ?? '').trim();
  if (t === 'prRN') return { type: 'prRN', cls: NeuronClass.Interneuron, nt: T.GABA };
  if (t === 'pr-AMG RN') return { type: 'pr-AMG RN', cls: NeuronClass.Interneuron, nt: T.Acetylcholine };
  if (t === 'AntRN') return { type: 'AntRN', cls: NeuronClass.Interneuron, nt: T.Unknown };
  if (t === 'Coronet') return { type: 'Coronet', cls: NeuronClass.Sensory, nt: T.Dopamine };
  if (t === 'Antenna') return { type: 'Antenna', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/PR \(I\)/.test(t)) return { type: 'PR-I', cls: NeuronClass.Sensory, nt: T.Glutamate };
  if (/PR \(II\)/.test(t)) return { type: 'PR-II', cls: NeuronClass.Sensory, nt: T.GABA };
  if (/PR \(III\)/.test(t)) return { type: 'PR-III', cls: NeuronClass.Sensory, nt: T.Unknown };
  if (/Midtail/i.test(t)) return { type: 'Midtail', cls: NeuronClass.Interneuron, nt: T.Unknown };
  if (t && t !== 'undefined') return { type: t.replace(/\s+/g, ' '), cls: NeuronClass.Interneuron, nt: T.Unknown };
  return { type: /^(vacIN|trIN|aaIN|ukn)/.exec(n)?.[1] ?? 'Unclassified', cls: NeuronClass.Interneuron, nt: T.Unknown };
}

function regionZ(region, type) {
  for (const [pattern, z] of REGION_Z) if (pattern.test(region)) return z;
  if (/MN|MGIN|ACIN|ddN|AMG/.test(type)) return 0.10;
  if (/Papilla|aATEN/.test(type)) return 0.33;
  if (/pATEN|DCEN|BTN|Midtail|PMGN/.test(type)) return -0.2;
  return 0.18;
}

export function buildCiona(cache) {
  const matrix = sheet(`${cache}/ciona/connectome_matrix.xlsx`);
  const header = matrix[0].slice(1).map(String);
  const rowNames = matrix.slice(1).map(r => String(r[0]));
  const summary = sheet(`${cache}/ciona/neuron_summary.xlsx`).slice(2).filter(r => r[0] !== undefined && r[0] !== null);
  const info = new Map(summary.map(r => [String(r[0]).trim(), { type: r[1], side: r[3], region: String(r[4] ?? ''), x: Number(r[6]), y: Number(r[7]) }]));

  const builder = new ConnectomeBuilder({
    species: 'ciona',
    scientificName: 'Ciona intestinalis',
    stage: 'swimming tadpole larva',
    bodyLengthMm: 1.1,
    positionsSchematic: true,
    weightUnit: 'synaptic contact sections (60 nm)',
    credits: [
      'Ryan K, Lu Z, Meinertzhagen IA (2016) The CNS connectome of a tadpole larva of Ciona intestinalis (L.) highlights sidedness in the brain of a chordate sibling. eLife 5:e16962',
      'Kourakis MJ et al. (2019) Parallel visual circuitry in a basal chordate. eLife 8:e44753',
      'Bostwick M et al. (2020) Antagonistic inhibitory circuits integrate visual and gravitactic behaviors. Curr Biol 30:600-609',
      'Nishino A et al. (2010) A glycine receptor is involved in the organization of swimming movements in an invertebrate chordate. BMC Neurosci 11:6',
    ],
  });

  const names = [...new Set([...rowNames, ...header])];
  const xs = summary.map(r => Number(r[6])).filter(Number.isFinite), ys = summary.map(r => Number(r[7])).filter(Number.isFinite);
  const cx = (Math.min(...xs) + Math.max(...xs)) / 2, cy = (Math.min(...ys) + Math.max(...ys)) / 2;
  let ordinal = 0;
  for (const name of names) {
    const i = info.get(name);
    const d = describe(name, i?.type);
    const sideText = String(i?.side ?? (/[^a-z]L$|L\)$/.test(name) ? 'L' : /[^a-z]R$/.test(name) ? 'R' : ''));
    const side = /^L/.test(sideText) ? Side.Left : /^R/.test(sideText) ? Side.Right : Side.None;
    const z = regionZ(i?.region ?? '', d.type);
    const lateral = side === Side.Left ? -0.012 : side === Side.Right ? 0.012 : 0;
    const jitter = (k, scale) => ((Math.sin((ordinal + 1) * 12.9898 * k) * 43758.5453) % 1) * scale;
    const x = Number.isFinite(i?.x) ? (i.x - cx) * 0.0008 + lateral : lateral + jitter(1, 0.008);
    const y = Number.isFinite(i?.y) ? (i.y - cy) * -0.0008 + 0.02 : 0.02 + jitter(2, 0.008);
    builder.addNeuron({ name, type: d.type, cls: d.cls, side, nt: d.nt, x, y, z: z + jitter(3, 0.01) });
    ordinal++;
  }

  let synapses = 0;
  for (let r = 1; r < matrix.length; r++) {
    const pre = builder.indexOf(String(matrix[r][0]));
    for (let c = 1; c < matrix[r].length; c++) {
      // Ryan et al. report synaptic contact depth in micrometres of 60 nm sections; store whole section counts.
      const count = Math.round(Number(matrix[r][c]) / 0.06);
      if (!count) continue;
      const post = builder.indexOf(header[c - 1]);
      const nt = builder.neurons[pre].nt;
      const sign = nt === T.GABA || nt === T.Glycine ? -1 : 1;
      builder.addChemical(pre, post, sign * count);
      synapses += count;
    }
  }
  builder.meta.notes = { synapses };

  const of = type => builder.neurons.map((n, i) => (builder.typeNames[n.typeIndex] === type ? i : -1)).filter(i => i >= 0);
  const named = re => builder.neurons.map((n, i) => (re.test(n.name) ? i : -1)).filter(i => i >= 0);
  builder.addGroup('photo.PR-I', of('PR-I'));
  builder.addGroup('photo.PR-II', of('PR-II'));
  builder.addGroup('photo.PR-III', of('PR-III'));
  builder.addGroup('gravity.antenna', of('Antenna'));
  builder.addGroup('coronet', of('Coronet'));
  builder.addGroup('touch.papilla', of('Papilla'));
  builder.addGroup('touch.anterior', of('aATEN'));
  builder.addGroup('touch.tail', [...of('pATEN'), ...of('DCEN')]);
  builder.addGroup('motor.left', named(/^MN\dL$/));
  builder.addGroup('motor.right', named(/^MN\dR$/));
  builder.addGroup('cpg.ACIN', of('ACIN'));
  builder.addGroup('cpg.MGIN', of('MGIN'));
  return builder;
}
