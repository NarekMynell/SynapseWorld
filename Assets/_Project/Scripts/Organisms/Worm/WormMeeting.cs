using System.Collections.Generic;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Simulation;

namespace SynapseWorld.Organisms.Worm
{
    // Gathers the worms in the tank so that a male's tail can meet whichever body it touches. Nothing here tells him
    // which of them is a hermaphrodite: what he feels of the cuticle he touches, and what comes of it, is up to his sense
    // organs and his nervous system.
    internal sealed class WormMeeting : ISimulationStep
    {
        private readonly IOrganismPopulation _population;
        private readonly List<IWormBody> _worms = new List<IWormBody>();

        public WormMeeting(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Environment;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            _worms.Clear();
            for (var i = 0; i < members.Count; i++)
                if (members[i].Model is IWormBody body) _worms.Add(body);
            for (var i = 0; i < members.Count; i++)
                if (members[i].Model is ISuitor suitor) suitor.Meet(_worms);
        }
    }
}
