using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using MessagePipe;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Messages;
using SynapseWorld.Organisms;
using SynapseWorld.Organisms.Configs;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Turns pointer input over the scene into experiments: selecting and touching animals, placing substances, holding
    // a heat probe or a light beam, tapping the substrate, puffing air, removing things, and dropping new animals in.
    internal sealed class PointerController : ITickable, IDisposable
    {
        private const float DoubleClickSeconds = 0.3f;
        private const float PickRadiusPixels = 18f;

        private readonly ICameraRig _rig;
        private readonly IPointerBlocker _blocker;
        private readonly ISelection _selection;
        private readonly IToolbox _tools;
        private readonly IOrganismRegistry _registry;
        private readonly IOrganismSpawner _spawner;
        private readonly IHabitatItems _items;
        private readonly IStimulusControl _stimuli;
        private readonly IPublisher<NoticeRaised> _notices;
        private readonly IPlacement _placement;
        private readonly IPlacementPreview _preview;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly int _organismMask;
        private readonly int _sceneMask;
        private readonly int _surfaceMask;
        private float _lastClick;
        private bool _holding;

        public PointerController(ICameraRig rig, IPointerBlocker blocker, ISelection selection, IToolbox tools, IOrganismRegistry registry,
            IOrganismSpawner spawner, IHabitatItems items, IStimulusControl stimuli, IPublisher<NoticeRaised> notices, IPlacement placement, IPlacementPreview preview)
        {
            _rig = rig;
            _blocker = blocker;
            _selection = selection;
            _tools = tools;
            _registry = registry;
            _spawner = spawner;
            _items = items;
            _stimuli = stimuli;
            _notices = notices;
            _placement = placement;
            _preview = preview;
            _organismMask = LayerMask.GetMask(HabitatLayers.Organisms);
            _sceneMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Water);
            _surfaceMask = LayerMask.GetMask(HabitatLayers.Habitat);
        }

        public void Tick()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var position = mouse.position.ReadValue();
            var overInterface = _blocker.IsOverInterface(position);
            var ray = _rig.Camera.ScreenPointToRay(position);

            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) _placement.Cancel();
            if (_placement.Armed != null)
            {
                Place(mouse, ray, overInterface);
                return;
            }

            IOrganism hovered = null;
            var organismHit = default(RaycastHit);
            if (!overInterface && Physics.Raycast(ray, out organismHit, 5000f, _organismMask, QueryTriggerInteraction.Collide)) _registry.TryFind(organismHit.collider, out hovered);
            if (hovered == null && !overInterface) hovered = NearestOnScreen(position);
            _selection.Hover(hovered);

            var sceneHit = default(RaycastHit);
            var hasScene = !overInterface && Physics.Raycast(ray, out sceneHit, 5000f, _sceneMask, QueryTriggerInteraction.Collide);
            if (_holding) Hold(mouse, ray, hasScene, sceneHit);
            if (overInterface || !mouse.leftButton.wasPressedThisFrame) return;

            switch (_tools.Active)
            {
                case ToolKind.Select:
                    if (hovered != null)
                    {
                        var doubleClick = Time.unscaledTime - _lastClick < DoubleClickSeconds && _selection.Selected == hovered;
                        _selection.Select(hovered);
                        if (doubleClick) _rig.Follow(hovered);
                    }
                    else if (Time.unscaledTime - _lastClick < DoubleClickSeconds) _selection.Select(null);

                    _lastClick = Time.unscaledTime;
                    break;
                case ToolKind.Touch:
                    if (hovered is ITouchable touchable) touchable.Touch(organismHit.collider != null ? organismHit.point : hovered.Position, _tools.TouchForce);
                    else if (hasScene) _stimuli.Tap(sceneHit.point, _tools.TouchForce * 0.4f);
                    break;
                case ToolKind.Pipette:
                    if (_tools.Substance == null) break;
                    if (Physics.Raycast(ray, out var surface, 5000f, _surfaceMask, QueryTriggerInteraction.Ignore))
                    {
                        _items.Place(_tools.Substance, surface.point, surface.normal);
                        _notices.Publish(new NoticeRaised($"{_tools.Substance.DisplayName} placed", false));
                    }

                    break;
                case ToolKind.Heat:
                case ToolKind.Light:
                    _holding = true;
                    Hold(mouse, ray, hasScene, sceneHit);
                    break;
                case ToolKind.Tap:
                    if (hasScene) _stimuli.Tap(sceneHit.point, 1f);
                    break;
                case ToolKind.Air:
                    if (hasScene) _stimuli.AirPuff(sceneHit.point - ray.direction * 40f, ray.direction, 600f);
                    break;
                case ToolKind.Remove:
                    if (hovered != null) _spawner.Despawn(hovered);
                    else if (hasScene && _items.TryFind(sceneHit.point, 2f, out var item)) _items.Remove(item);
                    break;
            }
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        // Animals are millimetres long; at overview distance a pick radius on screen makes them selectable.
        private IOrganism NearestOnScreen(Vector2 screen)
        {
            IOrganism best = null;
            var bestDistance = PickRadiusPixels;
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                var point = _rig.Camera.WorldToScreenPoint(organisms[i].Position);
                if (point.z <= 0f) continue;
                var distance = Vector2.Distance(screen, point);
                if (distance >= bestDistance) continue;
                bestDistance = distance;
                best = organisms[i];
            }

            return best;
        }

        private void Hold(Mouse mouse, Ray ray, bool hasScene, RaycastHit hit)
        {
            if (!mouse.leftButton.isPressed)
            {
                _holding = false;
                _stimuli.SetHeatProbe(false, Vector3.zero, 0f);
                _stimuli.SetLightBeam(false, Vector3.zero, Vector3.down, 0f);
                return;
            }

            if (!hasScene) return;
            if (_tools.Active == ToolKind.Heat) _stimuli.SetHeatProbe(true, hit.point + hit.normal * 1.5f, _tools.ProbeTemperature);
            else if (_tools.Active == ToolKind.Light)
            {
                var origin = hit.point + new Vector3(-0.2f, 1f, 0.15f).normalized * 120f;
                _stimuli.SetLightBeam(true, origin, (hit.point - origin).normalized, _tools.BeamIrradiance);
            }
        }

        private void Place(Mouse mouse, Ray ray, bool overInterface)
        {
            var armed = _placement.Armed;
            var has = false;
            var valid = false;
            var placed = Vector3.zero;
            if (!overInterface && Physics.Raycast(ray, out var hit, 5000f, _sceneMask, QueryTriggerInteraction.Collide))
            {
                has = true;
                valid = _spawner.TryPlace(armed, hit.point, out placed);
            }

            _preview.Preview(has, valid, placed);
            var dragging = _preview.Dragging;
            var release = dragging ? mouse.leftButton.wasReleasedThisFrame : mouse.leftButton.wasPressedThisFrame && !overInterface;
            if (!release) return;
            if (!has || !valid)
            {
                if (has)
                {
                    _notices.Publish(new NoticeRaised(armed.Habitat == HabitatNeed.Seawater
                        ? $"{armed.ScientificName} larvae live in the seawater pool"
                        : $"{armed.ScientificName} needs land, not water", true));
                }

                if (dragging) _placement.Cancel();
                return;
            }

            if (dragging || Keyboard.current == null || !Keyboard.current.shiftKey.isPressed) _placement.Cancel();
            SpawnAsync(armed, placed, _lifetime.Token).Forget();
        }

        private async UniTaskVoid SpawnAsync(SpeciesDefinition species, Vector3 point, CancellationToken token)
        {
            try
            {
                _notices.Publish(new NoticeRaised($"Loading the {species.ScientificName} connectome", false));
                var organism = await _spawner.SpawnAsync(species, point, null, token);
                _selection.Select(organism);
                _notices.Publish(new NoticeRaised($"{organism.Label} added", false));
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                _notices.Publish(new NoticeRaised(exception.Message, true));
                Debug.LogException(exception);
            }
        }
    }
}
