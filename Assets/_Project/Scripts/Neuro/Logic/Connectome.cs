using System;
using System.Collections.Generic;

namespace SynapseWorld.Neuro.Logic
{
    // Immutable wiring diagram of one species as published, in the shared body frame (mm, +Z anterior, +Y dorsal, +X right).
    internal sealed class Connectome : IConnectome, ISynapseHandover
    {
        public Connectome(
            ConnectomeMetadata metadata, ICellTable cells, ISynapseMatrix chemical, int[] strongestPartner, ISynapseMatrix gapJunctions,
            IReadOnlyDictionary<string, int[]> groups, ulong[] externalIds, CellMorphology morphology)
        {
            Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            Cells = cells ?? throw new ArgumentNullException(nameof(cells));
            Chemical = chemical ?? throw new ArgumentNullException(nameof(chemical));
            StrongestPartner = strongestPartner ?? throw new ArgumentNullException(nameof(strongestPartner));
            GapJunctions = gapJunctions ?? throw new ArgumentNullException(nameof(gapJunctions));
            Groups = groups ?? throw new ArgumentNullException(nameof(groups));
            ExternalIds = externalIds;
            Morphology = morphology;
        }

        public ConnectomeMetadata Metadata { get; }

        public ICellTable Cells { get; }

        // Rows are presynaptic cells; weights are signed synapse counts (negative: inhibitory).
        public ISynapseMatrix Chemical { get; private set; }

        // Symmetric; weights are junction counts.
        public ISynapseMatrix GapJunctions { get; }

        public IReadOnlyDictionary<string, int[]> Groups { get; }

        public ulong[] ExternalIds { get; }

        public CellMorphology Morphology { get; }

        public int CellCount => Cells.Count;

        public int[] StrongestPartner { get; }

        public void TakeChemical(out int[] rowStart, out int[] packed)
        {
            rowStart = Chemical.RowStart;
            packed = Chemical.Packed;
            Chemical = new SynapseMatrix(new int[CellCount + 1], Array.Empty<int>());
        }

        public int[] Group(string name)
        {
            if (Groups.TryGetValue(name, out var members)) return members;
            throw new KeyNotFoundException($"{Metadata.Species}: no cell group named '{name}'.");
        }

        public bool TryGroup(string name, out int[] members) => Groups.TryGetValue(name, out members);
    }
}
