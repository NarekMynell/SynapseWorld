using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using Newtonsoft.Json;

namespace SynapseWorld.Neuro.Logic
{
    internal sealed partial class ConnectomeFactory
    {
        // Reads the container written by tools/connectome (layout documented in lib/connectome.mjs).
        private sealed class Reading : IConnectomeReading
        {
            private const int SupportedVersion = 1;
            private const int MorphologyFlag = 1;
            private const int ExternalIdsFlag = 2;

            // A wiring larger than this is packed as it is read: in two lists the fly's would take 120 MB.
            private const int MostInTwoLists = 1000000;

            private ConnectomeMetadata _metadata;
            private CellTable _cells;
            private int[] _rowStart, _targets, _weights, _packed, _strongest;
            private int _position, _flags, _row, _total, _entry;

            public int Pieces { get; private set; }

            public int Piece { get; private set; }

            public IConnectome Advance(ReadOnlySpan<byte> piece, int connections)
            {
                var reader = new Reader(piece, _position);
                IConnectome connectome;
                try
                {
                    connectome = Read(ref reader, connections);
                }
                catch (Exception failure) when (failure is IndexOutOfRangeException || failure is ArgumentOutOfRangeException)
                {
                    throw new ConnectomeFormatException($"Piece {Piece + 1} of the connectome ends too early.", failure);
                }

                _position = reader.Position;
                // A file is cut where a row of connections ends.
                if (connectome == null && _position == piece.Length) TurnToNextPiece();
                return connectome;
            }

            private IConnectome Read(ref Reader reader, int connections)
            {
                if (_metadata == null) ReadHead(ref reader);
                else if (_cells == null) ReadCells(ref reader);
                else if (_row < _cells.Count) ReadChemical(ref reader, connections);
                else return ReadRest(ref reader);
                return null;
            }

            private void TurnToNextPiece()
            {
                if (Piece + 1 >= Pieces) throw new ConnectomeFormatException($"The connectome breaks off in piece {Piece + 1} of {Pieces}.");
                Piece++;
                _position = 0;
            }

            private void ReadHead(ref Reader reader)
            {
                if (reader.Length < 8) throw new ConnectomeFormatException("Connectome data is empty.");
                if (reader.U8() != 'S' || reader.U8() != 'W' || reader.U8() != 'C' || reader.U8() != 'X') throw new ConnectomeFormatException("Not a connectome container.");
                var version = reader.U16();
                if (version != SupportedVersion) throw new ConnectomeFormatException($"Unsupported container version {version}.");
                _flags = reader.U16();
                _metadata = JsonConvert.DeserializeObject<ConnectomeMetadata>(reader.String()) ?? new ConnectomeMetadata();
                Pieces = _metadata.Pieces;
            }

            private void ReadCells(ref Reader reader)
            {
                var count = reader.VarInt();
                var typeNames = new string[reader.VarInt()];
                for (var i = 0; i < typeNames.Length; i++) typeNames[i] = reader.String();

                _cells = new CellTable(count, typeNames);
                for (var i = 0; i < count; i++)
                {
                    _cells.Names[i] = reader.String();
                    _cells.TypeIndex[i] = reader.VarInt() - 1;
                    _cells.Classes[i] = (CellClass)reader.U8();
                    _cells.Sides[i] = (CellSide)reader.U8();
                    _cells.Transmitters[i] = (Transmitter)reader.U8();
                    _cells.X[i] = reader.F32();
                    _cells.Y[i] = reader.F32();
                    _cells.Z[i] = reader.F32();
                }

                _total = reader.VarInt();
                _rowStart = new int[count + 1];
                _strongest = new int[count];
                if (_total > MostInTwoLists)
                {
                    if (count > PackedSynapse.MostCells) throw new ConnectomeFormatException($"{count} cells are more than a packed connection can tell apart.");
                    _packed = new int[_total];
                }
                else
                {
                    _targets = new int[_total];
                    _weights = new int[_total];
                }
            }

            // Whole rows, until enough of them are read or the piece ends.
            private void ReadChemical(ref Reader reader, int connections)
            {
                // In a copy of its own the compiler keeps the place in a register, and this is millions of small steps.
                var from = reader;
                var count = _cells.Count;
                var entry = _entry;
                var enough = (long)entry + connections;
                for (; _row < count && entry < enough && from.Position < from.Length; _row++)
                {
                    var degree = from.VarInt();
                    if (degree > _total - entry) throw new ConnectomeFormatException($"Row {_row} has {degree} connections where {_total - entry} are left.");
                    var target = 0;
                    var strongest = -1;
                    var most = 0;
                    for (var last = entry + degree; entry < last; entry++)
                    {
                        target += from.VarInt();
                        // The networks walk these rows without bounds checks.
                        if ((uint)target >= (uint)count) throw new ConnectomeFormatException($"Row {_row} names cell {target} of {count}.");
                        var weight = from.ZigZag();
                        var synapses = Math.Abs(weight);
                        if (synapses > most)
                        {
                            most = synapses;
                            strongest = target;
                        }

                        if (_packed == null)
                        {
                            _targets[entry] = target;
                            _weights[entry] = weight;
                        }
                        else
                        {
                            _packed[entry] = PackedSynapse.Pack(target, weight);
                        }
                    }

                    if (_packed != null && most > PackedSynapse.MostSynapses) throw new ConnectomeFormatException($"Row {_row} has a connection of {most} synapses, too many to pack.");
                    _strongest[_row] = strongest;
                    _rowStart[_row + 1] = entry;
                }

                _entry = entry;
                reader = from;
                if (_row == count && entry != _total) throw new ConnectomeFormatException($"Expected {_total} entries, read {entry}.");
            }

