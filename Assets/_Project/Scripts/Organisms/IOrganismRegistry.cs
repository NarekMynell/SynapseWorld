using System.Collections.Generic;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms
{
    public interface IOrganismRegistry
    {
        IReadOnlyList<IOrganism> Organisms { get; }

        int Count(SpeciesDefinition species);

        bool TryFind(Collider collider, out IOrganism organism);
    }
}
