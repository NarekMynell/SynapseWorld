using UnityEngine;

namespace SynapseWorld.Habitat
{
    // What a sensor at a point can measure.
    public interface IEnvironmentProbe
    {
        EnvironmentSample Sample(Vector3 position);

        // Concentration in parts per million (air) at the point.
        float Odor(Odorant odorant, Vector3 position);

        ContactTaste Taste(Vector3 position);

        LightSample Light(Vector3 position);
    }
}
