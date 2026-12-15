using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/UI Config", fileName = "UiConfig")]
    public sealed class UiConfig : ScriptableObject
    {
        [SerializeField] private StyleSheet _styles;
        [SerializeField, Min(1f)] private float _refreshHz = 12f;
        [SerializeField, Min(2f)] private float _traceSeconds = 12f;

        public StyleSheet Styles => _styles;

        public float RefreshHz => _refreshHz;

        public float TraceSeconds => _traceSeconds;
    }
}
