using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro
{
    public interface INeuralNetworkFactory
    {
        INeuralNetwork CreateGraded(IConnectome connectome, GradedNetworkSettings settings);

        INeuralNetwork CreateSpiking(IConnectome connectome, SpikingNetworkSettings settings);

        // Whole-brain spiking network on the GPU, simulated together with every other animal of its connectome.
        bool TryCreateGpuSpiking(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network);

        void Release(INeuralNetwork network);
    }
}
