using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Habitat;
using SynapseWorld.Neuro;
using SynapseWorld.Organisms.Configs;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    internal sealed class Matchmaker : IMatchmaker
    {
        private readonly IOrganismSpawner _spawner;
        private readonly IOrganismRegistry _registry;
        private readonly IConnectomeLibrary _connectomes;
        private readonly ISurface _surface;
        // How far above the place the ground is looked for, and how far the ground there may lie from the animal's own
        // level for the two to be on the same footing, mm.
        private const float Reach = 1.2f;

        public Matchmaker(IOrganismSpawner spawner, IOrganismRegistry registry, IConnectomeLibrary connectomes, ISurface surface)
        {
            _surface = surface;
            _spawner = spawner;
            _registry = registry;
            _connectomes = connectomes;
        }

        public SpeciesDefinition MateFor(IOrganism animal)
        {
            var mate = Pairable(animal) is { Pairs: true } ? animal.Species.Mate : null;
            return mate != null && _registry.Count(mate) < mate.MaxCount ? mate : null;
        }

        public async UniTask<IOrganism> BringAsync(IOrganism animal, CancellationToken cancellationToken)
        {
            var mate = MateFor(animal);
            if (mate == null) throw new InvalidOperationException($"There is no mate to bring to {animal.Label}.");
            // The animal walks on while the nervous system of its mate is being loaded, so the place is chosen afterwards.
            await _connectomes.LoadAsync(mate.ConnectomeFile, null, cancellationToken);
            if (!IsHere(animal)) throw new InvalidOperationException($"{animal.Label} is gone.");
            // On the flank where the ground is at the animal's own level, under whatever hangs over the two; when it is
            // on neither, on the first flank wherever the ground is.
            var (position, heading) = Pairable(animal).PlaceFor(mate, false);
            if (!Level(mate, ref position))
            {
                var (other, facing) = Pairable(animal).PlaceFor(mate, true);
                if (Level(mate, ref other)) (position, heading) = (other, facing);
                else if (!_spawner.TryPlace(mate, position, out position)) throw new InvalidOperationException($"There is no room beside {animal.Label}.");
            }

            return await _spawner.SpawnAsync(mate, position, heading, null, cancellationToken);
        }

        // Whether an animal can be set down at a place on ground that is level with the place; puts the place on that ground.
        private bool Level(SpeciesDefinition species, ref Vector3 place)
        {
            if (!_spawner.TryPlace(species, place, out _)) return false;
            var ground = _surface.Ground(place, Reach);
            if (Mathf.Abs(ground - place.y) > Reach) return false;
            place.y = ground;
            return true;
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
