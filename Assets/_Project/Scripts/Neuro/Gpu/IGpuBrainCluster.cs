using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Gpu
{
    internal interface IGpuBrainCluster
    {
        bool IsSupported { get; }

        bool TryAcquire(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network);

        void Release(INeuralNetwork network);
    }
}
