using UnityEngine;

namespace SynapseWorld.Interaction.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Interaction Config", fileName = "InteractionConfig")]
    public sealed class InteractionConfig : ScriptableObject
    {
        [SerializeField, Min(0.1f)] private float _minDistance = 0.5f;
        [SerializeField, Min(10f)] private float _maxDistance = 650f;
        [SerializeField, Min(0.01f)] private float _orbitDegreesPerPixel = 0.22f;
        [SerializeField, Min(0.0001f)] private float _zoomPerScrollUnit = 0.0014f;
        [SerializeField, Min(0.01f)] private float _smoothingSeconds = 0.09f;
        [SerializeField] private Vector3 _overviewPivot = new Vector3(0f, 38f, -6f);
        [SerializeField, Min(10f)] private float _overviewDistance = 360f;
        [SerializeField] private Vector2 _overviewAngles = new Vector2(24f, -18f);
        [SerializeField] private Shader _overlayShader;

        public float MinDistance => _minDistance;

        public float MaxDistance => _maxDistance;

        public float OrbitDegreesPerPixel => _orbitDegreesPerPixel;

        public float ZoomPerScrollUnit => _zoomPerScrollUnit;

        public float SmoothingSeconds => _smoothingSeconds;

        public Vector3 OverviewPivot => _overviewPivot;

        public float OverviewDistance => _overviewDistance;

        public Vector2 OverviewAngles => _overviewAngles;

        public Shader OverlayShader => _overlayShader;
    }
}
