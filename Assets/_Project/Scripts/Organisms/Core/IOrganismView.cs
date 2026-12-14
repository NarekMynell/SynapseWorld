using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    public interface IOrganismView
    {
        Collider Collider { get; }

        void Present();

        void Dispose();
    }
}
