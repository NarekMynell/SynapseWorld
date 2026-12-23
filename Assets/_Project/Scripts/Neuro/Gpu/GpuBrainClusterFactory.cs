using SynapseWorld.Neuro.Configs;

namespace SynapseWorld.Neuro.Gpu
{
    internal sealed class GpuBrainClusterFactory : IGpuBrainClusterFactory
    {
        private readonly NeuroConfig _config;
        private readonly IGpuBrainInstanceFactory _instances;

        public GpuBrainClusterFactory(NeuroConfig config, IGpuBrainInstanceFactory instances)
        {
            _config = config;
            _instances = instances;
        }

        public IGpuBrainCluster Create() => new GpuBrainCluster(_config, _instances);
    }
}
