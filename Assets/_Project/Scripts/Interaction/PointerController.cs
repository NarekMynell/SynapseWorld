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
    // Turns pointer input over the scene into experiments: selecting and touching animals, carrying loose things to
    // a new place, placing substances, holding a heat probe or a light beam, tapping the substrate, puffing air,
    // removing things, and dropping new animals in.
    internal sealed class PointerController : ITickable, IDisposable
    {
        private const float DoubleClickSeconds = 0.3f;
        private const float PickRadiusPixels = 18f;
        private const float PropPickPixels = 12f;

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
        private readonly IHabitatProps _props;
        private readonly IPropGrab _grab;
        private readonly IPropGrabControl _grabControl;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly int _organismMask;
        private readonly int _sceneMask;
        private readonly int _surfaceMask;
        private float _lastClick;
        private bool _holding;
        private Vector2 _carryPress;
        private bool _carryMoved;

        public PointerController(ICameraRig rig, IPointerBlocker blocker, ISelection selection, IToolbox tools, IOrganismRegistry registry,
            IOrganismSpawner spawner, IHabitatItems items, IStimulusControl stimuli, IPublisher<NoticeRaised> notices, IPlacement placement, IPlacementPreview preview,
            IHabitatProps props, IPropGrab grab, IPropGrabControl grabControl)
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
            _props = props;
            _grab = grab;
            _grabControl = grabControl;
            _organismMask = LayerMask.GetMask(HabitatLayers.Organisms);
            _sceneMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Water);
            _surfaceMask = LayerMask.GetMask(HabitatLayers.Habitat);
        }

        public void Tick()
        {
            var mouse = Pointer.current;
            if (mouse == null) return;
            var position = mouse.position.ReadValue();
            var overInterface = _blocker.IsOverInterface(position);
            var ray = _rig.Camera.ScreenPointToRay(position);

            // A second finger makes the first part of a pinch, not a click, a tool or a carry.
            if (TouchCount() >= 2)
            {
                if (_grab.Held != null) Drop(_grab.Held);
                _holding = false;
                return;
            }

            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                _placement.Cancel();
                _rig.StopFollowing();
            }

            if (keyboard != null && (keyboard.deleteKey.wasPressedThisFrame || keyboard.backspaceKey.wasPressedThisFrame) && _selection.Selected != null)
            {
                Remove(_selection.Selected);
            }

            if (_grab.Held != null)
            {
                Carry(mouse, ray);
                return;
            }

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

            // Loose things can be picked up with the pointer tool; the nearest solid surface decides what it is on.
            IHabitatProp loose = null;
            var grabbing = _tools.Active == ToolKind.Select || _tools.Active == ToolKind.Remove;
            if (grabbing && hovered == null && !overInterface && Physics.Raycast(ray, out var solid, 5000f, _surfaceMask, QueryTriggerInteraction.Ignore))
            {
                _props.TryFind(solid.collider, out loose);
            }

            // Small things are a few pixels across: the one nearest the pointer is the one meant.
            if (grabbing && hovered == null && loose == null && !overInterface) loose = NearestProp(ray);

            _grabControl.Hover(loose);
            if (_holding) Hold(mouse, ray, hasScene, sceneHit);
            if (overInterface || !mouse.press.wasPressedThisFrame) return;

            switch (_tools.Active)
            {
                case ToolKind.Select:
                    var again = Time.unscaledTime - _lastClick < DoubleClickSeconds;
                    if (hovered != null)
                    {
                        var doubleClick = again && _selection.Selected == hovered;
                        _selection.Select(hovered);
                        _rig.Attend(hovered);
                        if (doubleClick) _rig.Follow(hovered);
                    }
                    else if (loose != null)
                    {
                        _grabControl.Hold(loose);
                        loose.SetCarried(true);
                        _carryPress = position;
                        _carryMoved = false;
                    }
                    else if (again && hasScene)
                    {
                        // A double click on the ground flies there.
                        _selection.Select(null);
                        _rig.Focus(sceneHit.point, Mathf.Max(_rig.Distance * 0.4f, 2f));
                    }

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
                    if (hovered != null) Remove(hovered);
                    else if (loose is IHabitatItem looseItem) _items.Remove(looseItem);
                    else if (hasScene && _items.TryFind(sceneHit.point, 2f, out var item)) _items.Remove(item);
                    break;
            }
        }

        public void Dispose()
        {
            _lifetime.Cancel();
            _lifetime.Dispose();
        }

        private void Remove(IOrganism organism)
        {
            var label = organism.Label;
            _spawner.Despawn(organism);
            _notices.Publish(new NoticeRaised($"{label} removed", false));
        }

        // The carried thing rests on whatever solid surface is under the pointer; letting go leaves it there.
        private void Carry(Pointer mouse, Ray ray)
        {
            var held = _grab.Held;
            var position = mouse.position.ReadValue();
            if ((position - _carryPress).magnitude > 3f) _carryMoved = true;
            if (_carryMoved && Physics.Raycast(ray, out var hit, 5000f, _surfaceMask, QueryTriggerInteraction.Ignore)) held.MoveTo(hit.point, hit.normal);
            if (mouse.press.isPressed) return;
            Drop(held);
            if (_carryMoved) _notices.Publish(new NoticeRaised($"{held.Label} moved", false));
        }

        // The loose thing whose centre is nearest the pointer, within a few pixels of its edge, and in plain view.
        private IHabitatProp NearestProp(Ray ray)
        {
            var camera = _rig.Camera;
            var perPixel = 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, camera.pixelHeight);
            IHabitatProp best = null;
            var bestScore = float.MaxValue;
            var bestCentre = float.MaxValue;
            var props = _props.All;
            for (var i = 0; i < props.Count; i++)
            {
                var toProp = props[i].Position - ray.origin;
                var depth = Vector3.Dot(toProp, ray.direction);
                if (depth <= 0f) continue;
                // In pixels: how far the pointer is from the thing's centre, and from its edge. Inside the edge, the
                // nearer centre wins; outside, the nearer edge.
                var pixel = perPixel * depth;
                var centre = Vector3.Cross(ray.direction, toProp).magnitude / pixel;
                var score = Mathf.Max(0f, centre - props[i].Radius * 0.7f / pixel);
                if (score >= PropPickPixels || score > bestScore || score == bestScore && centre >= bestCentre) continue;
                bestScore = score;
                bestCentre = centre;
                best = props[i];
            }

            if (best == null) return null;
            // Something solid in front of it hides it.
            var target = best.Position;
            if (Physics.Linecast(ray.origin, target, out var block, _surfaceMask, QueryTriggerInteraction.Ignore)
                && Vector3.Distance(block.point, target) > best.Radius * 1.2f + 0.3f
                && !(_props.TryFind(block.collider, out var front) && front == best)) return null;
            return best;
        }

        private void Drop(IHabitatProp held)
        {
            held.SetCarried(false);
            _grabControl.Hold(null);
            Physics.SyncTransforms();
        }

        private static int TouchCount()
        {
            var touch = Touchscreen.current;
            if (touch == null) return 0;
            var count = 0;
            for (var i = 0; i < touch.touches.Count; i++) if (touch.touches[i].isInProgress) count++;
            return count;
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

        private void Hold(Pointer mouse, Ray ray, bool hasScene, RaycastHit hit)
        {
            if (!mouse.press.isPressed)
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

        private void Place(Pointer mouse, Ray ray, bool overInterface)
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
            var release = dragging ? mouse.press.wasReleasedThisFrame : mouse.press.wasPressedThisFrame && !overInterface;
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
