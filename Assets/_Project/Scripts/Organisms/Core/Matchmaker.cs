using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Neuro;
using SynapseWorld.Organisms.Configs;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class Matchmaker : IMatchmaker
    {
        private readonly IOrganismSpawner _spawner;
        private readonly IOrganismRegistry _registry;
        private readonly IConnectomeLibrary _connectomes;

        public Matchmaker(IOrganismSpawner spawner, IOrganismRegistry registry, IConnectomeLibrary connectomes)
        {
            _spawner = spawner;
            _registry = registry;
            _connectomes = connectomes;
        }

        public SpeciesDefinition MateFor(IOrganism animal)
        {
            var mate = Pairable(animal) != null ? animal.Species.Mate : null;
            return mate != null && _registry.Count(mate) < mate.MaxCount ? mate : null;
        }

        public async UniTask<IOrganism> BringAsync(IOrganism animal, CancellationToken cancellationToken)
        {
            var mate = MateFor(animal);
            if (mate == null) throw new InvalidOperationException($"There is no mate to bring to {animal.Label}.");
            // The animal walks on while the nervous system of its mate is being loaded, so the place is chosen afterwards.
            await _connectomes.LoadAsync(mate.ConnectomeFile, null, cancellationToken);
            if (!IsHere(animal)) throw new InvalidOperationException($"{animal.Label} is gone.");
            var (position, heading) = Pairable(animal).PlaceFor(mate, false);
            if (!_spawner.TryPlaceBeside(mate, position, out var placed))
            {
                (position, heading) = Pairable(animal).PlaceFor(mate, true);
                if (!_spawner.TryPlaceBeside(mate, position, out placed)) throw new InvalidOperationException($"There is no room beside {animal.Label}.");
            }

            return await _spawner.SpawnAsync(mate, placed, heading, null, cancellationToken);
        }

        private static IPairable Pairable(IOrganism animal) => (animal as ILivingOrganism)?.Model as IPairable;

        private bool IsHere(IOrganism animal)
        {
            var all = _registry.Organisms;
            for (var i = 0; i < all.Count; i++) if (all[i] == animal) return true;
            return false;
        }
    }
}
