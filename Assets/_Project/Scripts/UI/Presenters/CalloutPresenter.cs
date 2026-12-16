using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The annotation of what is picked out: a label joined to the thing by a thin line. It names an animal, its species and
    // what it is doing; of something an animal can taste or smell it says which receptors it excites. Under the pointer
    // only the name is shown.
    internal sealed class CalloutPresenter : IStartable, ILateTickable
    {
        private const float Gap = 46f;
        private const float Margin = 10f;

        private readonly IUiLayout _layout;
        private readonly ISelection _selection;
        private readonly IRemoval _removal;
        private readonly IPropHand _hand;
        private readonly ICameraRig _rig;
        private LeaderElement _leader;
        private VisualElement _label, _facts, _actions;
        private Label _title, _latin, _line, _name;
        private object _shown;

        public CalloutPresenter(IUiLayout layout, ISelection selection, IRemoval removal, IPropHand hand, ICameraRig rig)
        {
            _layout = layout;
            _selection = selection;
            _removal = removal;
            _hand = hand;
            _rig = rig;
        }

        public void Start()
        {
            _leader = new LeaderElement();
            _layout.Overlay.Add(_leader);
            _name = Widgets.Text(string.Empty, "sw-name", "sw-hidden");
            _layout.Overlay.Add(_name);
            _label = Widgets.Box("sw-callout", "sw-panel", "sw-hidden");
            _title = Widgets.Text(string.Empty, "sw-callout-title");
            _latin = Widgets.Text(string.Empty, "sw-latin");
            _line = Widgets.Text(string.Empty, "sw-small", "sw-wrap");
            _facts = Widgets.Box("sw-facts");
            _actions = Widgets.Box("sw-actions");
            _label.Add(_title);
            _label.Add(_latin);
            _label.Add(_line);
            _label.Add(_facts);
            _label.Add(_actions);
            _layout.Viewport.Add(_label);
        }

        public void LateTick()
        {
            if (_layout.Root.panel == null) return;
            var animal = _selection.Selected != _rig.Followed ? _selection.Selected : null;
            var thing = _selection.SelectedThing;
            object subject = animal ?? (object)thing;
            if (subject != _shown) Fill(animal, thing);
            if (animal != null) _line.text = animal.Behaviour;
            if (thing != null && _hand.Held == thing) _line.text = _hand.Fits ? "Let go to drop it. The wheel turns it." : "No room here";
            else if (thing != null) _line.text = About(thing);

            var place = animal != null ? animal.Position : thing != null ? thing.Position : Vector3.zero;
            var size = animal != null ? animal.Species.BodyLength * 0.4f : thing != null ? thing.Radius * 0.6f : 0f;
            var visible = subject != null && Locate(place, size, out var from);
            _label.EnableInClassList("sw-hidden", !visible);
            _leader.EnableInClassList("sw-hidden", !visible);
            if (visible)
            {
                Locate(place, size, out from);
                Place(from);
            }

            ShowName();
        }

        private void ShowName()
        {
            var animal = _selection.Hovered;
            var thing = _selection.HoveredThing;
            var wanted = animal != null && animal != _selection.Selected && animal != _rig.Followed || thing != null && thing != _selection.SelectedThing;
            var at = Vector2.zero;
            wanted = wanted && Locate(animal != null ? animal.Position : thing.Position, 0f, out at);
            _name.EnableInClassList("sw-hidden", !wanted);
            if (!wanted) return;
            _name.text = animal != null ? animal.Label : thing.Label;
            _name.style.left = at.x + 16f;
            _name.style.top = at.y - 26f;
        }

        private void Fill(IOrganism animal, IHabitatProp thing)
        {
            _shown = animal ?? (object)thing;
            _facts.Clear();
            _actions.Clear();
            _latin.text = animal != null ? animal.Species.ScientificName : string.Empty;
            _latin.EnableInClassList("sw-hidden", animal == null);
            if (animal != null)
            {
                _title.text = animal.Label;
                return;
            }

            if (thing == null) return;
            _title.text = thing.Label;
            if (thing.Substance == null) return;
            foreach (var (name, value) in SubstanceFacts.Of(thing.Substance)) AddFact(name, value);

            if (_removal.CanRemove(thing)) _actions.Add(Widgets.Button(Glyph.Remove, "Remove", "Take it out of the tank (Delete)", () => _removal.Remove(thing)));
        }

        private void AddFact(string name, string value)
        {
            var row = Widgets.Box("sw-fact");
            row.Add(Widgets.Text(name, "sw-fact-name"));
            row.Add(Widgets.Text(value, "sw-fact-value"));
            _facts.Add(row);
        }

        private static string About(IHabitatProp thing) => thing.Substance != null ? thing.Substance.Description : "Drag to move";

        // Where a point of the tank is in the viewport, and a little to the side of it for the line to start from.
        private bool Locate(Vector3 world, float aside, out Vector2 point)
        {
            point = default;
            var camera = _rig.Camera;
            var screen = camera.WorldToScreenPoint(world + camera.transform.right * aside + camera.transform.up * aside);
            if (screen.z <= 0f || !camera.pixelRect.Contains(screen)) return false;
            point = _layout.Viewport.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_layout.Root.panel, new Vector2(screen.x, Screen.height - screen.y)));
            return true;
        }

        private void Place(Vector2 from)
        {
            var area = _layout.Viewport.layout;
            var width = _label.resolvedStyle.width;
            var height = _label.resolvedStyle.height;
            if (float.IsNaN(width) || float.IsNaN(height)) return;
            var right = from.x + Gap + width + Margin < area.width - RightEdge();
            var x = right ? from.x + Gap : from.x - Gap - width;
            // Below the strip that says what is being followed or held.
            var strip = _layout.Strip.layout;
            var top = Margin + (strip.height > 1f ? strip.yMax : 0f);
            var y = Mathf.Clamp(from.y - Gap - 14f, top, Mathf.Max(top, area.height - height - Margin));
            _label.style.left = Mathf.Round(x);
            _label.style.top = Mathf.Round(y);
            _leader.Set(from, new Vector2(right ? x : x + width, y + 18f));
        }

        private float RightEdge()
        {
            var inspector = _layout.Inspector;
            return inspector.ClassListContains("sw-hidden") ? 0f : inspector.layout.width;
        }
    }
}
