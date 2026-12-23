using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Gpu
{
    // The whole brains that run on the graphics card, whatever connectome each is of.
    internal interface IGpuBrains
    {
        bool TryAcquire(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network);

        void Release(INeuralNetwork network);
    }
}
