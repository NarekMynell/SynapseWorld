using SynapseWorld.Core.DI;
using SynapseWorld.Interaction.Configs;
using UnityEngine;
using UnityEngine.Rendering;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    public sealed class InteractionInstaller : ScopeInstaller
    {
        [SerializeField] private InteractionConfig _config;
        [SerializeField] private Camera _camera;
        [SerializeField] private Volume _volume;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: interaction config is not assigned.");
            if (_camera == null) throw new MissingReferenceException($"{name}: camera is not assigned.");
            builder.RegisterInstance(_config);
            builder.Register<Toolbox>(Lifetime.Singleton).As<IToolbox>();
            builder.Register<Selection>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register(r => new CameraRig(_config, _camera, _volume, r.Resolve<IPointerBlocker>(), r.Resolve<ISelection>(), r.Resolve<IToolbox>(), r.Resolve<IPlacement>()), Lifetime.Singleton)
                .AsImplementedInterfaces();
            builder.Register<Placement>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PointerController>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<InteractionOverlay>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
