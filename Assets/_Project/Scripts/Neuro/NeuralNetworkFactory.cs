using SynapseWorld.Neuro.Gpu;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro
{
    internal sealed class NeuralNetworkFactory : INeuralNetworkFactory
    {
        private readonly IGpuBrainCluster _gpu;

        public NeuralNetworkFactory(IGpuBrainCluster gpu) => _gpu = gpu;

        public INeuralNetwork CreateGraded(IConnectome connectome, GradedNetworkSettings settings) => new GradedNetwork(connectome, settings);

        public INeuralNetwork CreateSpiking(IConnectome connectome, SpikingNetworkSettings settings) => new SpikingNetwork(connectome, settings);

        public bool TryCreateGpuSpiking(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network) =>
            _gpu.TryAcquire(connectome, settings, out network);

        public void Release(INeuralNetwork network) => _gpu.Release(network);
    }
}
