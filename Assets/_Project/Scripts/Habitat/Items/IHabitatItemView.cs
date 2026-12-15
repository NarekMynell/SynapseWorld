using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    public interface IHabitatItemView
    {
        IHabitatItem Item { get; }

        void Bind(IHabitatItem item);

        void ShowAmount(float amount);

        Collider[] Colliders { get; }

        void Place(Vector3 position, Vector3 normal);

        void SetCarried(bool carried);

        void Dispose();
    }
}
