namespace SynapseWorld.Organisms.Messages
{
    public readonly struct OrganismRemoved
    {
        public OrganismRemoved(IOrganism organism) => Organism = organism;

        public IOrganism Organism { get; }
    }
}
