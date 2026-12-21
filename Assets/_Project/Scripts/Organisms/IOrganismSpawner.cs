using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms
{
    public interface IOrganismSpawner
    {
        IReadOnlyList<SpeciesDefinition> Species { get; }

        // Where an animal dropped at the point would actually live, or false when the habitat is wrong for it.
        bool TryPlace(SpeciesDefinition species, Vector3 point, out Vector3 placed);

        // The same for a place beside an animal that is there already: on the ground it stands on, not on whatever
        // hangs over it, and not where that ground is at another height.
        bool TryPlaceBeside(SpeciesDefinition species, Vector3 point, out Vector3 placed);

        // Without a heading an animal faces whichever way it lands; swimmers turn as they please.
        UniTask<IOrganism> SpawnAsync(SpeciesDefinition species, Vector3 position, Vector3? heading, IProgress<float> progress, CancellationToken cancellationToken);

        void Despawn(IOrganism organism);
    }
}
