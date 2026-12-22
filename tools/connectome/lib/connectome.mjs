// Builds the simulator's connectome container (.cnx). Layout, little endian:
//   'SWCX' u16 version u16 flags(bit0 morphology, bit1 external ids)
//   string metaJson
//   varint N; varint typeCount, typeCount x string
//   N x { string name, varint typeIndex+1, u8 class, u8 side, u8 transmitter, f32 x, f32 y, f32 z }   (mm, body frame)
//   chemical: varint edgeCount; per neuron { varint degree; degree x { varint postDelta, zigzag weight } }
//   gap:      varint entryCount; per neuron { varint degree; degree x { varint otherDelta, varint count } }
//   groups:   varint groupCount; per group { string name, varint count, count x varint indexDelta }
//   [ids]     N x u64
//   [morph]   varint pointCount; per neuron { varint count; count x { f32 x, f32 y, f32 z, varint parent+1 } }
// A container longer than PIECE is cut between two rows of its chemical connections; metaJson says into how many pieces.
// Body frame shared by every species: +Z anterior, +Y dorsal, +X right, millimetres.

export const NeuronClass = Object.freeze({
  Unknown: 0, Sensory: 1, Interneuron: 2, Motor: 3, Muscle: 4, Effector: 5, Descending: 6,
  Ascending: 7, VisualProjection: 8, Optic: 9, Endocrine: 10, VisualCentrifugal: 11,
});
export const Side = Object.freeze({ None: 0, Left: 1, Right: 2 });
export const Transmitter = Object.freeze({
  Unknown: 0, Acetylcholine: 1, Glutamate: 2, GABA: 3, Glycine: 4, Dopamine: 5, Serotonin: 6,
  Octopamine: 7, Tyramine: 8, Histamine: 9, Peptide: 10, Other: 11,
});

const FORMAT_VERSION = 1;

// A browser keeps no file that would fill much of its cache: in one piece the fly's 46 MB came anew with every visit.
const PIECE = 5_000_000;

class BinaryWriter {
  constructor(initialSize = 1 << 20) {
    this.buffer = Buffer.alloc(initialSize);
    this.position = 0;
  }

  ensure(count) {
    if (this.position + count <= this.buffer.length) return;
    let size = this.buffer.length * 2;
    while (size < this.position + count) size *= 2;
    const grown = Buffer.alloc(size);
    this.buffer.copy(grown, 0, 0, this.position);
    this.buffer = grown;
  }

  u8(value) { this.ensure(1); this.buffer[this.position++] = value; }
  u16(value) { this.ensure(2); this.buffer.writeUInt16LE(value, this.position); this.position += 2; }
  f32(value) { this.ensure(4); this.buffer.writeFloatLE(value, this.position); this.position += 4; }
  u64(value) { this.ensure(8); this.buffer.writeBigUInt64LE(BigInt(value), this.position); this.position += 8; }

  varint(value) {
    if (!Number.isInteger(value) || value < 0) throw new Error(`varint out of range: ${value}`);
    this.ensure(10);
    while (value >= 0x80) {
      this.buffer[this.position++] = (value % 0x80) | 0x80;
      value = Math.floor(value / 0x80);
    }
    this.buffer[this.position++] = value;
  }

  zigzag(value) { this.varint(value >= 0 ? value * 2 : -value * 2 - 1); }

  string(text) {
    const bytes = Buffer.from(text ?? '', 'utf8');
    this.varint(bytes.length);
    this.ensure(bytes.length);
    bytes.copy(this.buffer, this.position);
    this.position += bytes.length;
  }

  result() { return this.buffer.subarray(0, this.position); }
}

