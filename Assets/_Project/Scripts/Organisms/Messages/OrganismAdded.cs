namespace SynapseWorld.Organisms.Messages
{
    public readonly struct OrganismAdded
    {
        public OrganismAdded(IOrganism organism) => Organism = organism;

        public IOrganism Organism { get; }
    }
}
