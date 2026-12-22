using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Keeps the corner of the view beside an open page of the dock, not under it.
    internal sealed class CornerPresenter : ILateTickable
    {
        private const float Margin = 24f;

        private readonly IUiLayout _layout;
        private float _edge;

        public CornerPresenter(IUiLayout layout)
        {
            _layout = layout;
        }

        public void LateTick()
        {
            var page = _layout.Flyout;
            var edge = page.ClassListContains("sw-hidden") || !(page.layout.width > 1f) ? 0f : page.layout.xMax;
            // On a phone the page is as wide as the screen, and there is no beside.
            if (edge > _layout.Viewport.layout.width * 0.6f) edge = 0f;
            if (Mathf.Abs(edge - _edge) < 0.5f) return;
            _edge = edge;
            _layout.Corner.style.left = edge > 0f ? new StyleLength(edge + Margin) : new StyleLength(StyleKeyword.Null);
        }
    }
}
