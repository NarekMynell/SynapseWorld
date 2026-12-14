namespace SynapseWorld.Neuro.Logic
{
    // Neurite arbours as point trees: points of cell c are PointStart[c] .. PointStart[c + 1]; Parent is the global index
    // of the parent point or -1 for a root.
    public sealed class CellMorphology
    {
        public CellMorphology(int[] pointStart, float[] x, float[] y, float[] z, int[] parent)
        {
            PointStart = pointStart;
            X = x;
            Y = y;
            Z = z;
            Parent = parent;
        }

        public int[] PointStart { get; }

        public float[] X { get; }

        public float[] Y { get; }

        public float[] Z { get; }

        public int[] Parent { get; }

        public int PointCount => X.Length;
    }
}
