using SynapseWorld.Simulation;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class OrganismNeural : ISimulationStep
    {
        private readonly IOrganismPopulation _population;

        public OrganismNeural(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Neural;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            for (var i = 0; i < members.Count; i++) members[i].Network.Advance(seconds);
        }
    }
}
