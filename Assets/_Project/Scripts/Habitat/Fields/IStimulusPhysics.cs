using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal interface IStimulusPhysics
    {
        float Vibration(Vector3 position, bool submerged);

        float SoundVelocity();

        Vector3 Airflow(Vector3 position);

        bool BeamIrradiance(Vector3 position, out float irradiance, out Vector3 toSource);
    }
}
