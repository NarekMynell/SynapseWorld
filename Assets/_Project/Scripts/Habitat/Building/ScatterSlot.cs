namespace SynapseWorld.Habitat.Building
{
    // Which batch draws one scattered instance, and at which index.
    internal readonly struct ScatterSlot
    {
        public ScatterSlot(IScatterInstances batch, int index)
        {
            Batch = batch;
            Index = index;
        }

        public IScatterInstances Batch { get; }

        public int Index { get; }
    }
}