// Sorts edges into compressed rows; duplicate (row, col) pairs are summed.
export function toCsr(count, rows, cols, values) {
  const rowStart = new Uint32Array(count + 1);
  for (let i = 0; i < rows.length; i++) rowStart[rows[i] + 1]++;
  for (let i = 0; i < count; i++) rowStart[i + 1] += rowStart[i];

  const fill = rowStart.slice(0, count);
  const sortedCols = new Uint32Array(rows.length);
  const sortedValues = new Int32Array(rows.length);
  for (let i = 0; i < rows.length; i++) {
    const slot = fill[rows[i]]++;
    sortedCols[slot] = cols[i];
    sortedValues[slot] = values[i];
  }

  const outCols = [];
  const outValues = [];
  const outStart = new Uint32Array(count + 1);
  const order = [];
  for (let r = 0; r < count; r++) {
    order.length = 0;
    for (let k = rowStart[r]; k < rowStart[r + 1]; k++) order.push(k);
    order.sort((a, b) => sortedCols[a] - sortedCols[b]);
    let lastCol = -1;
    for (const k of order) {
      if (sortedCols[k] === lastCol) {
        outValues[outValues.length - 1] += sortedValues[k];
        continue;
      }
      lastCol = sortedCols[k];
      outCols.push(sortedCols[k]);
      outValues.push(sortedValues[k]);
    }
    outStart[r + 1] = outCols.length;
  }
  return { rowStart: outStart, cols: Uint32Array.from(outCols), values: Int32Array.from(outValues) };
}

export class ConnectomeBuilder {
  constructor(meta) {
    this.meta = meta;
    this.neurons = [];
    this.typeIndex = new Map();
    this.typeNames = [];
    this.byName = new Map();
    this.chemical = { rows: [], cols: [], values: [] };
    this.gap = { rows: [], cols: [], values: [] };
    this.groups = new Map();
    this.externalIds = null;
    this.morphology = null;
  }

  get count() { return this.neurons.length; }

  addNeuron({ name = '', type = '', cls = NeuronClass.Unknown, side = Side.None, nt = Transmitter.Unknown, x = 0, y = 0, z = 0 }) {
    let typeIndex = -1;
    if (type) {
      typeIndex = this.typeIndex.get(type);
      if (typeIndex === undefined) {
        typeIndex = this.typeNames.length;
        this.typeIndex.set(type, typeIndex);
        this.typeNames.push(type);
      }
    }
    const index = this.neurons.length;
    this.neurons.push({ name, typeIndex, cls, side, nt, x, y, z });
    if (name) this.byName.set(name, index);
    return index;
  }

  indexOf(name) {
    const index = this.byName.get(name);
    if (index === undefined) throw new Error(`${this.meta.species}: unknown neuron ${name}`);
    return index;
  }

  addChemical(pre, post, weight) {
    if (weight === 0 || pre === post && this.meta.dropAutapses) return;
    this.chemical.rows.push(pre); this.chemical.cols.push(post); this.chemical.values.push(weight);
  }

  // Gap junctions are stored symmetrically; a pair reported in both directions keeps its larger count.
  addGap(a, b, count) {
    if (a === b || count <= 0) return;
    this.gap.rows.push(a, b); this.gap.cols.push(b, a); this.gap.values.push(count, count);
  }

  addGroup(name, indices) {
    const unique = [...new Set(indices)].sort((a, b) => a - b);
    if (unique.length === 0) throw new Error(`${this.meta.species}: group ${name} is empty`);
    this.groups.set(name, unique);
  }

  setChemicalArrays(rows, cols, values) { this.chemical = { rows, cols, values, typed: true }; }

  serialize() {
    const n = this.count;
    const chemical = toCsr(n, this.chemical.rows, this.chemical.cols, this.chemical.values);
    const gapRaw = toCsr(n, this.gap.rows, this.gap.cols, this.gap.values);
    const gap = this.maxMergeGap(gapRaw);

    const cells = this.serializeCells();
    const rows = new BinaryWriter(this.chemical.typed ? 64 << 20 : 1 << 20);
    const ends = writeRows(rows, n, chemical, true);
    const rest = this.serializeRest(gap);

    const meta = { ...this.meta, neuronCount: n, chemicalEdges: chemical.cols.length, gapEntries: gap.cols.length,
      groups: [...this.groups.keys()] };
    const cuts = cutRows(ends, JSON.stringify(meta).length + 32 + cells.length, rest.length);
    if (cuts.length) meta.pieces = cuts.length + 1;

    const head = new BinaryWriter();
    head.u8(0x53); head.u8(0x57); head.u8(0x43); head.u8(0x58);
    head.u16(FORMAT_VERSION);
    head.u16((this.morphology ? 1 : 0) | (this.externalIds ? 2 : 0));
    head.string(JSON.stringify(meta));

    const all = rows.result();
    const pieces = [0, ...cuts].map((from, i) => all.subarray(from, cuts[i] ?? all.length));
    pieces[0] = Buffer.concat([head.result(), cells, pieces[0]]);
    pieces[pieces.length - 1] = Buffer.concat([pieces[pieces.length - 1], rest]);
    return { pieces, meta };
  }

