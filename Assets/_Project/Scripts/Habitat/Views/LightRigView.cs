using SynapseWorld.Habitat.Fields;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Views
{
    [DisallowMultipleComponent]
    public sealed class LightRigView : MonoBehaviour, ILightRig
    {
        private static readonly int BeamId = Shader.PropertyToID("_SW_Beam");
        private static readonly int BeamColourId = Shader.PropertyToID("_SW_BeamColour");

        [SerializeField] private Light _lamp;

        private Color _sky = Color.clear;

        public void SetLamp(Vector3 direction, Color color, float intensity)
        {
            _lamp.transform.rotation = Quaternion.LookRotation(direction, Vector3.forward);
            _lamp.color = color;
            _lamp.intensity = intensity;
        }

        public void SetBeam(Vector3 target, float radius, Color color, float intensity)
        {
            Shader.SetGlobalVector(BeamId, new Vector4(target.x, target.y, target.z, 1f / (radius * radius)));
            Shader.SetGlobalVector(BeamColourId, color.linear * intensity);
        }

        public void SetAmbient(Color sky, Color equator, Color ground)
        {
            if (Mathf.Abs(sky.r - _sky.r) + Mathf.Abs(sky.g - _sky.g) + Mathf.Abs(sky.b - _sky.b) < 0.01f) return;
            _sky = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            DynamicGI.UpdateEnvironment();
        }
    }
}
