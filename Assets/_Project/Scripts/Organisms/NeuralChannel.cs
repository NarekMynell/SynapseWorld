namespace SynapseWorld.Organisms
{
    // A named population whose activity the inspector plots, e.g. "Sugar GRNs" or "AVA/AVD/AVE".
    public sealed class NeuralChannel
    {
        public NeuralChannel(string name, string description, NeuralChannelKind kind, int[] cells)
        {
            Name = name;
            Description = description;
            Kind = kind;
            Cells = cells;
        }

        public string Name { get; }

        public string Description { get; }

        public NeuralChannelKind Kind { get; }

        public int[] Cells { get; }
    }
}
