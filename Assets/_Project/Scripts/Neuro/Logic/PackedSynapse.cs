namespace SynapseWorld.Neuro.Logic
{
    // One connection in one word, as the brain on the graphics card reads it (SpikingBrain.compute): the cell it ends on
    // in the low 18 bits, its signed count of synapses in the high 14.
    internal static class PackedSynapse
    {
        public const int MostCells = 1 << CellBits;
        public const int MostSynapses = 8191;

        private const int CellBits = 18;

        public static int Pack(int target, int weight) => (int)(((uint)weight << CellBits) | (uint)target);

        public static int Target(int packed) => packed & (MostCells - 1);

        public static int Weight(int packed) => packed >> CellBits;
    }
}
