using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IPropRegistry
    {
        void Register(Collider collider, IHabitatProp prop);

        void Unregister(Collider collider);
    }
}
