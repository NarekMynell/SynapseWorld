using System;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Gpu
{
    // Every whole-brain network of one connectome, on the graphics card.
    internal interface IGpuBrainCluster : IDisposable
    {
        bool IsSupported { get; }

        // Whether it is the one that runs the animals of this connectome.
        bool Runs(IConnectome connectome);

        bool TryAcquire(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network);

        void Release(INeuralNetwork network);

        // Steps its animals; see ISimulationStep and ISimulationLoad.
        void Advance(float seconds);

        float Lag { get; }
    }
}
