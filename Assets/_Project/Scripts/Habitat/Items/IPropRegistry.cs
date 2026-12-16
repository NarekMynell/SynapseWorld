using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IPropRegistry
    {
        void Register(Collider[] shape, IHabitatProp prop);

        void Unregister(Collider[] shape, IHabitatProp prop);
    }
}
