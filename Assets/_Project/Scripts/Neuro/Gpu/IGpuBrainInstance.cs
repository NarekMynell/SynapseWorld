using SynapseWorld.Neuro.Logic;
using Unity.Collections;

namespace SynapseWorld.Neuro.Gpu
{
    internal interface IGpuBrainInstance : INeuralNetwork
    {
        int Animal { get; }

        void ReceiveCounts(NativeArray<uint> counts, int offset, int[] cells, int used, float duration);
    }
}
