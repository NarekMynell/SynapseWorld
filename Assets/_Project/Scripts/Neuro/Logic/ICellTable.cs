namespace SynapseWorld.Neuro.Logic
{
    public interface ICellTable
    {
        int Count { get; }

        string[] TypeNames { get; }

        string[] Names { get; }

        int[] TypeIndex { get; }

        CellClass[] Classes { get; }

        CellSide[] Sides { get; }

        Transmitter[] Transmitters { get; }

        float[] X { get; }

        float[] Y { get; }

        float[] Z { get; }

        string TypeOf(int cell);

        string DisplayName(int cell);
    }
}
