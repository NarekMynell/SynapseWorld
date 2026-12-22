using System.Collections.Generic;
using SynapseWorld.Neuro.Gpu;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro
{
    internal sealed class NeuralNetworkFactory : INeuralNetworkFactory
    {
        private readonly IGpuBrainCluster _gpu;
        private readonly List<IGradedWiring> _wirings = new List<IGradedWiring>();

        public NeuralNetworkFactory(IGpuBrainCluster gpu) => _gpu = gpu;

        public INeuralNetwork CreateGraded(IConnectome connectome, GradedNetworkSettings settings) =>
            new GradedNetwork(WiringOf(connectome, settings), settings);

        public INeuralNetwork CreateSpiking(IConnectome connectome, SpikingNetworkSettings settings) => new SpikingNetwork(connectome, settings);

        public bool TryCreateGpuSpiking(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network) =>
            _gpu.TryAcquire(connectome, settings, out network);

        public void Release(INeuralNetwork network) => _gpu.Release(network);

        // Every animal of a connectome reads the same wiring, which takes far longer to work out than the rest of it.
        private IGradedWiring WiringOf(IConnectome connectome, GradedNetworkSettings settings)
        {
            foreach (var known in _wirings)
                if (known.Connectome == connectome && known.Suits(settings)) return known;
            var wiring = new GradedWiring(connectome, settings);
            _wirings.Add(wiring);
            return wiring;
        }
    }
}
