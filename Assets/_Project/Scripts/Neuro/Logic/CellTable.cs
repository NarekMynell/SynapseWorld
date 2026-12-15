namespace SynapseWorld.Neuro.Logic
{
    // Per-cell attributes as parallel arrays.
    internal sealed class CellTable : ICellTable
    {
        public CellTable(int count, string[] typeNames)
        {
            Count = count;
            TypeNames = typeNames;
            Names = new string[count];
            TypeIndex = new int[count];
            Classes = new CellClass[count];
            Sides = new CellSide[count];
            Transmitters = new Transmitter[count];
            X = new float[count];
            Y = new float[count];
            Z = new float[count];
        }

        public int Count { get; }

        public string[] TypeNames { get; }

        public string[] Names { get; }

        // -1 when the cell has no published type.
        public int[] TypeIndex { get; }

        public CellClass[] Classes { get; }

        public CellSide[] Sides { get; }

        public Transmitter[] Transmitters { get; }

        public float[] X { get; }

        public float[] Y { get; }

        public float[] Z { get; }

        public string TypeOf(int cell) => TypeIndex[cell] >= 0 ? TypeNames[TypeIndex[cell]] : string.Empty;

        public string DisplayName(int cell)
        {
            if (!string.IsNullOrEmpty(Names[cell])) return Names[cell];
            var type = TypeOf(cell);
            var side = Sides[cell] == CellSide.Left ? " L" : Sides[cell] == CellSide.Right ? " R" : string.Empty;
            return string.IsNullOrEmpty(type) ? $"#{cell}" : type + side;
        }
    }
}
