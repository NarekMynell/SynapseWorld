using System;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SynapseWorld.Core.DI
{
    // The scope lists its installers and runs them in that order. Nothing depends on script execution order,
    // and the composition root shows all of its parts in one place.
    public class ModularLifetimeScope : LifetimeScope
    {
        [SerializeField] private ScopeInstaller[] _installers = Array.Empty<ScopeInstaller>();

        protected override void Configure(IContainerBuilder builder)
        {
            for (var i = 0; i < _installers.Length; i++)
            {
                var installer = _installers[i];
                if (installer == null) throw new InvalidOperationException($"{name}: installer slot {i} is empty.");

                installer.Install(builder);
            }
        }
    }
}
