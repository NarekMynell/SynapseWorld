using System.Collections.Generic;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat
{
    public interface IHabitatItems
    {
        IReadOnlyList<IHabitatItem> Items { get; }

        IReadOnlyList<SubstanceDefinition> Catalog { get; }

        IHabitatItem Place(SubstanceDefinition substance, Vector3 position, Vector3 normal);

        void Remove(IHabitatItem item);

        bool TryFind(Vector3 position, float radius, out IHabitatItem item);
    }
}
