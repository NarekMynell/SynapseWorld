using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // On a screen too narrow for the three columns the bar keeps only its icons, and the side panels start hidden so the
    // tank has the whole screen; the Panels button brings them back.
    internal sealed class CompactPresenter : ITickable
    {
        // Interface units: the layout is scaled with the screen, so this is a narrow window, not a count of pixels.
        private const float NarrowWidth = 1100f;

        private readonly IUiLayout _layout;
        private bool _compact;
        private bool _decided;

        public CompactPresenter(IUiLayout layout) => _layout = layout;

        public void Tick()
        {
            var root = _layout.Root;
            if (root == null || root.panel == null) return;
            var width = root.layout.width;
            if (float.IsNaN(width) || width <= 0f) return;
            var compact = width < NarrowWidth;
            if (_decided && compact == _compact) return;
            _decided = true;
            _compact = compact;
            root.EnableInClassList("sw-compact", compact);
            if (compact) _layout.ShowPanels(false);
        }
    }
}
