namespace SynapseWorld.Neuro.Logic
{
    // What all graded networks of one connectome have in common, and none of them changes: its synapses and gap junctions
    // as the step reads them, and the potential at which each cell rests.
    internal interface IGradedWiring
    {
        IConnectome Connectome { get; }

        // The chemical synapses each cell receives, by its row: whose they are, their conductance when fully active, and
        // that times their reversal potential, so that the step multiplies once.
        int[] InStart { get; }

        int[] InSource { get; }

        float[] InConductance { get; }

        float[] InPull { get; }

        // The gap junctions of each cell, by its row, and all their conductance together.
        int[] GapStart { get; }

        int[] GapOther { get; }

        float[] GapConductance { get; }

        float[] GapTotal { get; }

        // The cells that channel noise moves: neurons. A muscle cell is a thousand times larger, and its channels average out.
        int[] Noisy { get; }

        float[] RestingPotential { get; }

        float RestingActivation { get; }

        // Whether a network with these settings has the membranes and synapses this was made for.
        bool Suits(GradedNetworkSettings settings);
    }
}
