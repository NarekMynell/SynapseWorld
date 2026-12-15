using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Shows an element's tooltip after the pointer has rested on it. Runtime panels have no tooltips of their own.
    internal sealed class TooltipPresenter : IStartable, ITickable
    {
        private const float Delay = 0.45f;

        private readonly IUiLayout _layout;
        private VisualElement _target;
        private Label _tip;
        private float _rested;

        public TooltipPresenter(IUiLayout layout) => _layout = layout;

        public void Start()
        {
            _tip = Widgets.Text(string.Empty, "sw-tip", "sw-hidden");
            _layout.Root.Add(_tip);
            _layout.Root.RegisterCallback<PointerOverEvent>(e => Aim(e.target as VisualElement), TrickleDown.TrickleDown);
            _layout.Root.RegisterCallback<PointerDownEvent>(_ => Aim(null), TrickleDown.TrickleDown);
            _layout.Root.RegisterCallback<PointerLeaveEvent>(_ => Aim(null));
        }

        public void Tick()
        {
            if (_target == null || _target.panel == null)
            {
                _tip.EnableInClassList("sw-hidden", true);
                return;
            }

            _rested += Time.unscaledDeltaTime;
            if (_rested < Delay || !_tip.ClassListContains("sw-hidden")) return;
            _tip.text = _target.tooltip;
            var root = _layout.Root;
            var bound = root.WorldToLocal(_target.worldBound);
            var below = bound.yMax + 6f;
            _tip.style.left = Mathf.Clamp(bound.xMin, 4f, Mathf.Max(4f, root.layout.width - 288f));
            _tip.style.top = below + 60f > root.layout.height ? bound.yMin - 34f : below;
            _tip.EnableInClassList("sw-hidden", false);
        }

        // The nearest ancestor that has a tooltip is the one the pointer is resting on.
        private void Aim(VisualElement element)
        {
            while (element != null && string.IsNullOrEmpty(element.tooltip)) element = element.parent;
            if (element == _target) return;
            _target = element;
            _rested = 0f;
            _tip.EnableInClassList("sw-hidden", true);
        }
    }
}
