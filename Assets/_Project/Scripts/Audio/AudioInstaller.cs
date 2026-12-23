using SynapseWorld.Audio.Configs;
using SynapseWorld.Core.DI;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Audio
{
    public sealed class AudioInstaller : ScopeInstaller
    {
        [SerializeField] private AudioConfig _config;
        [SerializeField] private Transform _root;
        [SerializeField] private Camera _listener;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: audio config is not assigned.");
            if (_root == null || _listener == null) throw new MissingReferenceException($"{name}: audio root or listener is not assigned.");
            builder.RegisterInstance(_config);
            builder.Register<IAudioSourceFactory>(_ => new AudioSourceFactory(_root), Lifetime.Singleton);
            builder.Register(r => new Soundscape(_config, r.Resolve<IAudioSourceFactory>(), r.Resolve<SynapseWorld.Habitat.IHabitatLayout>(),
                r.Resolve<SynapseWorld.Habitat.IStimulusReadout>(), r.Resolve<SynapseWorld.Organisms.IOrganismRegistry>(), r.Resolve<SynapseWorld.Organisms.Fly.IFlySongs>(),
                r.Resolve<MessagePipe.ISubscriber<SynapseWorld.Habitat.Messages.HabitatTapped>>(), _listener), Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
