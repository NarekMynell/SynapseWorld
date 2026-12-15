using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    internal sealed class HelpPresenter : IHelpView, IStartable
    {
        private readonly (string Key, string Action)[] _controls =
        {
            ("Drag", "Turn the view about the point under the pointer"), ("Right drag", "Move the view"),
            ("Wheel", "Zoom toward the pointer"), ("W A S D Q E", "Glide"),
            ("Click", "Select an animal"), ("Double-click", "Pin the camera to an animal, or fly to a spot"),
            ("Drag a thing", "Move a pebble, twig, leaf or food"), ("Delete", "Remove the selected animal"),
            ("F / Home", "Pin the selection / whole tank"), ("Esc", "Release the pinned animal, cancel"),
            ("Space, 1 – 5", "Pause, speed"), ("V T P H L K G X", "Tools"),
            ("N", "Natural or nervous-system view"), ("M / Tab", "Bio-acoustics / side panels"),
        };

        private readonly IUiLayout _layout;
        private VisualElement _help;

        public HelpPresenter(IUiLayout layout) => _layout = layout;

        public void Start()
        {
            _help = Widgets.Box("sw-help", "sw-hidden");
            var panel = Widgets.Box("sw-help-panel", "sw-panel");
            panel.Add(Widgets.Text("CONTROLS", "sw-caps"));
            var grid = Widgets.Box("sw-help-grid");
            foreach (var (key, action) in _controls)
            {
                var item = Widgets.Box("sw-help-item");
                item.Add(Widgets.Text(key, "sw-help-key", "sw-mono"));
                item.Add(Widgets.Text(action, "sw-muted"));
                grid.Add(item);
            }

            panel.Add(grid);
            panel.Add(Widgets.Text("HOW IT WORKS", "sw-caps"));
            panel.Add(Widgets.Text(
                "Each animal's behaviour is computed from its published synaptic wiring diagram. Its sense organs turn the light, odours, tastes, " +
                "temperature, humidity, vibration, sound and touch at the place where they are into the activity of the sensory neurons the wiring " +
                "diagram names; its movements are read from the neurons that drive muscles or leave the brain. Nothing tells an animal what to do with " +
                "a stone or a drop of sugar: the thing has properties, and the nervous system does the rest. Where a part of the nervous system was " +
                "never mapped (the fly's nerve cord) or cannot spike (its eyes), a documented stand-in is used.", "sw-hint"));
            _help.Add(panel);
            _help.RegisterCallback<PointerDownEvent>(_ => Toggle());
            _layout.Root.Add(_help);
        }

        public void Toggle()
        {
            var hidden = _help.ClassListContains("sw-hidden");
            _help.EnableInClassList("sw-hidden", !hidden);
            _help.pickingMode = hidden ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
