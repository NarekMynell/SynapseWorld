using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal interface IStimulusPhysics
    {
        float Vibration(Vector3 position, bool submerged);

        float SoundVelocity();

        Vector3 Airflow(Vector3 position);

        // Of the light beam where nothing is in its way, W/m².
        float BeamIrradiance(Vector3 position);
    }
}
