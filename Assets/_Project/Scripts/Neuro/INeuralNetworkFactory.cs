using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro
{
    public interface INeuralNetworkFactory
    {
        INeuralNetwork CreateGraded(Connectome connectome, GradedNetworkSettings settings);

        INeuralNetwork CreateSpiking(Connectome connectome, SpikingNetworkSettings settings);

        // Whole-brain spiking network on the GPU, simulated together with every other animal of its connectome.
        bool TryCreateGpuSpiking(Connectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network);

        void Release(INeuralNetwork network);
    }
}
