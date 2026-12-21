using System;
using System.Collections.Generic;
using System.Text;
using Newtonsoft.Json;

namespace SynapseWorld.Neuro.Logic
{
    // Reads the container written by tools/connectome (layout documented in lib/connectome.mjs).
    internal sealed class ConnectomeFactory : IConnectomeFactory
    {
        private const int SupportedVersion = 1;
        private const int MorphologyFlag = 1;
        private const int ExternalIdsFlag = 2;

        public IConnectome Create(byte[] data)
        {
            if (data == null || data.Length < 8) throw new ConnectomeFormatException("Connectome data is empty.");
            if (data[0] != 'S' || data[1] != 'W' || data[2] != 'C' || data[3] != 'X') throw new ConnectomeFormatException("Not a connectome container.");

            var reader = new Reader(data, 4);
            var version = reader.U16();
            if (version != SupportedVersion) throw new ConnectomeFormatException($"Unsupported container version {version}.");
            var flags = reader.U16();

            var metadata = JsonConvert.DeserializeObject<ConnectomeMetadata>(reader.String()) ?? new ConnectomeMetadata();
            var count = reader.VarInt();
            var typeNames = new string[reader.VarInt()];
            for (var i = 0; i < typeNames.Length; i++) typeNames[i] = reader.String();

            var cells = new CellTable(count, typeNames);
            for (var i = 0; i < count; i++)
            {
                cells.Names[i] = reader.String();
                cells.TypeIndex[i] = reader.VarInt() - 1;
                cells.Classes[i] = (CellClass)reader.U8();
                cells.Sides[i] = (CellSide)reader.U8();
                cells.Transmitters[i] = (Transmitter)reader.U8();
                cells.X[i] = reader.F32();
                cells.Y[i] = reader.F32();
                cells.Z[i] = reader.F32();
            }

            var chemical = ReadRows(ref reader, count, signed: true);
            var gaps = ReadRows(ref reader, count, signed: false);
            var groups = ReadGroups(ref reader);

            ulong[] ids = null;
            if ((flags & ExternalIdsFlag) != 0)
            {
                ids = new ulong[count];
                for (var i = 0; i < count; i++) ids[i] = reader.U64();
            }

            var morphology = (flags & MorphologyFlag) != 0 ? ReadMorphology(ref reader, count) : null;
            return new Connectome(metadata, cells, chemical, gaps, groups, ids, morphology);
        }

        private static SynapseMatrix ReadRows(ref Reader reader, int count, bool signed)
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
                    // The networks walk these rows without bounds checks.
                    if ((uint)previous >= (uint)count) throw new ConnectomeFormatException($"Row {r} names cell {previous} of {count}.");
                    targets[k] = previous;
                    weights[k] = signed ? reader.ZigZag() : reader.VarInt();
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

        private struct Reader
        {
            private readonly byte[] _data;
            private int _position;

            public Reader(byte[] data, int position)
            {
                _data = data;
                _position = position;
            }

            public byte U8() => _data[_position++];

            public ushort U16()
            {
                var value = (ushort)(_data[_position] | (_data[_position + 1] << 8));
                _position += 2;
                return value;
            }

            public float F32()
            {
                var value = BitConverter.ToSingle(_data, _position);
                _position += 4;
                return value;
            }

            public ulong U64()
            {
                var value = BitConverter.ToUInt64(_data, _position);
                _position += 8;
                return value;
            }

            public int VarInt()
            {
                var result = 0;
                var shift = 0;
                byte b;
                do
                {
                    b = _data[_position++];
                    result |= (b & 0x7F) << shift;
                    shift += 7;
                } while ((b & 0x80) != 0);

                return result;
            }

            public int ZigZag()
            {
                var value = (uint)VarInt();
                return (int)(value >> 1) ^ -(int)(value & 1);
            }

            public string String()
            {
                var length = VarInt();
                var text = Encoding.UTF8.GetString(_data, _position, length);
                _position += length;
                return text;
            }
        }
    }
}
