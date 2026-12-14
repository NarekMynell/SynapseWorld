using UnityEngine;

namespace SynapseWorld.Habitat
{
    // Experimenter's stimuli: mechanical, acoustic, thermal, optical and chemical.
    public interface IStimulusControl
    {
        void Tap(Vector3 position, float strength);

        void SetTone(float frequency, float decibels, bool playing);

        void SetHeatProbe(bool active, Vector3 position, float temperature);

        void SetLightBeam(bool active, Vector3 origin, Vector3 direction, float irradiance);

        void AirPuff(Vector3 origin, Vector3 direction, float speed);

        void ReleaseOdor(Odorant odorant, Vector3 position, float amount);
    }
}
