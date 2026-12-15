using UnityEngine;

namespace SynapseWorld.Habitat
{
    public interface IHabitatProps
    {
        bool TryFind(Collider collider, out IHabitatProp prop);
    }
}
