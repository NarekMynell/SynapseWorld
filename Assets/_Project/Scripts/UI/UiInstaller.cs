using SynapseWorld.Core.DI;
using SynapseWorld.UI.Configs;
using SynapseWorld.UI.Views;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.UI
{
    public sealed class UiInstaller : ScopeInstaller
    {
        [SerializeField] private UiConfig _config;
        [SerializeField] private UiRoot _root;

        public override void Install(IContainerBuilder builder)
        {
            if (_config == null) throw new MissingReferenceException($"{name}: UI config is not assigned.");
            if (_root == null) throw new MissingReferenceException($"{name}: UI root is not assigned.");
            builder.RegisterInstance(_config);
            builder.RegisterComponent(_root).AsImplementedInterfaces();
            UiPresenters.Register(builder);
        }
    }
}
