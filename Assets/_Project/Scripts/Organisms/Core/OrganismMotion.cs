using SynapseWorld.Simulation;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class OrganismMotion : ISimulationStep
    {
        private readonly IOrganismPopulation _population;

        public OrganismMotion(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Body;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            for (var i = 0; i < members.Count; i++) members[i].Model.Act(seconds);
        }
    }
}
