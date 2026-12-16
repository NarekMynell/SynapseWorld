using SynapseWorld.Organisms.Core;
using SynapseWorld.Simulation;

namespace SynapseWorld.Organisms.Worm
{
    // Tells each male which hermaphrodite is nearest to him. What he senses of her, and what comes of it, is up to his
    // sense organs and his nervous system.
    internal sealed class WormMeeting : ISimulationStep
    {
        private const float Farthest = 25f;

        private readonly IOrganismPopulation _population;

        public WormMeeting(IOrganismPopulation population) => _population = population;

        public SimulationPhase Phase => SimulationPhase.Environment;

        public void Advance(float seconds)
        {
            var members = _population.Members;
            for (var i = 0; i < members.Count; i++)
            {
                if (!(members[i].Model is ISuitor suitor)) continue;
                IMate nearest = null;
                var best = Farthest * Farthest;
                for (var j = 0; j < members.Count; j++)
                {
                    if (i == j || !(members[j].Model is IMate mate)) continue;
                    if (mate == suitor.Partner)
                    {
                        nearest = mate;
                        break;
                    }

                    var d = (members[j].Model.Position - suitor.Position).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    nearest = mate;
                }

                suitor.Court(nearest);
            }
        }
    }
}
