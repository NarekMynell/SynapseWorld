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

        UniTask<IOrganism> SpawnAsync(SpeciesDefinition species, Vector3 position, IProgress<float> progress, CancellationToken cancellationToken);

        void Despawn(IOrganism organism);
    }
}
