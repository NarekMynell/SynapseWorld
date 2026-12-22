using SynapseWorld.UI.Configs;
using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    // The frame: a bar across the top, a status line below, and the tank filling everything between them. Panels lie
    // over the edges of the view and are there only while they are needed.
    internal sealed class UiLayout : IUiLayout
    {
        private readonly IUiRoot _root;
        private readonly UiConfig _config;
        private VisualElement _shell, _topBar, _viewport, _dock, _flyout, _inspector, _strip, _corner, _toasts, _overlay, _status;

        public UiLayout(IUiRoot root, UiConfig config)
        {
            _root = root;
            _config = config;
        }

        public VisualElement Root => Shell();

        public VisualElement TopBar => Built() ? _topBar : null;

        public VisualElement Viewport => Built() ? _viewport : null;

        public VisualElement Dock => Built() ? _dock : null;

        public VisualElement Flyout => Built() ? _flyout : null;

        public VisualElement Inspector => Built() ? _inspector : null;

        public VisualElement Strip => Built() ? _strip : null;

        public VisualElement Corner => Built() ? _corner : null;

        public VisualElement Toasts => Built() ? _toasts : null;

        public VisualElement Overlay => Built() ? _overlay : null;

        public VisualElement Status => Built() ? _status : null;

        private bool Built() => Shell() != null;

        private VisualElement Shell()
        {
            if (_shell != null) return _shell;
            var document = _root.Root;
            document.styleSheets.Add(_config.Styles);
            document.pickingMode = PickingMode.Ignore;

            _shell = Passive(Widgets.Box("sw-root", "sw-layer"));
            document.Add(_shell);
            _topBar = Widgets.Box("sw-bar");
            _viewport = Passive(Widgets.Box("sw-viewport"));
            _status = Widgets.Box("sw-status");

            _overlay = Passive(Widgets.Box("sw-layer"));
            _dock = Widgets.Box("sw-dock", "sw-panel");
            _flyout = Widgets.Box("sw-flyout", "sw-panel", "sw-hidden");
            _inspector = Widgets.Box("sw-inspector", "sw-panel", "sw-hidden");
            _strip = Widgets.Box("sw-strip", "sw-panel", "sw-hidden");
            _corner = Passive(Widgets.Box("sw-corner"));
            _toasts = Passive(Widgets.Box("sw-toasts"));
            _viewport.Add(_overlay);
            _viewport.Add(_corner);
            _viewport.Add(_toasts);
            _viewport.Add(_strip);
            _viewport.Add(_dock);
            _viewport.Add(_flyout);
            _viewport.Add(_inspector);

            _shell.Add(_topBar);
            _shell.Add(_viewport);
            _shell.Add(_status);
            return _shell;
        }

        private static VisualElement Passive(VisualElement element)
        {
            element.pickingMode = PickingMode.Ignore;
            return element;
        }
    }
}
