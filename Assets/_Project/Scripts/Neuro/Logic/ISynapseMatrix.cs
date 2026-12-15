namespace SynapseWorld.Neuro.Logic
{
    public interface ISynapseMatrix
    {
        int[] RowStart { get; }

        int[] Targets { get; }

        int[] Weights { get; }

        int EntryCount { get; }

        int RowCount { get; }

        ISynapseMatrix Transpose();
    }
}
