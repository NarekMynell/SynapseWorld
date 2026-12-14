using SynapseWorld.Habitat.Fields;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.Habitat.Views
{
    [DisallowMultipleComponent]
    public sealed class LightRigView : MonoBehaviour, ILightRig
    {
        [SerializeField] private Light _lamp;

        private Color _sky = Color.clear;

        public void SetLamp(Vector3 direction, Color color, float intensity)
        {
            _lamp.transform.rotation = Quaternion.LookRotation(direction, Vector3.forward);
            _lamp.color = color;
            _lamp.intensity = intensity;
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

        private void OnValidate()
        {
            if (_lamp == null) Debug.LogError($"{name}: lamp light is not assigned.", this);
        }
    }
}
