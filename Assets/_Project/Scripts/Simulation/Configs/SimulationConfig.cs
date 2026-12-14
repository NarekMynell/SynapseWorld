using UnityEngine;

namespace SynapseWorld.Simulation.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Simulation Config", fileName = "SimulationConfig")]
    public sealed class SimulationConfig : ScriptableObject
    {
        [Tooltip("Longest real frame the clock follows; longer hitches are not caught up.")]
        [SerializeField, Min(0.005f)] private float _maxFrameSeconds = 0.05f;

        [Tooltip("Simulation work per frame above which the clock slows simulated time.")]
        [SerializeField, Min(1f)] private float _frameBudgetMilliseconds = 22f;

        [SerializeField, Range(0.02f, 1f)] private float _minimumThrottle = 0.05f;

        [SerializeField] private float[] _speeds = { 0.1f, 0.25f, 0.5f, 1f, 2f };

        public float MaxFrameSeconds => _maxFrameSeconds;

        public float FrameBudgetMilliseconds => _frameBudgetMilliseconds;

        public float MinimumThrottle => _minimumThrottle;

        public float[] Speeds => _speeds;
    }
}
