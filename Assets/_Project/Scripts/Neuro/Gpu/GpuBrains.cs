using System;
using System.Collections.Generic;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Neuro.Gpu
{
    // One cluster for each connectome that has an animal: the female fly's brain, the male's. A cluster keeps its
    // connections on the graphics card once it has them, so it stays when its last animal is gone.
    internal sealed class GpuBrains : IGpuBrains, ISimulationStep, ISimulationLoad, IDisposable
    {
        private readonly IGpuBrainClusterFactory _factory;
        private readonly List<IGpuBrainCluster> _clusters = new List<IGpuBrainCluster>();

        public GpuBrains(IGpuBrainClusterFactory factory) => _factory = factory;

        public SimulationPhase Phase => SimulationPhase.Neural;

        public float Lag
        {
            get
            {
                var lag = 1f;
                foreach (var cluster in _clusters) lag = Mathf.Max(lag, cluster.Lag);
                return lag;
            }
        }

        public bool TryAcquire(IConnectome connectome, SpikingNetworkSettings settings, out INeuralNetwork network)
        {
            foreach (var cluster in _clusters) if (cluster.Runs(connectome)) return cluster.TryAcquire(connectome, settings, out network);
            var made = _factory.Create();
            if (made.IsSupported && made.TryAcquire(connectome, settings, out network))
            {
                _clusters.Add(made);
                return true;
            }

            made.Dispose();
            network = null;
            return false;
        }

        public void Release(INeuralNetwork network)
        {
            foreach (var cluster in _clusters) cluster.Release(network);
        }

        public void Advance(float seconds)
        {
            foreach (var cluster in _clusters) cluster.Advance(seconds);
        }

        public void Dispose()
        {
            foreach (var cluster in _clusters) cluster.Dispose();
            _clusters.Clear();
        }
    }
}
