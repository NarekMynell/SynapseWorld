using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal interface IHabitatItemView
    {
        IHabitatItem Item { get; }

        void Bind(IHabitatItem item);

        void ShowAmount(float amount);

        Collider[] Colliders { get; }

        // Where the item is now: it moves when it is a rigid body.
        Vector3 Position { get; }

        // Gives the item weight: from now on, put down, it falls and rolls.
        void MakeRigid(IRigidPropFactory factory);

        void Place(Vector3 position, Vector3 normal);

        void SetCarried(bool carried);

        void Dispose();
    }
}
