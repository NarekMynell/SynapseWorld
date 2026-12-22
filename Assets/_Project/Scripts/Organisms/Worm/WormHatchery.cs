using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Organisms.Configs;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Organisms.Worm
{
    // What comes out of the eggs on the ground: a larva of the first stage where the egg lay, once the egg is old enough
    // and as long as the tank has room for another worm of its sex. An egg that is due while there is none waits.
    internal sealed class WormHatchery : ISimulationStep, IDisposable
    {
        private const float LookEverySeconds = 0.5f;
        // How long the eggs wait when the connectome of what is in them could not be read, s.
        private const float AgainSeconds = 30f;
        // Males among what her own sperm fathers, by an X chromosome lost, and among what a male's does (Hodgkin, Horvitz
        // & Brenner 1979).
        private const float MalesOfHerOwn = 0.002f;
        private const float MalesOfHis = 0.5f;

        private readonly IEggClutch _clutch;
        private readonly IOrganismNursery _nursery;
        private readonly SpeciesDefinition _hermaphrodite, _male;
        private readonly CancellationTokenSource _ended = new CancellationTokenSource();
        private float _unlooked;
        private bool _hatching;

        public WormHatchery(IEggClutch clutch, IOrganismNursery nursery, IOrganismSpawner spawner)
        {
            _clutch = clutch;
            _nursery = nursery;
            foreach (var species in spawner.Species)
            {
                if (species.Kind == SpeciesKind.Nematode) _hermaphrodite = species;
                else if (species.Kind == SpeciesKind.NematodeMale) _male = species;
            }
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public void Advance(float seconds)
        {
            _unlooked += seconds;
            if (_unlooked < LookEverySeconds) return;
            _unlooked = 0f;
            if (_hatching) return;
            var roomForHer = HasRoom(_hermaphrodite);
            var roomForHim = HasRoom(_male);
            if (!roomForHer && !roomForHim) return;
            for (var from = 0; _clutch.TryFindDue(WormLife.HatchHours * 3600f, from, out var place, out var egg); from = place + 1)
            {
                var male = IsMale(egg);
                if (!(male ? roomForHim : roomForHer)) continue;
                HatchAsync(egg, male ? _male : _hermaphrodite).Forget();
                return;
            }
        }

        public void Dispose()
        {
            _ended.Cancel();
            _ended.Dispose();
        }

        private bool HasRoom(SpeciesDefinition species) => species != null && _nursery.HasRoom(species);

        // Which sex an egg holds was settled when it was fertilised: it is drawn from where the egg lies, so that an egg
        // that has to wait is not drawn again.
        private static bool IsMale(LaidEgg egg) =>
            Mathf.Repeat(Mathf.Sin(egg.Position.x * 12.9898f + egg.Position.z * 78.233f) * 43758.547f, 1f) < (egg.IsSired ? MalesOfHis : MalesOfHerOwn);

        private async UniTaskVoid HatchAsync(LaidEgg egg, SpeciesDefinition species)
        {
            _hatching = true;
            try
            {
                await _nursery.HatchAsync(species, egg.Position, _ended.Token);
                _clutch.Remove(egg.Number);
            }
            catch (OperationCanceledException)
            {
            }
            catch (InvalidOperationException) when (!_nursery.HasRoom(species))
            {
                // The last place went to another animal while the connectome was read: the egg waits.
            }
            catch (Exception exception)
            {
                _unlooked = LookEverySeconds - AgainSeconds;
                Debug.LogException(exception);
            }
            finally
            {
                _hatching = false;
            }
        }
    }
}
