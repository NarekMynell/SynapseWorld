using SynapseWorld.UI.Configs;
using UnityEngine.UIElements;

namespace SynapseWorld.UI
{
    internal sealed class UiLayout : IUiLayout
    {
        private readonly IUiRoot _root;
        private readonly UiConfig _config;
        private VisualElement _shell, _topBar, _rail, _inspector, _dock, _toasts, _overlay;

        public UiLayout(IUiRoot root, UiConfig config)
        {
            _root = root;
            _config = config;
        }

        public VisualElement Root => Shell();

        public VisualElement TopBar => Built() ? _topBar : null;

        public VisualElement Rail => Built() ? _rail : null;

        public VisualElement Inspector => Built() ? _inspector : null;

        public VisualElement Dock => Built() ? _dock : null;

        public VisualElement Toasts => Built() ? _toasts : null;

        public VisualElement Overlay => Built() ? _overlay : null;

        private bool Built() => Shell() != null;

        private VisualElement Shell()
        {
            if (_shell != null) return _shell;
            var document = _root.Root;
            document.styleSheets.Add(_config.Styles);
            document.pickingMode = PickingMode.Ignore;
            _shell = Widgets.Box("sw-root", "sw-layer");
            _shell.pickingMode = PickingMode.Ignore;
            document.Add(_shell);
            _topBar = Widgets.Box("sw-topbar");
            _topBar.pickingMode = PickingMode.Ignore;
            _rail = Widgets.Box("sw-rail", "sw-panel");
            _inspector = Widgets.Box("sw-inspector", "sw-panel");
            var dockRow = Widgets.Box("sw-dock-row");
            dockRow.pickingMode = PickingMode.Ignore;
            _dock = Widgets.Box("sw-dock", "sw-panel");
            dockRow.Add(_dock);
            _toasts = Widgets.Box("sw-toasts");
            _toasts.pickingMode = PickingMode.Ignore;
            _overlay = Widgets.Box("sw-layer");
            _overlay.pickingMode = PickingMode.Ignore;
            _shell.Add(_topBar);
            _shell.Add(_rail);
            _shell.Add(_inspector);
            _shell.Add(dockRow);
            _shell.Add(_toasts);
            _shell.Add(_overlay);
            return _shell;
        }
    }
}
