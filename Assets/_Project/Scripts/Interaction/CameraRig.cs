using SynapseWorld.Habitat;
using SynapseWorld.Interaction.Configs;
using SynapseWorld.Organisms;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // The camera works the way the hand expects on something this small: everything is anchored to what the pointer
    // is on. Dragging turns the view around that point, the wheel moves toward or away from it, the right button drags
    // the world by it. WASD/QE glide, F follows the selection, Home returns to the overview. The camera never enters
    // anything solid.
    //
    // The lens behaves like a macro lens with the aperture chosen for the subject: whatever was last pointed at, or
    // the followed animal, is kept sharp, and the depth that stays sharp is a fixed fraction of the distance at any
    // magnification, so the subject is never lost in the blur. At overview distance everything is sharp.
    internal sealed class CameraRig : ICameraRig, IViewport, ILateTickable
    {
        private const float PickRadiusPixels = 26f;
        private const float DragThresholdPixels = 4f;
        // Blur grows by this share of the largest blur for each doubling of distance away from the focus.
        private const float MacroBlur = 1f;
        private const float MacroFullDistance = 25f;
        private const float MacroNoneDistance = 240f;
        private const float FocusSeconds = 0.16f;

        private readonly InteractionConfig _config;
        private readonly IPointerBlocker _blocker;
        private readonly ISelection _selection;
        private readonly IToolbox _tools;
        private readonly IPlacement _placement;
        private readonly IPropGrab _grab;
        private readonly IOrganismRegistry _registry;
        private readonly IHabitatLayout _layout;
        private readonly DepthOfField _depthOfField;
        private readonly int _anchorMask;
        private readonly int _solidMask;
        private Vector3 _pivot, _pivotTarget;
        private float _distance, _distanceTarget, _clearDistance;
        private float _yaw, _pitch, _yawTarget, _pitchTarget;
        private IOrganism _followed;
        private IOrganism _attended;
        private Vector3 _attendedPoint;
        private bool _hasAttendedPoint;
        private float _focusDistance;
        private bool _orbiting, _panning, _leftPending;
        private bool _anchored;
        private Vector3 _orbitAnchor, _orbitLocal;
        private float _panDepth;
        private Vector2 _pressPosition;

        public CameraRig(InteractionConfig config, Camera camera, Volume volume, IPointerBlocker blocker, ISelection selection, IToolbox tools,
            IPlacement placement, IPropGrab grab, IOrganismRegistry registry, IHabitatLayout layout)
        {
            _config = config;
            Camera = camera;
            _blocker = blocker;
            _selection = selection;
            _tools = tools;
            _placement = placement;
            _grab = grab;
            _registry = registry;
            _layout = layout;
            _anchorMask = LayerMask.GetMask(HabitatLayers.Habitat);
            _solidMask = LayerMask.GetMask(HabitatLayers.Habitat);
            if (volume != null && volume.profile != null && volume.profile.TryGet(out DepthOfField dof)) _depthOfField = dof;
            Overview();
            Snap();
        }

        public Camera Camera { get; }

        public float Distance => _distance;

        public bool IsFollowing => _followed != null;

        public void SetArea(Rect pixels)
        {
            if (Screen.width <= 0 || Screen.height <= 0 || pixels.width < 16f || pixels.height < 16f) return;
            Camera.rect = new Rect(pixels.x / Screen.width, pixels.y / Screen.height, pixels.width / Screen.width, pixels.height / Screen.height);
        }

        public void Focus(Vector3 point, float distance)
        {
            _anchored = false;
            _pivotTarget = point;
            _distanceTarget = Mathf.Clamp(distance, _config.MinDistance, _config.MaxDistance);
            Attend(point);
        }

        public void Attend(Vector3 point)
        {
            _attended = null;
            _attendedPoint = point;
            _hasAttendedPoint = true;
        }

        public void Attend(IOrganism organism)
        {
            _attended = organism;
            _hasAttendedPoint = false;
        }

        public void Follow(IOrganism organism)
        {
            _followed = organism;
            if (organism == null) return;
            _anchored = false;
            Attend(organism);
            _pivotTarget = organism.Position;
            _distanceTarget = Mathf.Clamp(organism.Species.BodyLength * 7f, _config.MinDistance, 40f);
        }

        public void StopFollowing() => _followed = null;

        public void Overview()
        {
            _followed = null;
            _attended = null;
            _hasAttendedPoint = false;
            _anchored = false;
            _pivotTarget = _config.OverviewPivot;
            _distanceTarget = _config.OverviewDistance;
            _pitchTarget = _config.OverviewAngles.x;
            _yawTarget = _config.OverviewAngles.y;
        }

        public void LateTick()
        {
            var dt = Time.unscaledDeltaTime;
            ReadInput(dt);
            if (_followed != null) _pivotTarget = _followed.Position;

            var k = 1f - Mathf.Exp(-dt / _config.SmoothingSeconds);
            _yaw = Mathf.LerpAngle(_yaw, _yawTarget, k);
            _pitch = Mathf.Lerp(_pitch, _pitchTarget, k);
            _distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(_distance), Mathf.Log(_distanceTarget), k));
            if (_anchored)
            {
                // Turning about a point: the pivot rides round it with the view, so the point stays where it is on screen.
                _pivot = _orbitAnchor + Quaternion.Euler(_pitch, _yaw, 0f) * _orbitLocal;
                if (!_orbiting && Mathf.Abs(Mathf.DeltaAngle(_yaw, _yawTarget)) < 0.02f && Mathf.Abs(_pitch - _pitchTarget) < 0.02f) _anchored = false;
            }
            else
            {
                _pivot = Vector3.Lerp(_pivot, _pivotTarget, _followed != null ? 1f - Mathf.Exp(-dt / 0.05f) : k);
            }

            Apply(dt);
        }

        private void ReadInput(float dt)
        {
            var mouse = Mouse.current;
            var keyboard = Keyboard.current;
            if (mouse == null) return;
            var position = mouse.position.ReadValue();
            var overInterface = _blocker.IsOverInterface(position);
            var delta = mouse.delta.ReadValue();
            var shift = keyboard != null && keyboard.shiftKey.isPressed;
            var alt = keyboard != null && keyboard.altKey.isPressed;

            if (!overInterface)
            {
                if (mouse.rightButton.wasPressedThisFrame) BeginPan(position);
                if (mouse.middleButton.wasPressedThisFrame) BeginOrbit(position);
                if (mouse.leftButton.wasPressedThisFrame)
                {
                    var free = _tools.Active == ToolKind.Select && _placement.Armed == null && _selection.Hovered == null && _grab.Hovered == null;
                    if (shift) BeginPan(position);
                    else if (alt || free)
                    {
                        _leftPending = true;
                        _pressPosition = position;
                    }
                }
            }

            // A press becomes a drag only after the pointer has moved, so a click still selects.
            if (_leftPending && mouse.leftButton.isPressed && (position - _pressPosition).magnitude > DragThresholdPixels)
            {
                _leftPending = false;
                BeginOrbit(_pressPosition);
                delta = Vector2.zero;
            }

            var anyHeld = mouse.leftButton.isPressed || mouse.middleButton.isPressed || mouse.rightButton.isPressed;
            if (!mouse.leftButton.isPressed) _leftPending = false;
            if (!mouse.leftButton.isPressed && !mouse.middleButton.isPressed) _orbiting = false;
            if (!mouse.rightButton.isPressed && !(mouse.leftButton.isPressed && shift)) _panning = false;
            if (!anyHeld) _orbiting = _panning = false;

            if (_orbiting)
            {
                _yawTarget += delta.x * _config.OrbitDegreesPerPixel;
                _pitchTarget = Mathf.Clamp(_pitchTarget - delta.y * _config.OrbitDegreesPerPixel, -8f, 89f);
                _pivotTarget = _orbitAnchor + Quaternion.Euler(_pitchTarget, _yawTarget, 0f) * _orbitLocal;
            }
            else if (_panning)
            {
                var scale = _panDepth * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f / Camera.pixelHeight;
                _pivotTarget -= (Camera.transform.right * delta.x + Camera.transform.up * delta.y) * scale;
            }

            var scroll = mouse.scroll.ReadValue().y;
            if (!overInterface && Mathf.Abs(scroll) > 0.01f) Zoom(scroll, position);

            if (keyboard == null || overInterface && !keyboard.anyKey.isPressed) return;
            var move = Vector3.zero;
            var flatForward = Vector3.ProjectOnPlane(Camera.transform.forward, Vector3.up).normalized;
            var flatRight = Vector3.ProjectOnPlane(Camera.transform.right, Vector3.up).normalized;
            if (keyboard.wKey.isPressed) move += flatForward;
            if (keyboard.sKey.isPressed) move -= flatForward;
            if (keyboard.dKey.isPressed) move += flatRight;
            if (keyboard.aKey.isPressed) move -= flatRight;
            if (keyboard.eKey.isPressed) move += Vector3.up;
            if (keyboard.qKey.isPressed) move -= Vector3.up;
            if (move != Vector3.zero)
            {
                _followed = null;
                _anchored = false;
                _pivotTarget += move.normalized * _distance * 0.9f * dt;
            }

            if (keyboard.fKey.wasPressedThisFrame && _selection.Selected != null) Follow(_selection.Selected);
            if (keyboard.homeKey.wasPressedThisFrame) Overview();
            ClampPivot();
        }

        private void BeginOrbit(Vector2 screen)
        {
            _orbiting = true;
            _panning = false;
            // Following an animal, the view turns about the animal; otherwise about what the pointer is on.
            var anchor = _followed != null ? _followed.Position : Pick(screen, out var point) ? point : _pivotTarget;
            if (_followed == null) Attend(anchor);
            _orbitAnchor = anchor;
            _orbitLocal = Quaternion.Inverse(Quaternion.Euler(_pitch, _yaw, 0f)) * (_pivot - anchor);
            _yawTarget = _yaw;
            _pitchTarget = _pitch;
            _pivotTarget = _pivot;
            _anchored = _followed == null;
        }

        private void BeginPan(Vector2 screen)
        {
            _panning = true;
            _orbiting = false;
            _anchored = false;
            _followed = null;
            var transform = Camera.transform;
            _panDepth = Pick(screen, out var point) ? Mathf.Max(0.05f, Vector3.Dot(point - transform.position, transform.forward)) : _distance;
        }

        // The point under the pointer stays under the pointer while the view moves in or out.
        private void Zoom(float scroll, Vector2 screen)
        {
            // The Input System reports one wheel notch as 1 on every platform; touchpads give fractions.
            var target = Mathf.Clamp(_distanceTarget * Mathf.Exp(-scroll * _config.ZoomPerNotch), _config.MinDistance, _config.MaxDistance);
            var ratio = target / _distanceTarget;
            _distanceTarget = target;
            if (_followed != null) return;
            _anchored = false;
            if (!Pick(screen, out var point)) return;
            _pivotTarget = point + (_pivotTarget - point) * ratio;
            ClampPivot();
        }

        // What the pointer is on: an animal if one is near it, else the surface behind it. Also what the lens focuses on.
        private bool Pick(Vector2 screen, out Vector3 point)
        {
            IOrganism near = null;
            var best = PickRadiusPixels;
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                var p = Camera.WorldToScreenPoint(organisms[i].Position);
                if (p.z <= 0f) continue;
                var d = Vector2.Distance(screen, p);
                if (d >= best) continue;
                best = d;
                near = organisms[i];
            }

            if (near != null)
            {
                point = near.Position;
                Attend(near);
                return true;
            }

            if (Physics.Raycast(Camera.ScreenPointToRay(screen), out var hit, 5000f, _anchorMask, QueryTriggerInteraction.Ignore))
            {
                point = hit.point;
                Attend(point);
                return true;
            }

            point = default;
            return false;
        }

        private void ClampPivot()
        {
            var b = _layout.Interior;
            _pivotTarget = new Vector3(
                Mathf.Clamp(_pivotTarget.x, b.min.x - 20f, b.max.x + 20f),
                Mathf.Clamp(_pivotTarget.y, b.min.y - 5f, b.max.y + 20f),
                Mathf.Clamp(_pivotTarget.z, b.min.z - 20f, b.max.z + 20f));
        }

        private void Snap()
        {
            _pivot = _pivotTarget;
            _distance = _clearDistance = _focusDistance = _distanceTarget;
            _yaw = _yawTarget;
            _pitch = _pitchTarget;
            Apply(0f);
        }

        private void Apply(float dt)
        {
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            var back = rotation * Vector3.back;

            // The camera stays out of solid things: it comes forward at once and eases back out.
            var radius = Mathf.Clamp(_distance * 0.04f, 0.02f, 3f);
            var clear = Physics.SphereCast(_pivot, radius, back, out var hit, _distance, _solidMask, QueryTriggerInteraction.Ignore)
                ? Mathf.Max(hit.distance, Mathf.Min(_distance, _config.MinDistance))
                : _distance;
            _clearDistance = clear < _clearDistance || dt <= 0f ? clear : Mathf.Min(clear, Mathf.Lerp(_clearDistance, clear, 1f - Mathf.Exp(-dt / 0.2f)));
            var position = _pivot + back * _clearDistance;

            Camera.transform.SetPositionAndRotation(position, rotation);
            Camera.nearClipPlane = Mathf.Clamp(_clearDistance * 0.02f, 0.003f, 5f);
            Camera.farClipPlane = Mathf.Max(900f, _clearDistance * 30f);
            PullFocus(position, rotation * Vector3.forward, dt);
        }

        private void PullFocus(Vector3 position, Vector3 forward, float dt)
        {
            if (_depthOfField == null) return;

            // Focus on the followed animal, else on what was last pointed at while it is in view, else straight ahead.
            var subject = _followed ?? _attended;
            var target = _clearDistance;
            if (subject != null) target = Vector3.Dot(subject.Position - position, forward);
            else if (_hasAttendedPoint && InView(_attendedPoint)) target = Vector3.Dot(_attendedPoint - position, forward);
            else if (Physics.Raycast(position, forward, out var ahead, 5000f, _anchorMask, QueryTriggerInteraction.Ignore)) target = ahead.distance;
            if (subject != null && !InView(subject.Position) && _followed == null) target = _clearDistance;
            target = Mathf.Max(target, 0.12f);
            _focusDistance = dt <= 0f ? target : Mathf.Exp(Mathf.Lerp(Mathf.Log(_focusDistance), Mathf.Log(target), 1f - Mathf.Exp(-dt / FocusSeconds)));

            var strength = MacroBlur * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(MacroFullDistance, MacroNoneDistance, _clearDistance));
            _depthOfField.active = strength > 0.02f;
            if (!_depthOfField.active) return;

            // URP computes blur = (1 - focus / depth) * A * F / (P - F), with F the focal length in metres and A the
            // focal length over the f-number, in millimetres. Solve for the lens that gives the wanted strength.
            var p = _focusDistance;
            var fNumber = Mathf.Clamp(90f / (strength * p), 1f, 32f);
            var kn = strength * fNumber;
            var focal = Mathf.Clamp((-kn + Mathf.Sqrt(kn * kn + 4000f * kn * p)) * 0.5f, 1f, 300f);
            _depthOfField.mode.Override(DepthOfFieldMode.Bokeh);
            _depthOfField.focusDistance.Override(p);
            _depthOfField.focalLength.Override(focal);
            _depthOfField.aperture.Override(fNumber);
        }

        private bool InView(Vector3 point)
        {
            var v = Camera.WorldToViewportPoint(point);
            return v.z > 0f && v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
        }
    }
}
