using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.App
{
    [CreateAssetMenu(menuName = "SynapseWorld/App Config", fileName = "AppConfig")]
    public sealed class AppConfig : ScriptableObject
    {
        [SerializeField] private StarterGroup[] _starters = System.Array.Empty<StarterGroup>();
        [SerializeField, Range(30, 240)] private int _targetFrameRate = 60;

        public StarterGroup[] Starters => _starters;

        public int TargetFrameRate => _targetFrameRate;

#if UNITY_EDITOR
        public void Configure(StarterGroup[] starters) => _starters = starters;
#endif
    }
}
