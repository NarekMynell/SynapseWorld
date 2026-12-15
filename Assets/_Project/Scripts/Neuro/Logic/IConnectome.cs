using System.Collections.Generic;

namespace SynapseWorld.Neuro.Logic
{
    public interface IConnectome
    {
        ConnectomeMetadata Metadata { get; }

        ICellTable Cells { get; }

        ISynapseMatrix Chemical { get; }

        ISynapseMatrix GapJunctions { get; }

        IReadOnlyDictionary<string, int[]> Groups { get; }

        ulong[] ExternalIds { get; }

        CellMorphology Morphology { get; }

        int CellCount { get; }

        int[] Group(string name);

        bool TryGroup(string name, out int[] members);
    }
}
