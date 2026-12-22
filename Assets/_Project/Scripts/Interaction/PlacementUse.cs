using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MessagePipe;
using SynapseWorld.Interaction.Messages;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SynapseWorld.Interaction
{
    internal sealed class PlacementUse : IPlacementUse, IPairing, IDisposable
    {
        private readonly IPlacement _placement;
        private readonly IPlacementPreview _preview;
        private readonly IOrganismSpawner _spawner;
        private readonly IMatchmaker _matchmaker;
        private readonly ISelection _selection;
        private readonly ICameraRig _rig;
        private readonly IPublisher<NoticeRaised> _notices;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();

        public PlacementUse(IPlacement placement, IPlacementPreview preview, IOrganismSpawner spawner, IMatchmaker matchmaker, ISelection selection, ICameraRig rig,
            IPublisher<NoticeRaised> notices)
        {
            _placement = placement;
            _preview = preview;
            _spawner = spawner;
            _matchmaker = matchmaker;
            _selection = selection;
            _rig = rig;
            _notices = notices;
        }

        public bool IsArmed => _placement.Armed != null;

        public bool IsDragging => _placement.Armed != null && _preview.Dragging;

        public void Show(ScenePick pick, bool overInterface)
        {
            var placed = Vector3.zero;
            var has = !overInterface && pick.HasSurface;
            _preview.Preview(has, has && _spawner.TryPlace(_placement.Armed, pick.Surface, out placed), placed);
        }

        public void Drop(ScenePick pick, bool overInterface)
        {
            var armed = _placement.Armed;
            var dragging = _preview.Dragging;
            if (overInterface || !pick.HasSurface)
            {
                if (dragging) _placement.Cancel();
                return;
            }

            if (!_spawner.TryPlace(armed, pick.Surface, out var placed))
            {
                _notices.Publish(new NoticeRaised(armed.Habitat == HabitatNeed.Seawater
                    ? $"{armed.CommonName}: lives in seawater, put it in the pool"
                    : $"{armed.CommonName}: lives on land, not in the pool", true));
                if (dragging) _placement.Cancel();
                return;
            }

            if (dragging || Keyboard.current == null || !Keyboard.current.shiftKey.isPressed) _placement.Cancel();
            AddAsync(armed, () => _spawner.SpawnAsync(armed, placed, null, null, _lifetime.Token)).Forget();
        }

        public SpeciesDefinition MateFor(IOrganism animal) => _matchmaker.MateFor(animal);

        public void BringMate(IOrganism animal)
        {
            var mate = _matchmaker.MateFor(animal);
            if (mate == null) return;
            if (_rig.Followed != animal) _rig.Follow(animal);
            AddAsync(mate, () => _matchmaker.BringAsync(animal, _lifetime.Token), false).Forget();
        }

        public void Cancel() => _placement.Cancel();

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private async UniTaskVoid AddAsync(SpeciesDefinition species, Func<UniTask<IOrganism>> add, bool select = true)
        {
            try
            {
                var adding = add();
                if (!adding.Status.IsCompleted()) _notices.Publish(new NoticeRaised($"Loading the nervous system of {species.ScientificName}", false));
                var organism = await adding;
                if (select) _selection.Select(organism);
            }
            catch (OperationCanceledException)
            {
            }
            catch (SpeciesFullException full)
            {
                _notices.Publish(new NoticeRaised(full.Message, true));
            }
            catch (Exception exception)
            {
                _notices.Publish(new NoticeRaised(exception.Message, true));
                Debug.LogException(exception);
            }
        }
    }
}
