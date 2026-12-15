using SynapseWorld.Interaction.Configs;
using SynapseWorld.Organisms;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Orbit (right drag, or left drag on empty space), pan (middle drag or shift + right drag), zoom toward the point
    // under the cursor (wheel, logarithmic from half a millimetre to the whole tank), WASD/QE to glide, F to frame the
    // selection. The depth of field follows the focus distance like a macro lens.
    internal sealed class CameraRig : ICameraRig, ILateTickable
    {
        private readonly InteractionConfig _config;
        private readonly IPointerBlocker _blocker;
        private readonly ISelection _selection;
        private readonly IToolbox _tools;
        private readonly DepthOfField _depthOfField;
        private readonly int _pickMask;
        private Vector3 _pivot, _pivotTarget;
        private float _distance, _distanceTarget;
        private float _yaw, _pitch, _yawTarget, _pitchTarget;
        private IOrganism _followed;
        private bool _orbiting;
        private bool _panning;
        private bool _leftPending;
        private Vector2 _pressPosition;
        private readonly IPlacement _placement;

        public CameraRig(InteractionConfig config, Camera camera, Volume volume, IPointerBlocker blocker, ISelection selection, IToolbox tools, IPlacement placement)
        {
            _config = config;
            Camera = camera;
            _blocker = blocker;
            _selection = selection;
            _tools = tools;
            _placement = placement;
            _pickMask = LayerMask.GetMask("Habitat", "Water", "Organisms");
            if (volume != null && volume.profile != null && volume.profile.TryGet(out DepthOfField dof)) _depthOfField = dof;
            Overview();
            Snap();
        }

        public Camera Camera { get; }

        public float Distance => _distance;

        public bool IsFollowing => _followed != null;

        public void Focus(Vector3 point, float distance)
        {
            _pivotTarget = point;
            _distanceTarget = Mathf.Clamp(distance, _config.MinDistance, _config.MaxDistance);
        }

        public void Follow(IOrganism organism)
        {
            _followed = organism;
            if (organism != null) Focus(organism.Position, Mathf.Clamp(organism.Species.BodyLength * 9f, 3f, 40f));
        }

        public void StopFollowing() => _followed = null;

        public void Overview()
        {
            _followed = null;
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
            _pivot = Vector3.Lerp(_pivot, _pivotTarget, _followed != null ? 1f - Mathf.Exp(-dt / 0.05f) : k);
            _distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(_distance), Mathf.Log(_distanceTarget), k));
            _yaw = Mathf.LerpAngle(_yaw, _yawTarget, k);
            _pitch = Mathf.Lerp(_pitch, _pitchTarget, k);
            Apply();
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

            if (!overInterface)
            {
                if (mouse.rightButton.wasPressedThisFrame) { _orbiting = !shift; _panning = shift; }
                if (mouse.middleButton.wasPressedThisFrame) _panning = true;
                if (mouse.leftButton.wasPressedThisFrame && _tools.Active == ToolKind.Select && _placement.Armed == null && _selection.Hovered == null)
                {
                    _leftPending = true;
                    _pressPosition = position;
                }
            }

            if (_leftPending && mouse.leftButton.isPressed && (position - _pressPosition).magnitude > 4f)
            {
                _leftPending = false;
                _orbiting = true;
                delta = Vector2.zero;
            }

            if (!mouse.leftButton.isPressed) _leftPending = false;
            if (!mouse.rightButton.isPressed && !mouse.leftButton.isPressed) _orbiting = false;
            if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) delta = Vector2.zero;
            if (!mouse.middleButton.isPressed && !(mouse.rightButton.isPressed && shift)) _panning = false;

            if (_orbiting && !_panning)
            {
                _yawTarget += delta.x * _config.OrbitDegreesPerPixel;
                _pitchTarget = Mathf.Clamp(_pitchTarget - delta.y * _config.OrbitDegreesPerPixel, -10f, 89f);
            }

            if (_panning)
            {
                _followed = null;
                var scale = _distance * Mathf.Tan(Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * 2f / Screen.height;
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
                _pivotTarget += move.normalized * _distance * 0.9f * dt;
            }

            if (keyboard.fKey.wasPressedThisFrame && _selection.Selected != null) Follow(_selection.Selected);
            if (keyboard.homeKey.wasPressedThisFrame) Overview();
        }

        private void Zoom(float scroll, Vector2 screen)
        {
            // The Input System reports one wheel notch as 1 on every platform; touchpads give fractions.
            var factor = Mathf.Exp(-scroll * _config.ZoomPerNotch);
            var target = Mathf.Clamp(_distanceTarget * factor, _config.MinDistance, _config.MaxDistance);
            if (factor < 1f && _followed == null && Physics.Raycast(Camera.ScreenPointToRay(screen), out var hit, 5000f, _pickMask, QueryTriggerInteraction.Collide))
            {
                var pull = 1f - target / _distanceTarget;
                _pivotTarget = Vector3.Lerp(_pivotTarget, hit.point, pull);
            }

            _distanceTarget = target;
        }

        private void Snap()
        {
            _pivot = _pivotTarget;
            _distance = _distanceTarget;
            _yaw = _yawTarget;
            _pitch = _pitchTarget;
            Apply();
        }

        private void Apply()
        {
            var rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Camera.transform.SetPositionAndRotation(_pivot - rotation * Vector3.forward * _distance, rotation);
            Camera.nearClipPlane = Mathf.Clamp(_distance * 0.02f, 0.004f, 5f);
            Camera.farClipPlane = Mathf.Max(3000f, _distance * 20f);
            if (_depthOfField == null) return;
            var macro = Mathf.InverseLerp(140f, 8f, _distance);
            _depthOfField.active = macro > 0.01f;
            _depthOfField.mode.Override(DepthOfFieldMode.Bokeh);
            _depthOfField.focusDistance.Override(_distance);
            _depthOfField.focalLength.Override(Mathf.Lerp(120f, 300f, macro));
            _depthOfField.aperture.Override(Mathf.Lerp(5.6f, 1.6f, macro));
        }
    }
}
