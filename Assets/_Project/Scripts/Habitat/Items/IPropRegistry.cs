using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IPropRegistry
    {
        // How loose things grip: stone and wood on soil, not rubber.
        PhysicsMaterial Grip { get; }

        void Register(Collider collider, IHabitatProp prop);

        void Unregister(Collider collider);

        // A thing was let go and is falling or rolling; it is followed until it settles.
        void Moving(IMovingProp prop);
    }
}
