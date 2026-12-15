using System.Collections.Generic;

namespace SynapseWorld.Organisms.Core
{
    internal interface IOrganismPopulation
    {
        IReadOnlyList<ILivingOrganism> Members { get; }
    }
}
