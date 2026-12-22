namespace SynapseWorld.Neuro.Logic
{
    public interface ISynapseMatrix
    {
        int[] RowStart { get; }

        int[] Targets { get; }

        int[] Weights { get; }

        // Target and weight of each entry in one word (PackedSynapse).
        int[] Packed { get; }

        int EntryCount { get; }

        int RowCount { get; }

        ISynapseMatrix Transpose();
    }
}
