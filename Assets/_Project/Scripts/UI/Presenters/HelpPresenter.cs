using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    internal sealed class HelpPresenter : IHelpView, IStartable
    {
        private readonly (string Key, string Action)[] _controls =
        {
            ("Drag", "Turn the view"), ("Wheel", "Go to what is under the pointer, or back"),
            ("Right drag", "Move the view"), ("Double-click", "Follow an animal, or fly to a spot"),
            ("Click", "See what something is"), ("Drag a thing", "Move a stone, leaf, twig or food; the wheel turns it"),
            ("One finger", "Turn the view"), ("Two fingers", "Move and zoom"),
            ("Esc", "Put down, let go, deselect"), ("Delete", "Remove what is selected"),
            ("W A S D Q E", "Glide"), ("Arrows, + −", "Turn, zoom"),
            ("F, Home", "Follow the selected animal, whole tank"), ("Space, N, M", "Pause, nervous system, sound"),
        };

        private readonly IUiLayout _layout;
        private readonly IUiRoot _root;
        private VisualElement _help;

        public HelpPresenter(IUiLayout layout, IUiRoot root)
        {
            _layout = layout;
            _root = root;
        }

        public void Start()
        {
            _help = Widgets.Box("sw-help", "sw-hidden");
            var panel = Widgets.Box("sw-help-panel", "sw-panel");
            panel.Add(Widgets.Text("Controls", "sw-headline"));
            var grid = Widgets.Box("sw-help-grid");
            foreach (var (key, action) in _controls)
            {
                var item = Widgets.Box("sw-help-item");
                item.Add(Widgets.Text(key, "sw-help-key", "sw-mono"));
                item.Add(Widgets.Text(action, "sw-muted"));
                grid.Add(item);
            }

            panel.Add(grid);
            panel.Add(Widgets.Text("How it works", "sw-headline"));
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

        public void Toggle() => Show(!_root.IsCovered);

        public void Close() => Show(false);

        private void Show(bool shown)
        {
            _root.IsCovered = shown;
            _help.EnableInClassList("sw-hidden", !shown);
            _help.pickingMode = shown ? PickingMode.Position : PickingMode.Ignore;
        }
    }
}
