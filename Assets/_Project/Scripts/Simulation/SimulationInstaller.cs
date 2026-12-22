using SynapseWorld.Core.DI;
using SynapseWorld.Simulation.Configs;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Simulation
{
    public sealed class SimulationInstaller : ScopeInstaller
    {
        [SerializeField] private SimulationConfig _config;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: simulation config is not assigned.");
            builder.RegisterInstance(_config);
            builder.Register<ISimulationPace, SimulationPace>(Lifetime.Singleton);
            builder.RegisterEntryPoint<SimulationClock>().As<ISimulationClock, ISimulationControl>();
        }
    }
}
