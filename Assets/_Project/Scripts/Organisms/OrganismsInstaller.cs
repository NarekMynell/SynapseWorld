using SynapseWorld.Core.DI;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Fly;
using SynapseWorld.Organisms.Worm;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Organisms
{
    public sealed class OrganismsInstaller : ScopeInstaller
    {
        [SerializeField] private OrganismsConfig _config;
        [SerializeField] private Transform _organismRoot;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: organisms config is not assigned.");
            if (_organismRoot == null) throw new MissingReferenceException($"{name}: organism root is not assigned.");
            builder.RegisterInstance(_config);
            builder.Register<OrganismMaterials>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register(r => new OrganismViewFactory(_config, r.Resolve<IOrganismMaterials>(), _organismRoot), Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<OrganismFactory>(Lifetime.Singleton).As<IOrganismFactory>();
            builder.Register<OrganismSpawner>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<OrganismContact>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<WormEggs>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<WormHatchery>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<IWormFactory>(r => new WormFactory(new WormHabitat(r.Resolve<IEnvironmentProbe>(), r.Resolve<IPheromoneRelease>(), r.Resolve<IOdorRelease>(),
                r.Resolve<IHabitatLayout>(), r.Resolve<IHabitatItems>(), r.Resolve<ISurface>(), r.Resolve<IMovingThings>(), r.Resolve<IEggGround>())), Lifetime.Singleton);
            builder.Register<FlyCompany>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<FlyEggs>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<FlyFactory>(Lifetime.Singleton).As<IFlyFactory>();
            builder.Register<Ageing>(Lifetime.Singleton).As<IAgeing>();
            builder.Register<WormMechanics>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<Matchmaker>(Lifetime.Singleton).As<IMatchmaker>();
            builder.Register<OrganismSensing>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<OrganismNeural>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<OrganismMotion>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<OrganismPresentation>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
