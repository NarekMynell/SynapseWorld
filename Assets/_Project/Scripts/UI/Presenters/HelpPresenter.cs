using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    internal sealed class HelpPresenter : IHelpView, IStartable
    {
        private static readonly (string Key, string Action)[] Controls =
        {
            ("Right drag", "Orbit"), ("Middle drag", "Pan"), ("Wheel", "Zoom to the pointer"), ("W A S D Q E", "Glide"),
            ("Double-click", "Follow an animal"), ("F / Home", "Follow selection / whole habitat"), ("Space", "Pause"), ("1 – 5", "Speed"),
            ("V T P H L K G X", "Tools"), ("N", "Nervous-system view"), ("M", "Bio-acoustic monitor"), ("Esc", "Cancel placement"),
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
            foreach (var (key, action) in Controls)
            {
                var item = Widgets.Box("sw-help-item");
                item.Add(Widgets.Text(key, "sw-help-key", "sw-mono"));
                item.Add(Widgets.Text(action, "sw-muted"));
                grid.Add(item);
            }

            panel.Add(grid);
            panel.Add(Widgets.Text("HOW IT WORKS", "sw-caps"));
            panel.Add(Widgets.Text(
                "Each animal's behaviour is computed from its published synaptic wiring diagram. Sensory organs convert the habitat's light, odours, " +
                "tastes, temperature, humidity, vibration, sound and gravity into the activity of identified sensory neurons; motor output is read from " +
                "the identified neurons that drive muscles or leave the brain. Where a part of the nervous system was never mapped (the fly's nerve cord), " +
                "a documented motor model stands in for it.", "sw-hint"));
            _help.Add(panel);
            _help.RegisterCallback<PointerDownEvent>(_ => Toggle());
            _layout.Overlay.Add(_help);
        }

        public void Toggle()
        {
            var hidden = _help.ClassListContains("sw-hidden");
            _help.EnableInClassList("sw-hidden", !hidden);
            _help.pickingMode = hidden ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
