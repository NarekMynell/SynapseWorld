using System;
using System.Collections.Generic;

namespace SynapseWorld.Neuro.Logic
{
    // Immutable wiring diagram of one species as published, in the shared body frame (mm, +Z anterior, +Y dorsal, +X right).
    internal sealed class Connectome : IConnectome, ISynapseHandover
    {
        private int[] _strongest;

        public Connectome(
            ConnectomeMetadata metadata, ICellTable cells, ISynapseMatrix chemical, ISynapseMatrix gapJunctions,
            IReadOnlyDictionary<string, int[]> groups, ulong[] externalIds, CellMorphology morphology)
        {
            Metadata = metadata ?? throw new ArgumentNullException(nameof(metadata));
            Cells = cells ?? throw new ArgumentNullException(nameof(cells));
            Chemical = chemical ?? throw new ArgumentNullException(nameof(chemical));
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

        public int[] StrongestPartner => _strongest ??= Strongest(Chemical);

        public void TakeChemical(out int[] rowStart, out int[] targets, out int[] weights)
        {
            _strongest ??= Strongest(Chemical);
            rowStart = Chemical.RowStart;
            targets = Chemical.Targets;
            weights = Chemical.Weights;
            Chemical = new SynapseMatrix(new int[CellCount + 1], Array.Empty<int>(), Array.Empty<int>());
        }

        private static int[] Strongest(ISynapseMatrix chemical)
        {
            var strongest = new int[chemical.RowCount];
            for (var pre = 0; pre < strongest.Length; pre++)
            {
                var best = -1;
                var most = 0;
                for (var k = chemical.RowStart[pre]; k < chemical.RowStart[pre + 1]; k++)
                {
                    var weight = Math.Abs(chemical.Weights[k]);
                    if (weight <= most) continue;
                    most = weight;
                    best = chemical.Targets[k];
                }

                strongest[pre] = best;
            }

            return strongest;
        }

        public int[] Group(string name)
        {
            if (Groups.TryGetValue(name, out var members)) return members;
            throw new KeyNotFoundException($"{Metadata.Species}: no cell group named '{name}'.");
        }

        public bool TryGroup(string name, out int[] members) => Groups.TryGetValue(name, out members);
    }
}
