using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // Bringing an animal into the tank as it leaves the egg.
    internal interface IOrganismNursery
    {
        bool HasRoom(SpeciesDefinition species);

        UniTask<IOrganism> HatchAsync(SpeciesDefinition species, Vector3 position, CancellationToken cancellationToken);
    }
}
