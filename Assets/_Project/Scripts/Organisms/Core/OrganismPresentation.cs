using SynapseWorld.Simulation;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class OrganismPresentation : ISimulationStep
    {
        private readonly IOrganismPopulation _population;

        public OrganismPresentation(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Presentation;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            for (var i = 0; i < members.Count; i++) members[i].View.Present();
        }
    }
}
