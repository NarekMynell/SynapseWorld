using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    public interface ILightRig
    {
        void SetLamp(Vector3 direction, Color color, float intensity);

        // Beside the lamp and parallel to its light; no intensity, no beam.
        void SetBeam(Vector3 target, float radius, Color color, float intensity);

        void SetAmbient(Color sky, Color equator, Color ground);
    }
}
