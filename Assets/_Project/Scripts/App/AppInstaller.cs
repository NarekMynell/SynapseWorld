using MessagePipe;
using SynapseWorld.Core.DI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.App
{
    // The single scene's composition root: message broker and the start-up flow. Domain installers register the rest.
    public sealed class AppInstaller : ScopeInstaller
    {
        [SerializeField] private AppConfig _config;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: app config is not assigned.");
            builder.RegisterMessagePipe();
            builder.RegisterInstance(_config);
            builder.RegisterEntryPoint<DeviceProfile>();
            builder.Register<PipelineWarmup>(Lifetime.Singleton).As<IPipelineWarmup>();
            if (Debug.isDebugBuild && !Application.isEditor) builder.RegisterEntryPoint<PipelineTrace>();
            builder.RegisterEntryPoint<AppEntryPoint>();
        }
    }
}
