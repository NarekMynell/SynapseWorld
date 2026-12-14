using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal interface IOdorReleaseQueue
    {
        bool TryTake(out Odorant odorant, out Vector3 position, out float amount);
    }
}
