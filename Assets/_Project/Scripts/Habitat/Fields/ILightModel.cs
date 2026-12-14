using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal interface ILightModel
    {
        LightSample Sample(Vector3 position);

        // Lamp output 0..1 after the day-night cycle.
        float Daylight { get; }
    }
}
