using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Gpu
{
    internal interface IGpuBrainInstanceFactory
    {
        IGpuBrainInstance Create(IGpuBrainHost host, int animal, IConnectome connectome);
    }
}
