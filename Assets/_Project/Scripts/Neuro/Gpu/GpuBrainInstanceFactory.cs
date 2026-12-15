using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Gpu
{
    internal sealed class GpuBrainInstanceFactory : IGpuBrainInstanceFactory
    {
        public IGpuBrainInstance Create(IGpuBrainHost host, int animal, IConnectome connectome) => new GpuBrainInstance(host, animal, connectome);
    }
}
