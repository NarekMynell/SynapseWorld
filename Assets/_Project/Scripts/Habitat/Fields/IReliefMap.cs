using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Small solid things that lie on the ground and are drawn in bulk without colliders.
    internal interface IReliefMap
    {
        // A rounded bump: centre, horizontal radius and vertical half-height, millimetres.
        void Add(Vector3 centre, float radius, float halfHeight);

        // Highest bump top over the point, or `ground` when nothing rises above it.
        float Top(float x, float z, float ground);

        void Clear();
    }
}
