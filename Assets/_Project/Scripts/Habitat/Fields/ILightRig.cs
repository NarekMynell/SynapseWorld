using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    public interface ILightRig
    {
        void SetLamp(Vector3 direction, Color color, float intensity);

        void SetAmbient(Color sky, Color equator, Color ground);
    }
}
