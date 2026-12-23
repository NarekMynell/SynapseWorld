// A small reader for Feather V2 files (the Arrow IPC file format), enough for the tables the datasets are published in:
// columns of integers, floats, booleans and strings, plain or dictionary-encoded, and lists of numbers, with LZ4 or
// Zstandard bodies.
import { openSync, readSync, fstatSync, closeSync } from 'node:fs';
import { decompress as unzstd } from 'fzstd';

// Flatbuffer tables: a signed offset back to the table of field offsets, then the fields.
class Table {
  constructor(view, at) { this.view = view; this.at = at; this.slots = at - view.getInt32(at, true); this.size = view.getUint16(this.slots, true); }
  where(field) { const slot = 4 + field * 2; return slot < this.size ? this.view.getUint16(this.slots + slot, true) : 0; }
  i8(field, fallback = 0) { const o = this.where(field); return o ? this.view.getInt8(this.at + o) : fallback; }
  i16(field, fallback = 0) { const o = this.where(field); return o ? this.view.getInt16(this.at + o, true) : fallback; }
  i32(field, fallback = 0) { const o = this.where(field); return o ? this.view.getInt32(this.at + o, true) : fallback; }
  i64(field, fallback = 0) { const o = this.where(field); return o ? Number(this.view.getBigInt64(this.at + o, true)) : fallback; }
  table(field) { const o = this.where(field); if (!o) return null; const p = this.at + o; return new Table(this.view, p + this.view.getUint32(p, true)); }
  text(field) {
    const o = this.where(field);
    if (!o) return '';
    const p = this.at + o, s = p + this.view.getUint32(p, true), n = this.view.getUint32(s, true);
    return Buffer.from(this.view.buffer, this.view.byteOffset + s + 4, n).toString('utf8');
  }
  // Start and length of a vector.
  vector(field) { const o = this.where(field); if (!o) return { start: 0, length: 0 }; const p = this.at + o, v = p + this.view.getUint32(p, true); return { start: v + 4, length: this.view.getUint32(v, true) }; }
  tables(field) { const { start, length } = this.vector(field); return Array.from({ length }, (_, i) => { const p = start + i * 4; return new Table(this.view, p + this.view.getUint32(p, true)); }); }
  structs(field, size, read) { const { start, length } = this.vector(field); return Array.from({ length }, (_, i) => read(start + i * size)); }
}

const root = bytes => { const view = new DataView(bytes.buffer, bytes.byteOffset, bytes.byteLength); return new Table(view, view.getUint32(0, true)); };

const TYPE = { 2: 'int', 3: 'float', 5: 'utf8', 6: 'bool', 12: 'list', 20: 'largeutf8' };

function describe(field) {
  const type = TYPE[field.i8(2)] ?? `type ${field.i8(2)}`;
  const detail = field.table(3);
  const encoding = field.table(4);
  const index = encoding?.table(1);
  return {
    name: field.text(0), type, bits: type === 'int' ? detail.i32(0) : type === 'float' ? [16, 32, 64][detail.i16(0)] : 0,
    signed: type === 'int' && detail.i8(1) === 1, children: field.tables(5).map(describe),
    dictionary: encoding ? { id: encoding.i64(0), bits: index ? index.i32(0) : 32, signed: index ? index.i8(1) === 1 : true } : null,
  };
}

// LZ4 frame: header, then blocks of literals and back references.
function unlz4(input, size) {
  const out = new Uint8Array(size);
  let p = 4, o = 0;
  const flags = input[p];
  p += 2;
  if (flags & 8) p += 8;
  if (flags & 1) p += 4;
  p += 1;
  for (;;) {
    const word = (input[p] | input[p + 1] << 8 | input[p + 2] << 16 | input[p + 3] << 24) >>> 0;
    p += 4;
    if (word === 0) break;
    const length = word & 0x7fffffff;
    const end = p + length;
    if (word & 0x80000000) { out.set(input.subarray(p, end), o); o += length; p = end; }
    else {
      while (p < end) {
        const token = input[p++];
        let literals = token >> 4;
        if (literals === 15) { let b; do { b = input[p++]; literals += b; } while (b === 255); }
        for (const stop = p + literals; p < stop;) out[o++] = input[p++];
        if (p >= end) break;
        const back = input[p] | input[p + 1] << 8;
        p += 2;
        let match = (token & 15) + 4;
        if (match === 19) { let b; do { b = input[p++]; match += b; } while (b === 255); }
        for (let i = 0; i < match; i++, o++) out[o] = out[o - back];
      }
    }
    if (flags & 16) p += 4;
  }
  return out;
}

const NUMBERS = { int: { 8: [Int8Array, Uint8Array], 16: [Int16Array, Uint16Array], 32: [Int32Array, Uint32Array], 64: [BigInt64Array, BigUint64Array] }, float: { 32: [Float32Array], 64: [Float64Array] } };

export class FeatherFile {
  constructor(path) {
    this.file = openSync(path, 'r');
    const size = fstatSync(this.file).size;
    const tail = this.read(size - 10, 10);
    if (tail.toString('latin1', 4) !== 'ARROW1') throw new Error(`${path} is not a Feather file`);
    const length = tail.readInt32LE(0);
    const footer = root(new Uint8Array(this.read(size - 10 - length, length)));
    this.columns = footer.table(1).tables(1).map(describe);
    const block = at => ({ offset: Number(footer.view.getBigInt64(at, true)), header: footer.view.getInt32(at + 8, true), body: Number(footer.view.getBigInt64(at + 16, true)) });
    this.dictionaryBlocks = footer.structs(2, 24, block);
    this.batches = footer.structs(3, 24, block);
    this.dictionaries = null;
  }

