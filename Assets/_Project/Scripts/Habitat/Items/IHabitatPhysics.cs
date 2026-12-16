using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IHabitatPhysics
    {
        // How loose things grip each other and the soil.
        PhysicsMaterial Grip { get; }

        void Add(ILooseBody body);

        void Remove(ILooseBody body);

        bool TryFind(Collider collider, out ILooseBody body);

        // Lets gravity act on a thing that was held, and on whatever it touches.
        void Wake(ILooseBody body);

        // Something that may have held others up is gone from here.
        void WakeAround(Bounds bounds);
    }
}
