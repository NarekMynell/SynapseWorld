using SynapseWorld.Habitat;

namespace SynapseWorld.Organisms.Worm
{
    // What a worm takes from the habitat it lives in.
    internal readonly struct WormHabitat
    {
        public WormHabitat(IEnvironmentProbe probe, IPheromoneRelease pheromones, IOdorRelease air, IHabitatLayout layout, IHabitatItems items, ISurface surface, IMovingThings things,
            IEggGround nest)
        {
            Probe = probe;
            Pheromones = pheromones;
            Layout = layout;
            Items = items;
            Surface = surface;
            Things = things;
            Air = air;
            Nest = nest;
        }

        public IEnvironmentProbe Probe { get; }

        public IPheromoneRelease Pheromones { get; }

        public IHabitatLayout Layout { get; }

        public IHabitatItems Items { get; }

        public ISurface Surface { get; }

        public IMovingThings Things { get; }

        public IOdorRelease Air { get; }

        // Where eggs are laid.
        public IEggGround Nest { get; }
    }
}
