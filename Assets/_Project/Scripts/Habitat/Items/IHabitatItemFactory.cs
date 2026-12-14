using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IHabitatItemFactory
    {
        IHabitatItemView Create(SubstanceDefinition substance, Vector3 position, Vector3 normal);
    }
}
