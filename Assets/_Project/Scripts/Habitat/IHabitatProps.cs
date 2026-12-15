using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat
{
    public interface IHabitatProps
    {
        // Every loose thing in the tank.
        IReadOnlyList<IHabitatProp> All { get; }

        bool TryFind(Collider collider, out IHabitatProp prop);
    }
}
