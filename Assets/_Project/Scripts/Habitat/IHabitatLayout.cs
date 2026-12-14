using UnityEngine;

namespace SynapseWorld.Habitat
{
    public interface IHabitatLayout
    {
        // Interior of the tank, millimetres.
        Bounds Interior { get; }

        Vector3 PoolCentre { get; }

        Vector2 PoolRadii { get; }

        float WaterLevel { get; }

        float GroundHeight(float x, float z);

        bool IsSubmerged(Vector3 position);

        bool IsInPool(float x, float z);
    }
}