  close() { closeSync(this.file); }

  read(offset, length) {
    const buffer = Buffer.alloc(length);
    let done = 0;
    while (done < length) { const n = readSync(this.file, buffer, done, length - done, offset + done); if (n <= 0) throw new Error('unexpected end of file'); done += n; }
    return buffer;
  }

  // The message of a block, and a function that fetches its buffers one by one.
  message(block) {
    const head = this.read(block.offset, block.header);
    const skip = head.readInt32LE(0) === -1 ? 8 : 4;
    const message = root(new Uint8Array(head.subarray(skip)));
    const body = block.offset + block.header;
    return { message, body };
  }

  open(batch, body) {
    const view = batch.view;
    const nodes = batch.structs(1, 16, at => ({ length: Number(view.getBigInt64(at, true)), nulls: Number(view.getBigInt64(at + 8, true)) }));
    const buffers = batch.structs(2, 16, at => ({ offset: Number(view.getBigInt64(at, true)), length: Number(view.getBigInt64(at + 8, true)) }));
    const compression = batch.table(3);
    const codec = compression ? compression.i8(0) : -1;
    const fetch = index => {
      const { offset, length } = buffers[index];
      if (length === 0) return new Uint8Array(0);
      const raw = this.read(body + offset, length);
      if (codec < 0) return new Uint8Array(raw);
      const plain = Number(raw.readBigInt64LE(0));
      const packed = new Uint8Array(raw.buffer, raw.byteOffset + 8, length - 8);
      if (plain === -1) return packed.slice();
      return codec === 0 ? unlz4(packed, plain) : unzstd(packed, new Uint8Array(plain));
    };
    return { length: batch.i64(0), nodes, fetch };
  }

  static decode(column, type, node, valid, values, extra) {
    const isNull = i => node.nulls > 0 && valid.length > 0 && !(valid[i >> 3] >> (i & 7) & 1);
    if (type === 'utf8' || type === 'largeutf8') {
      const offsets = type === 'utf8' ? new Int32Array(values.buffer, values.byteOffset, node.length + 1) : new BigInt64Array(values.buffer, values.byteOffset, node.length + 1);
      const text = Buffer.from(extra.buffer, extra.byteOffset, extra.byteLength);
      return Array.from({ length: node.length }, (_, i) => isNull(i) ? null : text.toString('utf8', Number(offsets[i]), Number(offsets[i + 1])));
    }
    if (type === 'bool') return Array.from({ length: node.length }, (_, i) => isNull(i) ? null : (values[i >> 3] >> (i & 7) & 1) === 1);
    const [signedType, unsignedType] = NUMBERS[type][column.bits];
    const Type = type === 'int' && !column.signed ? unsignedType : signedType;
    const numbers = new Type(values.buffer, values.byteOffset, node.length);
    if (node.nulls === 0) return numbers;
    return Array.from(numbers, (v, i) => isNull(i) ? null : typeof v === 'bigint' ? Number(v) : v);
  }

  loadDictionaries() {
    if (this.dictionaries) return;
    this.dictionaries = new Map();
    for (const block of this.dictionaryBlocks) {
      const { message, body } = this.message(block);
      const entry = message.table(2);
      const id = entry.i64(0);
      const column = this.columns.find(c => c.dictionary?.id === id);
      const { nodes, fetch } = this.open(entry.table(1), body);
      const strings = column.type === 'utf8' || column.type === 'largeutf8';
      this.dictionaries.set(id, FeatherFile.decode(column, column.type, nodes[0], fetch(0), fetch(1), strings ? fetch(2) : null));
    }
  }

  // Named columns of one record batch. Dictionary columns come as their values.
  batch(index, names) {
    this.loadDictionaries();
    const { message, body } = this.message(this.batches[index]);
    const { length, nodes, fetch } = this.open(message.table(2), body);
    const out = { length };
    let node = 0, buffer = 0;
    for (const column of this.columns) {
      if (column.type === 'list') {
        const [item] = column.children;
        if (names.includes(column.name)) {
          const offsets = fetch(buffer + 1), valid = fetch(buffer), starts = new Int32Array(offsets.buffer, offsets.byteOffset, length + 1);
          const items = FeatherFile.decode(item, item.type, nodes[node + 1], fetch(buffer + 2), fetch(buffer + 3), null);
          out[column.name] = Array.from({ length }, (_, i) => nodes[node].nulls > 0 && valid.length > 0 && !(valid[i >> 3] >> (i & 7) & 1) ? null : Array.from(items.slice(starts[i], starts[i + 1]), Number));
        }
        node += 2;
        buffer += 4;
        continue;
      }
      if (column.children.length > 0) throw new Error(`nested column ${column.name} is not supported`);
      const strings = !column.dictionary && (column.type === 'utf8' || column.type === 'largeutf8');
      if (names.includes(column.name)) {
        if (column.dictionary) {
          const keys = FeatherFile.decode({ bits: column.dictionary.bits, signed: column.dictionary.signed }, 'int', nodes[node], fetch(buffer), fetch(buffer + 1), null);
          const values = this.dictionaries.get(column.dictionary.id);
          out[column.name] = Array.from(keys, k => k === null ? null : values[Number(k)]);
        } else out[column.name] = FeatherFile.decode(column, column.type, nodes[node], fetch(buffer), fetch(buffer + 1), strings ? fetch(buffer + 2) : null);
      }
      node += 1;
      buffer += strings ? 3 : 2;
    }
    return out;
  }
}
