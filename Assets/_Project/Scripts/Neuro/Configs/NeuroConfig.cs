using UnityEngine;

namespace SynapseWorld.Neuro.Configs
{
    [CreateAssetMenu(menuName = "SynapseWorld/Neuro Config", fileName = "NeuroConfig")]
    public sealed class NeuroConfig : ScriptableObject
    {
        [SerializeField] private ComputeShader _spikingBrain;
        [SerializeField] private Shader _cellsShader;
        [SerializeField] private Shader _neuritesShader;

        [Header("GPU brains")]
        [Tooltip("Animals simulated together on the GPU; each costs about 6 MB.")]
        [SerializeField, Range(1, 8)] private int _gpuCapacity = 8;
        [Tooltip("Integration step, seconds. Delay and refractory period are rounded to whole steps.")]
        [SerializeField, Range(0.0001f, 0.001f)] private float _gpuTimeStep = 0.00025f;
        [Tooltip("Upper bound of spikes held per integration window across all animals.")]
        [SerializeField, Min(1024)] private int _spikeCapacity = 262144;
        [SerializeField, Min(16)] private int _propagateGroups = 512;
        [Tooltip("Most integration steps dispatched in one frame; the clock slows down rather than exceed it.")]
        [SerializeField, Min(10)] private int _maxStepsPerFrame = 120;

        public ComputeShader SpikingBrain => _spikingBrain;

        public Shader CellsShader => _cellsShader;

        public Shader NeuritesShader => _neuritesShader;

        public int GpuCapacity => _gpuCapacity;

        public float GpuTimeStep => _gpuTimeStep;

        public int SpikeCapacity => _spikeCapacity;

        public int PropagateGroups => _propagateGroups;

        public int MaxStepsPerFrame => _maxStepsPerFrame;
    }
}
