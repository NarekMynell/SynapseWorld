using SynapseWorld.UI.Configs;
using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    // The frame: a bar across the top, a panel down each side, a status line below, and the view between them.
    internal sealed class UiLayout : IUiLayout
    {
        private readonly IUiRoot _root;
        private readonly UiConfig _config;
        private VisualElement _shell, _topBar, _side, _inspector, _viewport, _toolRail, _options, _toasts, _overlay, _status;

        public UiLayout(IUiRoot root, UiConfig config)
        {
            _root = root;
            _config = config;
        }

        public VisualElement Root => Shell();

        public VisualElement TopBar => Built() ? _topBar : null;

        public VisualElement Side => Built() ? _side : null;

        public VisualElement Inspector => Built() ? _inspector : null;

        public VisualElement Viewport => Built() ? _viewport : null;

        public VisualElement ToolRail => Built() ? _toolRail : null;

        public VisualElement Options => Built() ? _options : null;

        public VisualElement Toasts => Built() ? _toasts : null;

        public VisualElement Overlay => Built() ? _overlay : null;

        public VisualElement Status => Built() ? _status : null;

        public bool PanelsShown { get; private set; } = true;

        public void ShowPanels(bool shown)
        {
            if (!Built()) return;
            PanelsShown = shown;
            _side.EnableInClassList("sw-hidden", !shown);
            _inspector.EnableInClassList("sw-hidden", !shown);
        }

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
            var middle = Passive(Widgets.Box("sw-middle"));
            _side = Widgets.Box("sw-side", "sw-side-left");
            _viewport = Passive(Widgets.Box("sw-viewport"));
            _inspector = Widgets.Box("sw-side", "sw-side-right");
            _status = Widgets.Box("sw-status");

            _overlay = Passive(Widgets.Box("sw-layer"));
            _toolRail = Widgets.Box("sw-toolrail");
            _options = Widgets.Box("sw-options", "sw-hidden");
            _toasts = Passive(Widgets.Box("sw-toasts"));
            _viewport.Add(_overlay);
            _viewport.Add(_toolRail);
            _viewport.Add(_options);
            _viewport.Add(_toasts);

            middle.Add(_side);
            middle.Add(_viewport);
            middle.Add(_inspector);
            _shell.Add(_topBar);
            _shell.Add(middle);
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
