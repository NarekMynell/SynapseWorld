using SynapseWorld.Organisms.Configs;
using UnityEngine;
using UnityEngine.Rendering;

namespace SynapseWorld.App
{
    [CreateAssetMenu(menuName = "SynapseWorld/App Config", fileName = "AppConfig")]
    public sealed class AppConfig : ScriptableObject
    {
        [SerializeField] private StarterGroup[] _starters = System.Array.Empty<StarterGroup>();
        [SerializeField, Range(30, 240)] private int _targetFrameRate = 60;
        [SerializeField, Tooltip("Every pipeline the web player draws with, written down by a development build")] private GraphicsStateCollection _pipelines;

        public StarterGroup[] Starters => _starters;

        public int TargetFrameRate => _targetFrameRate;

        public GraphicsStateCollection Pipelines => _pipelines;

#if UNITY_EDITOR
        public void Configure(StarterGroup[] starters) => _starters = starters;
#endif
    }
}
