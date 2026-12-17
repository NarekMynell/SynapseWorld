using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Where worms leave the ascarosides they excrete: in the water of the ground beneath them.
    public interface IPheromoneRelease
    {
        void Release(Vector3 position, float attomoles);
    }
}