            private IConnectome ReadRest(ref Reader reader)
            {
                var count = _cells.Count;
                var chemical = _packed != null ? new SynapseMatrix(_rowStart, _packed) : new SynapseMatrix(_rowStart, _targets, _weights);
                var gaps = ReadGapJunctions(ref reader, count);
                var groups = ReadGroups(ref reader);

                ulong[] ids = null;
                if ((_flags & ExternalIdsFlag) != 0)
                {
                    ids = new ulong[count];
                    for (var i = 0; i < count; i++) ids[i] = reader.U64();
                }

                var morphology = (_flags & MorphologyFlag) != 0 ? ReadMorphology(ref reader, count) : null;
                return new Connectome(_metadata, _cells, chemical, _strongest, gaps, groups, ids, morphology);
            }

            private static SynapseMatrix ReadGapJunctions(ref Reader reader, int count)
            {
                var total = reader.VarInt();
                var rowStart = new int[count + 1];
                var targets = new int[total];
                var weights = new int[total];
                var k = 0;
                for (var r = 0; r < count; r++)
                {
                    var degree = reader.VarInt();
                    var previous = 0;
                    for (var d = 0; d < degree; d++)
                    {
                        previous += reader.VarInt();
                        if ((uint)previous >= (uint)count) throw new ConnectomeFormatException($"Row {r} names cell {previous} of {count}.");
                        targets[k] = previous;
                        weights[k] = reader.VarInt();
                        k++;
                    }

                    rowStart[r + 1] = k;
                }

                if (k != total) throw new ConnectomeFormatException($"Expected {total} entries, read {k}.");
                return new SynapseMatrix(rowStart, targets, weights);
            }

            private static Dictionary<string, int[]> ReadGroups(ref Reader reader)
            {
                var groups = new Dictionary<string, int[]>(StringComparer.Ordinal);
                var count = reader.VarInt();
                for (var g = 0; g < count; g++)
                {
                    var name = reader.String();
                    var members = new int[reader.VarInt()];
                    var previous = 0;
                    for (var m = 0; m < members.Length; m++)
                    {
                        previous += reader.VarInt();
                        members[m] = previous;
                    }

                    groups[name] = members;
                }

                return groups;
            }

            private static CellMorphology ReadMorphology(ref Reader reader, int count)
            {
                var total = reader.VarInt();
                var start = new int[count + 1];
                var x = new float[total];
                var y = new float[total];
                var z = new float[total];
                var parent = new int[total];
                var k = 0;
                for (var c = 0; c < count; c++)
                {
                    var first = k;
                    var points = reader.VarInt();
                    for (var p = 0; p < points; p++)
                    {
                        x[k] = reader.F32();
                        y[k] = reader.F32();
                        z[k] = reader.F32();
                        var local = reader.VarInt() - 1;
                        parent[k] = local < 0 ? -1 : first + local;
                        k++;
                    }

                    start[c + 1] = k;
                }

                return new CellMorphology(start, x, y, z, parent);
            }

            private ref struct Reader
            {
                private readonly ReadOnlySpan<byte> _data;

                public Reader(ReadOnlySpan<byte> data, int position)
                {
                    _data = data;
                    Position = position;
                }

                public int Position { get; private set; }

                public int Length => _data.Length;

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public byte U8() => _data[Position++];

                public ushort U16() => (ushort)(U8() | (U8() << 8));

                public float F32()
                {
                    var value = BitConverter.ToSingle(_data.Slice(Position, 4));
                    Position += 4;
                    return value;
                }

                public ulong U64()
                {
                    var value = BitConverter.ToUInt64(_data.Slice(Position, 8));
                    Position += 8;
                    return value;
                }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public int VarInt()
                {
                    var result = 0;
                    var shift = 0;
                    byte b;
                    do
                    {
                        b = U8();
                        result |= (b & 0x7F) << shift;
                        shift += 7;
                    } while ((b & 0x80) != 0);

                    return result;
                }

                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                public int ZigZag()
                {
                    var value = (uint)VarInt();
                    return (int)(value >> 1) ^ -(int)(value & 1);
                }

                public string String()
                {
                    var length = VarInt();
                    var text = Encoding.UTF8.GetString(_data.Slice(Position, length));
                    Position += length;
                    return text;
                }
            }
        }
    }
}
