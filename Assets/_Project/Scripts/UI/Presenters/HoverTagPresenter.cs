using SynapseWorld.Interaction;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // A small label beside the animal under the pointer.
    internal sealed class HoverTagPresenter : IStartable, ILateTickable
    {
        private readonly IUiLayout _layout;
        private readonly ISelection _selection;
        private readonly ICameraRig _rig;
        private VisualElement _tag;
        private Label _name, _state;

        public HoverTagPresenter(IUiLayout layout, ISelection selection, ICameraRig rig)
        {
            _layout = layout;
            _selection = selection;
            _rig = rig;
        }

        public void Start()
        {
            _tag = Widgets.Box("sw-tag", "sw-hidden");
            _tag.pickingMode = PickingMode.Ignore;
            _name = Widgets.Text(string.Empty, "sw-title");
            _state = Widgets.Text(string.Empty, "sw-card-meta");
            _tag.Add(_name);
            _tag.Add(_state);
            _layout.Overlay.Add(_tag);
        }

        public void LateTick()
        {
            var organism = _selection.Hovered;
            var visible = organism != null && _layout.Root.panel != null;
            _tag.EnableInClassList("sw-hidden", !visible);
            if (!visible) return;
            var screen = _rig.Camera.WorldToScreenPoint(organism.Position);
            if (screen.z <= 0f)
            {
                _tag.EnableInClassList("sw-hidden", true);
                return;
            }

            var point = RuntimePanelUtils.ScreenToPanel(_layout.Root.panel, new Vector2(screen.x, Screen.height - screen.y));
            _tag.style.left = point.x + 14f;
            _tag.style.top = point.y - 10f;
            _name.text = organism.Label;
            _state.text = organism.Behaviour;
        }
    }
}
