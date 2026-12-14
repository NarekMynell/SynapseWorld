using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Building
{
    internal interface IHabitatMaterials
    {
        Material Surface(SurfaceKind kind);

        Material Water { get; }

        Material Glass { get; }

        Material Frame { get; }

        Material ForSubstance(SubstanceDefinition substance, bool secondary);
    }
}
