namespace SynapseWorld.Habitat.Messages
{
    public readonly struct ItemPlaced
    {
        public ItemPlaced(IHabitatItem item) => Item = item;

        public IHabitatItem Item { get; }
    }
}