  serializeCells() {
    const w = new BinaryWriter();
    w.varint(this.count);
    w.varint(this.typeNames.length);
    for (const t of this.typeNames) w.string(t);
    for (const neuron of this.neurons) {
      w.string(neuron.name);
      w.varint(neuron.typeIndex + 1);
      w.u8(neuron.cls); w.u8(neuron.side); w.u8(neuron.nt);
      w.f32(neuron.x); w.f32(neuron.y); w.f32(neuron.z);
    }
    return w.result();
  }

  serializeRest(gap) {
    const n = this.count;
    const w = new BinaryWriter();
    writeRows(w, n, gap, false);

    w.varint(this.groups.size);
    for (const [name, indices] of this.groups) {
      w.string(name);
      w.varint(indices.length);
      let previous = 0;
      for (const index of indices) { w.varint(index - previous); previous = index; }
    }

    if (this.externalIds) for (const id of this.externalIds) w.u64(id);

    if (this.morphology) {
      w.varint(this.morphology.reduce((sum, points) => sum + (points ? points.length : 0), 0));
      for (let i = 0; i < n; i++) {
        const points = this.morphology[i] ?? [];
        w.varint(points.length);
        for (const p of points) { w.f32(p.x); w.f32(p.y); w.f32(p.z); w.varint(p.parent + 1); }
      }
    }
    return w.result();
  }

  maxMergeGap(csr) {
    // toCsr summed both reported directions; halve pairs that were listed twice by the source.
    const reported = new Map();
    for (let i = 0; i < this.gap.rows.length; i += 2) {
      const a = this.gap.rows[i], b = this.gap.cols[i];
      const key = a < b ? `${a}:${b}` : `${b}:${a}`;
      reported.set(key, Math.max(reported.get(key) ?? 0, this.gap.values[i]));
    }
    for (let r = 0; r < this.count; r++) {
      for (let k = csr.rowStart[r]; k < csr.rowStart[r + 1]; k++) {
        const c = csr.cols[k];
        csr.values[k] = reported.get(r < c ? `${r}:${c}` : `${c}:${r}`);
      }
    }
    return csr;
  }
}

// Returns where the rows begin and where each of them ends.
function writeRows(w, n, csr, signed) {
  w.varint(csr.cols.length);
  const ends = [w.position];
  for (let r = 0; r < n; r++) {
    const start = csr.rowStart[r], end = csr.rowStart[r + 1];
    w.varint(end - start);
    let previous = 0;
    for (let k = start; k < end; k++) {
      w.varint(csr.cols[k] - previous);
      previous = csr.cols[k];
      if (signed) w.zigzag(csr.values[k]); else w.varint(csr.values[k]);
    }
    ends.push(w.position);
  }
  return ends;
}

// The rows after which the container is cut, given how much stands before the first of them and after the last.
function cutRows(ends, before, after) {
  const last = ends[ends.length - 1];
  if (before + last + after <= PIECE) return [];
  const cuts = [];
  let from = -before;
  for (let r = 1; r < ends.length; r++) {
    if (ends[r] - from <= PIECE || ends[r - 1] <= from) continue;
    cuts.push(ends[r - 1]);
    from = ends[r - 1];
  }
  if (last - from + after > PIECE) cuts.push(last);
  return cuts;
}

// Converts an arbitrary anatomical frame into the shared body frame (mm).
export function frameTransform({ scale, origin, axes }) {
  return p => {
    const local = [p[0] - origin[0], p[1] - origin[1], p[2] - origin[2]];
    return {
      x: axes.x.sign * local[axes.x.from] * scale,
      y: axes.y.sign * local[axes.y.from] * scale,
      z: axes.z.sign * local[axes.z.from] * scale,
    };
  };
}
