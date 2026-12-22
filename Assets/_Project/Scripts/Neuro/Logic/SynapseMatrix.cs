using System;

namespace SynapseWorld.Neuro.Logic
{
    // Compressed sparse rows: the targets of row r are Targets[RowStart[r] .. RowStart[r + 1]). The entries stay as they
    // were given, in two lists or packed in one, and the other form is made for whoever asks for it.
    internal sealed class SynapseMatrix : ISynapseMatrix
    {
        private int[] _targets, _weights, _packed;

        public SynapseMatrix(int[] rowStart, int[] targets, int[] weights)
        {
            RowStart = rowStart;
            _targets = targets;
            _weights = weights;
        }

        public SynapseMatrix(int[] rowStart, int[] packed)
        {
            RowStart = rowStart;
            _packed = packed;
        }

        public int[] RowStart { get; }

        public int[] Targets => _targets ??= Array.ConvertAll(_packed, PackedSynapse.Target);

        public int[] Weights => _weights ??= Array.ConvertAll(_packed, PackedSynapse.Weight);

        public int[] Packed => _packed ??= Pack(_targets, _weights);

        public int EntryCount => RowStart[RowCount];

        public int RowCount => RowStart.Length - 1;

        public ISynapseMatrix Transpose()
        {
            var rows = RowCount;
            var from = Targets;
            var given = Weights;
            var start = new int[rows + 1];
            for (var i = 0; i < from.Length; i++) start[from[i] + 1]++;
            for (var r = 0; r < rows; r++) start[r + 1] += start[r];

            var fill = (int[])start.Clone();
            var targets = new int[from.Length];
            var weights = new int[from.Length];
            for (var r = 0; r < rows; r++)
            {
                for (var k = RowStart[r]; k < RowStart[r + 1]; k++)
                {
                    var slot = fill[from[k]]++;
                    targets[slot] = r;
                    weights[slot] = given[k];
                }
            }

            return new SynapseMatrix(start, targets, weights);
        }

        private static int[] Pack(int[] targets, int[] weights)
        {
            var packed = new int[targets.Length];
            for (var k = 0; k < packed.Length; k++)
                packed[k] = PackedSynapse.Pack(targets[k], Math.Max(-PackedSynapse.MostSynapses, Math.Min(PackedSynapse.MostSynapses, weights[k])));
            return packed;
        }
    }
}
