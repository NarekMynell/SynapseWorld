using SynapseWorld.Habitat;
using SynapseWorld.Organisms;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace SynapseWorld.Interaction
{
    // What the left button does in the tank. A click picks an animal or a thing, or uses the tool in hand; a drag that
    // starts on a thing carries it; any other drag belongs to the view.
    internal sealed class PointerController : ITickable, IPointerClaim
    {
        private const float DoubleClickSeconds = 0.32f;
        private const float ClickPixels = 5f;
        // The pointer has to rest on a thing this long before the thing is offered, so a sweep across the litter does
        // not light up everything in its way.
        private const float HoverSeconds = 0.05f;
        private const float TurnPerNotch = 15f;

        private readonly ICameraRig _rig;
        private readonly IPointerBlocker _blocker;
        private readonly ISelection _selection;
        private readonly IScenePicker _picker;
        private readonly IToolUse _tools;
        private readonly IPlacementUse _placing;
        private readonly IPropHand _hand;

        private enum Press
        {
            None,
            Open,
            OnThing,
            Carrying,
            Tool,
            Moved,
        }

        private Press _press;
        private Vector2 _pressedAt;
        private IHabitatProp _pressedThing;
        private IHabitatProp _candidate;
        private float _candidateSince;
        private float _lastClick = float.NegativeInfinity;
        private object _lastClicked;

        public PointerController(ICameraRig rig, IPointerBlocker blocker, ISelection selection, IScenePicker picker, IToolUse tools, IPlacementUse placing, IPropHand hand)
        {
            _rig = rig;
            _blocker = blocker;
            _selection = selection;
            _picker = picker;
            _tools = tools;
            _placing = placing;
            _hand = hand;
        }

        public bool IsClaimed => _press == Press.OnThing || _press == Press.Carrying || _press == Press.Tool || _placing.IsDragging;

        public void Tick()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;
            var position = pointer.position.ReadValue();
            var over = _blocker.IsOverInterface(position);
            ReadKeys();

            // A second finger makes the first part of a pinch, not a click, a tool or a carry.
            if (FingersDown() >= 2)
            {
                LetGo();
                _press = Press.None;
                return;
            }

            if (_press == Press.Carrying)
            {
                Carry(pointer, position);
                return;
            }

            var pick = over ? default : _picker.At(position);
            if (_placing.IsArmed)
            {
                _selection.Hover(null, null);
                _placing.Show(pick, over);
                if (_placing.IsDragging)
                {
                    if (pointer.press.wasReleasedThisFrame) _placing.Drop(pick, over);
                    return;
                }
            }
            else
            {
                // A finger that has been lifted points at nothing.
                Hover(pointer is Touchscreen && !pointer.press.isPressed ? default : pick, over);
            }

            if (pointer.press.wasPressedThisFrame && !over) Begin(position, pick);
            if (_press == Press.None) return;

            var moved = (position - _pressedAt).magnitude > ClickPixels;
            if (_press == Press.Tool)
            {
                if (pointer.press.isPressed) _tools.Hold(pick);
                else
                {
                    _tools.Stop();
                    _press = Press.None;
                }

                return;
            }

            if (moved && _press == Press.OnThing)
            {
                Take(position);
                return;
            }

            if (moved && _press == Press.Open) _press = Press.Moved;
            if (pointer.press.isPressed) return;
            var wasClick = _press != Press.Moved;
            _press = Press.None;
            if (wasClick && !over) Click(pick);
        }

        private void Begin(Vector2 position, ScenePick pick)
        {
            _pressedAt = position;
            _pressedThing = null;
            if (!_placing.IsArmed && _tools.IsHeldTool)
            {
                _press = Press.Tool;
                return;
            }

            // Only what is already lit up is picked up by a drag.
            _press = Press.Open;
            if (_placing.IsArmed || !_tools.IsPointer) return;
            if (Pointer.current is Touchscreen)
            {
                // A finger does not hover: the first tap picks a thing out, and a drag from it then carries it.
                _pressedThing = pick.Thing;
                if (pick.Thing != null && pick.Thing == _selection.SelectedThing) _press = Press.OnThing;
                return;
            }

            if (_selection.HoveredThing == null) return;
            _pressedThing = _selection.HoveredThing;
            _press = Press.OnThing;
        }

        private void Click(ScenePick pick)
        {
            if (_placing.IsArmed)
            {
                _placing.Drop(pick, false);
                return;
            }

            if (!_tools.IsPointer)
            {
                _tools.Click(pick);
                return;
            }

            object clicked = pick.Animal ?? (object)_pressedThing;
            var again = Time.unscaledTime - _lastClick < DoubleClickSeconds && Equals(_lastClicked, clicked);
            _lastClick = again ? float.NegativeInfinity : Time.unscaledTime;
            _lastClicked = clicked;

            if (pick.Animal != null)
            {
                _selection.Select(pick.Animal);
                if (again) _rig.Follow(pick.Animal);
                else if (!_rig.IsFollowing) _rig.Attend(pick.Animal);
            }
            else if (_pressedThing != null)
            {
                _selection.Select(_pressedThing);
                if (again) _rig.Focus(_pressedThing.Position, Mathf.Max(_pressedThing.Radius * 6f, 8f));
            }
            else
            {
                _selection.Clear();
                if (again && pick.HasSurface) _rig.Focus(pick.Surface, Mathf.Clamp(_rig.Distance * 0.4f, 8f, 160f));
            }
        }

        private void Hover(ScenePick pick, bool over)
        {
            var thing = over || !_tools.IsPointer ? null : pick.Thing;
            if (thing != _candidate)
            {
                _candidate = thing;
                _candidateSince = Time.unscaledTime;
            }

            var rested = Time.unscaledTime - _candidateSince >= HoverSeconds;
            _selection.Hover(over ? null : pick.Animal, rested ? thing : _selection.HoveredThing == thing ? thing : null);
        }

        private void Take(Vector2 position)
        {
            _press = Press.Carrying;
            _selection.Select(_pressedThing);
            _hand.Take(_pressedThing, _rig.Camera.ScreenPointToRay(_pressedAt));
            _hand.Carry(_rig.Camera.ScreenPointToRay(position), Time.unscaledDeltaTime);
        }

        private void Carry(Pointer pointer, Vector2 position)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                var notches = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(notches) > 1e-3f) _hand.Turn(notches * TurnPerNotch);
            }

            _hand.Carry(_rig.Camera.ScreenPointToRay(position), Time.unscaledDeltaTime);
            if (pointer.press.isPressed) return;
            LetGo();
            _press = Press.None;
        }

        private void LetGo()
        {
            if (_hand.Held != null) _hand.Release();
            if (_press == Press.Tool) _tools.Stop();
        }

        private void ReadKeys()
        {
            var keys = Keyboard.current;
            if (keys == null || _blocker.IsCovered) return;
            if (keys.escapeKey.wasPressedThisFrame)
            {
                // One step back at a time: what is in the hand first, then the pin, then the selection.
                if (_placing.IsArmed) _placing.Cancel();
                else if (!_tools.IsPointer) _tools.PutDown();
                else if (_rig.IsFollowing) _rig.StopFollowing();
                else _selection.Clear();
            }

            if (keys.fKey.wasPressedThisFrame && _selection.Selected != null) _rig.Follow(_selection.Selected);
            if (keys.homeKey.wasPressedThisFrame) _rig.Overview();
            if (keys.deleteKey.wasPressedThisFrame || keys.backspaceKey.wasPressedThisFrame) _tools.RemoveSelected();
        }

        private static int FingersDown()
        {
            var touch = Touchscreen.current;
            if (touch == null) return 0;
            var count = 0;
            for (var i = 0; i < touch.touches.Count; i++) if (touch.touches[i].isInProgress) count++;
            return count;
        }
    }
}
