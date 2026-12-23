using SynapseWorld.Core.DI;
using SynapseWorld.Neuro.Configs;
using SynapseWorld.Neuro.Display;
using SynapseWorld.Neuro.Gpu;
using SynapseWorld.Neuro.Logic;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Neuro
{
    public sealed class NeuroInstaller : ScopeInstaller
    {
        [SerializeField] private NeuroConfig _config;
        [SerializeField] private Camera _camera;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: neuro config is not assigned.");
            if (_camera == null) throw new MissingReferenceException($"{name}: camera is not assigned.");
            builder.RegisterInstance(_config);
            builder.Register<IConnectomeFactory>(_ => new ConnectomeFactory(), Lifetime.Singleton);
            builder.Register<GpuBrainInstanceFactory>(Lifetime.Singleton).As<IGpuBrainInstanceFactory>();
            builder.Register<ConnectomeLibrary>(Lifetime.Singleton).As<IConnectomeLibrary>();
            builder.Register<GpuBrainClusterFactory>(Lifetime.Singleton).As<IGpuBrainClusterFactory>();
            builder.Register<GpuBrains>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<NeuralNetworkFactory>(Lifetime.Singleton).As<INeuralNetworkFactory>();
            builder.Register(_ => new NervousSystemRenderer(_config, _camera), Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
