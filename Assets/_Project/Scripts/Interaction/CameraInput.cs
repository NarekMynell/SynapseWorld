using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // Turns the hand into movements of the view. Everything can be done with the mouse alone, or with fingers:
    //   left drag (one finger)    turn
    //   right or middle drag      move
    //   wheel (pinch)             zoom to the pointer
    // The keyboard can do the same: WASD and QE glide, the arrows turn, + and - zoom.
    internal sealed class CameraInput : ITickable
    {
        private const float DragPixels = 4f;
        private const float KeyTurnPixelsPerSecond = 420f;
        private const float KeyNotchesPerSecond = 6f;
        private const float MaxNotchesPerFrame = 4f;

        private readonly ICameraRig _rig;
        private readonly ICameraMotion _motion;
        private readonly IPointerBlocker _blocker;
        private readonly IPointerClaim _claim;

        private enum Drag
        {
            None,
            Waiting,
            Turning,
            Moving,
        }

        private Drag _drag;
        private Vector2 _pressed;
        private bool _pinching;
        private Vector2 _pinchMiddle;
        private float _pinchGap;

        public CameraInput(ICameraRig rig, ICameraMotion motion, IPointerBlocker blocker, IPointerClaim claim)
        {
            _rig = rig;
            _motion = motion;
            _blocker = blocker;
            _claim = claim;
        }

        public void Tick()
        {
            if (!ReadFingers()) ReadMouse();
            ReadKeys(Mathf.Min(Time.unscaledDeltaTime, 0.1f));
        }

        private void ReadMouse()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            var position = mouse.position.ReadValue();
            var delta = mouse.delta.ReadValue();
            var over = _blocker.IsOverInterface(position);

            if (!over && (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame))
            {
                _drag = Drag.Moving;
                _motion.BeginPan(position);
                delta = Vector2.zero;
            }
            else if (!over && mouse.leftButton.wasPressedThisFrame && _drag == Drag.None)
            {
                Press(position);
            }

            var left = mouse.leftButton.isPressed;
            var other = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            Continue(position, delta, _drag == Drag.Moving ? other : left);

            var notches = mouse.scroll.ReadValue().y;
            if (!over && Mathf.Abs(notches) > 1e-3f) _motion.Zoom(Mathf.Clamp(notches, -MaxNotchesPerFrame, MaxNotchesPerFrame), position);
        }

        // One finger turns, two fingers hold the tank: their middle moves it and the gap between them zooms.
        private bool ReadFingers()
        {
            var touch = Touchscreen.current;
            if (touch == null) return false;
            var count = 0;
            Vector2 a = default, b = default;
            for (var i = 0; i < touch.touches.Count && count < 2; i++)
            {
                var t = touch.touches[i];
                if (!t.isInProgress) continue;
                if (count == 0) a = t.position.ReadValue();
                else b = t.position.ReadValue();
                count++;
            }

            if (count >= 2)
            {
                Pinch(a, b);
                return true;
            }

            if (_pinching)
            {
                // The finger that is left does not take over; it has to come down again.
                _pinching = false;
                _drag = Drag.None;
            }

            if (count == 0)
            {
                if (_drag == Drag.Waiting || _drag == Drag.Turning) _drag = Mouse.current != null && Mouse.current.leftButton.isPressed ? _drag : Drag.None;
                return false;
            }

            var primary = touch.primaryTouch;
            var position = primary.position.ReadValue();
            if (primary.press.wasPressedThisFrame && !_blocker.IsOverInterface(position)) Press(position);
            Continue(position, primary.delta.ReadValue(), primary.press.isPressed);
            return true;
        }

        private void Pinch(Vector2 a, Vector2 b)
        {
            var middle = (a + b) * 0.5f;
            var gap = Mathf.Max(8f, (a - b).magnitude);
            if (!_pinching)
            {
                _pinching = true;
                _drag = Drag.None;
                if (!_blocker.IsOverInterface(middle)) _drag = Drag.Moving;
                if (_drag == Drag.Moving && !_rig.IsFollowing) _motion.BeginPan(middle);
                _pinchMiddle = middle;
                _pinchGap = gap;
                return;
            }

            if (_drag == Drag.Moving)
            {
                // A notch of the wheel and the stretch of the fingers are both ratios of distances.
                _motion.Zoom(Mathf.Log(gap / _pinchGap) * 7f, middle);
                // Pinned, the animal stays in the middle: two fingers only change the distance.
                if (!_rig.IsFollowing) _motion.Pan(middle - _pinchMiddle);
            }

            _pinchMiddle = middle;
            _pinchGap = gap;
        }

        private void Press(Vector2 position)
        {
            _drag = Drag.Waiting;
            _pressed = position;
        }

        private void Continue(Vector2 position, Vector2 delta, bool held)
        {
            if (_drag == Drag.None) return;
            if (!held || _claim.IsClaimed)
            {
                _drag = Drag.None;
                return;
            }

            switch (_drag)
            {
                case Drag.Waiting:
                    // A press becomes a drag only once the pointer has moved, so a click stays a click.
                    if ((position - _pressed).magnitude < DragPixels) return;
                    _drag = Drag.Turning;
                    _motion.BeginOrbit();
                    break;
                case Drag.Turning:
                    _motion.Orbit(delta);
                    break;
                case Drag.Moving:
                    if (delta.sqrMagnitude > 0f) _motion.Pan(delta);
                    break;
            }
        }

        private void ReadKeys(float dt)
        {
            var keys = Keyboard.current;
            if (keys == null || !keys.anyKey.isPressed || _blocker.IsCovered) return;
            var glide = new Vector3(Axis(keys.dKey.isPressed, keys.aKey.isPressed), Axis(keys.eKey.isPressed, keys.qKey.isPressed), Axis(keys.wKey.isPressed, keys.sKey.isPressed));
            if (glide != Vector3.zero) _motion.Glide(glide.normalized, dt);

            var turn = new Vector2(Axis(keys.leftArrowKey.isPressed, keys.rightArrowKey.isPressed), Axis(keys.downArrowKey.isPressed, keys.upArrowKey.isPressed));
            if (turn != Vector2.zero)
            {
                if (keys.leftArrowKey.wasPressedThisFrame || keys.rightArrowKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame || keys.downArrowKey.wasPressedThisFrame) _motion.BeginOrbit();
                _motion.Orbit(turn * (KeyTurnPixelsPerSecond * dt));
            }

            var zoom = Axis(keys.equalsKey.isPressed || keys.numpadPlusKey.isPressed, keys.minusKey.isPressed || keys.numpadMinusKey.isPressed);
            if (zoom != 0f) _motion.Zoom(zoom * KeyNotchesPerSecond * dt, new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
        }

        private static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
