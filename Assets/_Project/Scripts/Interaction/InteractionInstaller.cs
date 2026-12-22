using SynapseWorld.Core.DI;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Configs;
using SynapseWorld.Organisms;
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
            builder.Register<Placement>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ScenePicker>(Lifetime.Singleton).As<IScenePicker>();
            builder.Register<ToolUse>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PlacementUse>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ICameraLens>(_ => new CameraLens(_camera, _volume), Lifetime.Singleton);
            builder.Register(r => new CameraRig(_config, _camera, r.Resolve<IOrganismRegistry>(), r.Resolve<IHabitatLayout>(), r.Resolve<ICameraLens>()), Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PictureResolution>(Lifetime.Singleton).As<IPictureResolution>();
            builder.RegisterEntryPoint<PictureFitting>();
            // The pointer decides whose the button is before the camera looks at it.
            builder.Register<PointerController>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<CameraInput>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<SelectionOutline>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ShadowReach>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<InteractionOverlay>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
