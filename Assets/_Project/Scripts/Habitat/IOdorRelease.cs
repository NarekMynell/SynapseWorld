using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Letting a volatile off into the air at a place.
    public interface IOdorRelease
    {
        void Release(Odorant odorant, Vector3 position, float amount);
    }
}
