using UnityEngine;

namespace SynapseWorld.Interaction.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Interaction Config", fileName = "InteractionConfig")]
    public sealed class InteractionConfig : ScriptableObject
    {
        [Tooltip("Nearest the free view comes to a surface, millimetres.")]
        [SerializeField, Min(0.1f)] private float _minDistance = 1.5f;
        [SerializeField, Min(10f)] private float _maxDistance = 650f;
        [Tooltip("Share of the distance (as a logarithm) one notch of the wheel covers from afar. Close to the subject it is a quarter of this.")]
        [SerializeField, Min(0.01f)] private float _zoomPerNotch = 0.2f;
        [SerializeField, Min(0.01f)] private float _smoothingSeconds = 0.09f;
        [SerializeField] private Vector3 _overviewPivot = new Vector3(0f, 38f, -6f);
        [SerializeField, Min(10f)] private float _overviewDistance = 360f;
        [SerializeField] private Vector2 _overviewAngles = new Vector2(24f, -18f);
        [SerializeField] private Shader _overlayShader;
        [SerializeField] private Shader _outlineShader;

        public float MinDistance => _minDistance;

        public float MaxDistance => _maxDistance;

        public float ZoomPerNotch => _zoomPerNotch;

        public float SmoothingSeconds => _smoothingSeconds;

        public Vector3 OverviewPivot => _overviewPivot;

        public float OverviewDistance => _overviewDistance;

        public Vector2 OverviewAngles => _overviewAngles;

        public Shader OverlayShader => _overlayShader;

        public Shader OutlineShader => _outlineShader;
    }
}
