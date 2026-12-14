using SynapseWorld.Simulation;

namespace SynapseWorld.Organisms.Core
{
    // The four moments of an animal's frame, each run for every animal before the next begins.
    internal sealed class OrganismSensing : ISimulationStep
    {
        private readonly IOrganismPopulation _population;

        public OrganismSensing(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Sensing;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            for (var i = 0; i < members.Count; i++) members[i].Model.Sense(seconds);
        }
    }
}
