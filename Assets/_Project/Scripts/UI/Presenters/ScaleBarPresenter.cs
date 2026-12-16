using SynapseWorld.Interaction;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The scale bar of a microscope picture: how long a round number of millimetres or micrometres is at the distance
    // the view is centred on.
    internal sealed class ScaleBarPresenter : IStartable, ILateTickable
    {
        private const float ShortestBar = 72f;
        private const float Margin = 24f;

        private readonly float[] _lengths = { 0.01f, 0.02f, 0.05f, 0.1f, 0.2f, 0.5f, 1f, 2f, 5f, 10f, 20f, 50f, 100f };
        private readonly IUiLayout _layout;
        private readonly ICameraRig _rig;
        private VisualElement _scale;
        private VisualElement _bar;
        private Label _text;
        private float _shown;
        private float _edge;

        public ScaleBarPresenter(IUiLayout layout, ICameraRig rig)
        {
            _layout = layout;
            _rig = rig;
        }

        public void Start()
        {
            _scale = Widgets.Box("sw-scale");
            _scale.pickingMode = PickingMode.Ignore;
            _bar = Widgets.Box("sw-scale-bar");
            _text = Widgets.Text(string.Empty, "sw-scale-text");
            _scale.Add(_bar);
            _scale.Add(_text);
            _layout.Overlay.Add(_scale);
        }

        public void LateTick()
        {
            var panel = _layout.Overlay.panel;
            if (panel == null) return;
            StayClear();
            var camera = _rig.Camera;
            var screenPerPanel = Screen.height / Mathf.Max(1f, panel.visualTree.layout.height);
            var perPixel = 2f * _rig.Distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, camera.pixelHeight) * screenPerPanel;
            if (float.IsNaN(perPixel) || Mathf.Abs(perPixel - _shown) < perPixel * 1e-3f) return;
            _shown = perPixel;
            var length = _lengths[_lengths.Length - 1];
            foreach (var candidate in _lengths)
            {
                if (candidate / perPixel < ShortestBar) continue;
                length = candidate;
                break;
            }

            _bar.style.width = length / perPixel;
            _text.text = length < 1f ? $"{length * 1000f:0} µm" : $"{length:0} mm";
        }

        // Beside an open page of the dock, not under it.
        private void StayClear()
        {
            var page = _layout.Flyout;
            var edge = page.ClassListContains("sw-hidden") || !(page.layout.width > 1f) ? 0f : page.layout.xMax;
            // On a phone the page is as wide as the screen, and there is no beside.
            if (edge > _layout.Overlay.layout.width * 0.6f) edge = 0f;
            if (Mathf.Abs(edge - _edge) < 0.5f) return;
            _edge = edge;
            _scale.style.left = edge > 0f ? new StyleLength(edge + Margin) : new StyleLength(StyleKeyword.Null);
        }
    }
}
