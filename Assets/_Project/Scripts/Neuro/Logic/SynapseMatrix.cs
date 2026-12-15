namespace SynapseWorld.Neuro.Logic
{
    // Compressed sparse rows: the targets of row r are Targets[RowStart[r] .. RowStart[r + 1]).
    internal sealed class SynapseMatrix : ISynapseMatrix
    {
        public SynapseMatrix(int[] rowStart, int[] targets, int[] weights)
        {
            RowStart = rowStart;
            Targets = targets;
            Weights = weights;
        }

        public int[] RowStart { get; }

        public int[] Targets { get; }

        public int[] Weights { get; }

        public int EntryCount => Targets.Length;

        public int RowCount => RowStart.Length - 1;

        public ISynapseMatrix Transpose()
        {
            var rows = RowCount;
            var start = new int[rows + 1];
            for (var i = 0; i < Targets.Length; i++) start[Targets[i] + 1]++;
            for (var r = 0; r < rows; r++) start[r + 1] += start[r];

            var fill = (int[])start.Clone();
            var targets = new int[Targets.Length];
            var weights = new int[Targets.Length];
            for (var r = 0; r < rows; r++)
            {
                for (var k = RowStart[r]; k < RowStart[r + 1]; k++)
                {
                    var slot = fill[Targets[k]]++;
                    targets[slot] = r;
                    weights[slot] = Weights[k];
                }
            }

            return new SynapseMatrix(start, targets, weights);
        }
    }
}
