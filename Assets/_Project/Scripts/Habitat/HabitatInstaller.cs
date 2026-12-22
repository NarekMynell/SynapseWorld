using SynapseWorld.Core.DI;
using SynapseWorld.Habitat.Building;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Habitat.Fields;
using SynapseWorld.Habitat.Items;
using SynapseWorld.Habitat.Views;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Habitat
{
    public sealed class HabitatInstaller : ScopeInstaller
    {
        [SerializeField] private HabitatConfig _config;
        [SerializeField] private LightRigView _lightRig;
        [SerializeField] private Camera _camera;
        [SerializeField] private Transform _terrariumRoot;
        [SerializeField] private Transform _itemRoot;

        public override void Install(IContainerBuilder builder)
        {
            Require(_config, nameof(_config));
            Require(_lightRig, nameof(_lightRig));
            Require(_camera, nameof(_camera));
            Require(_terrariumRoot, nameof(_terrariumRoot));
            Require(_itemRoot, nameof(_itemRoot));

            builder.RegisterInstance(_config);
            builder.RegisterComponent(_lightRig).As<ILightRig>();
            builder.Register<HabitatLayout>(Lifetime.Singleton).As<IHabitatLayout>();
            builder.Register<ReliefMap>(Lifetime.Singleton).As<IReliefMap>();
            builder.Register<Surface>(Lifetime.Singleton).As<ISurface>();
            builder.Register<ClimateController>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<StimulusField>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AirField>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PheromoneField>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LightModel>(Lifetime.Singleton).As<ILightModel>();
            builder.Register<EnvironmentProbe>(Lifetime.Singleton).As<IEnvironmentProbe>();
            builder.Register<HabitatMaterials>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register(r => new KnownRest(_config.RestingPlaces), Lifetime.Singleton).As<IKnownRest>();
            builder.Register<HabitatPhysics>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LooseBodyFactory>(Lifetime.Singleton).As<ILooseBodyFactory>();
            builder.Register<PropHand>(Lifetime.Singleton).As<IPropHand>();
            builder.Register<HabitatProps>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<IHabitatItemFactory>(r => new HabitatItemFactory(r.Resolve<IHabitatMaterials>(), _itemRoot, r.Resolve<ILooseBodyFactory>(), r.Resolve<IHabitatPhysics>()), Lifetime.Singleton);
            builder.Register<HabitatItems>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register(r => new ScatterRenderer(_camera), Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register(r => new TerrariumFactory(_config, r.Resolve<IHabitatLayout>(), r.Resolve<IHabitatMaterials>(),
                r.Resolve<IInstancedScatter>(), r.Resolve<IHabitatItems>(), r.Resolve<IReliefMap>(), r.Resolve<IPropRegistry>(), r.Resolve<ILooseBodyFactory>(), r.Resolve<ISettling>(), _terrariumRoot),
                Lifetime.Singleton).AsImplementedInterfaces();
        }

        private void Require(Object value, string field)
        {
            if (value == null) throw new MissingReferenceException($"{name}: {field} is not assigned.");
        }
    }
}
