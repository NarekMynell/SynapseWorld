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

        private readonly float[] _lengths = { 0.01f, 0.02f, 0.05f, 0.1f, 0.2f, 0.5f, 1f, 2f, 5f, 10f, 20f, 50f, 100f };
        private readonly IUiLayout _layout;
        private readonly ICameraRig _rig;
        private VisualElement _bar;
        private Label _text;
        private float _shown;

        public ScaleBarPresenter(IUiLayout layout, ICameraRig rig)
        {
            _layout = layout;
            _rig = rig;
        }

        public void Start()
        {
            var scale = Widgets.Box("sw-scale");
            scale.pickingMode = PickingMode.Ignore;
            _bar = Widgets.Box("sw-scale-bar");
            _text = Widgets.Text(string.Empty, "sw-scale-text");
            scale.Add(_bar);
            scale.Add(_text);
            _layout.Overlay.Add(scale);
        }

        public void LateTick()
        {
            var panel = _layout.Overlay.panel;
            if (panel == null) return;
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
    }
}
