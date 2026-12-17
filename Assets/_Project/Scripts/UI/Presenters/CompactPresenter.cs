using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // On a small screen the bar keeps its icons and drops the words, and the panels leave more room for the tank. Where
    // the subject panel and the animal's panel together would leave less than a quarter of the width for the tank, only
    // the one opened or chosen last stays: an animal chosen closes the subject panel, a subject opened puts the animal's
    // panel behind it until the subject is closed.
    internal sealed class CompactPresenter : ITickable
    {
        // Interface units: the layout is scaled with the screen, so this is a narrow window, not a count of pixels.
        private const float NarrowWidth = 1100f;
        private const string Covered = "sw-covered";
        private const float LeastView = 0.25f;

        private readonly IUiLayout _layout;
        private readonly ISelection _selection;
        private readonly IDockView _dock;
        private bool _compact;
        private bool _decided;
        private bool _flyoutWasOpen;
        private bool _inspectorWasOpen;
        private bool _flyoutLatest;
        private IOrganism _chosen;
        private float _width;

        public CompactPresenter(IUiLayout layout, ISelection selection, IDockView dock)
        {
            _layout = layout;
            _selection = selection;
            _dock = dock;
        }

        public void Tick()
        {
            var root = _layout.Root;
            if (root == null || root.panel == null) return;
            var width = root.layout.width;
            if (float.IsNaN(width) || width <= 0f) return;
            var compact = width < NarrowWidth;
            if (!_decided || compact != _compact)
            {
                _decided = true;
                _compact = compact;
                root.EnableInClassList("sw-compact", compact);
            }

            KeepApart(width);
        }

        private void KeepApart(float width)
        {
            var flyout = _layout.Flyout;
            var inspector = _layout.Inspector;
            var flyoutOpen = _dock.IsOpen;
            var inspectorOpen = !inspector.ClassListContains("sw-hidden");
            var chosen = _selection.Selected;
            if (flyoutOpen && !_flyoutWasOpen) _flyoutLatest = true;
            if ((inspectorOpen && !_inspectorWasOpen) || (chosen != null && chosen != _chosen)) _flyoutLatest = false;
            _flyoutWasOpen = flyoutOpen;
            _inspectorWasOpen = inspectorOpen;
            _chosen = chosen;

            // While the animal's panel waits behind the other it cannot be measured; a new width measures it again.
            var crowded = flyoutOpen && inspectorOpen && width == _width && inspector.ClassListContains(Covered);
            _width = width;
            if (!crowded && flyoutOpen && inspectorOpen)
            {
                var left = flyout.worldBound;
                var right = inspector.worldBound;
                crowded = left.width > 0f && right.width > 0f && right.xMin - left.xMax < width * LeastView;
            }

            if (crowded && !_flyoutLatest)
            {
                _dock.Close();
                crowded = false;
            }

            inspector.EnableInClassList(Covered, crowded);
        }
    }
}
