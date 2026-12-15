using System.Collections.Generic;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Marks drawn over the view: a ring and a name where an animal is, only while it is being pointed out from the
    // list and for a few seconds after it was picked there, and a scale bar that reads the size of things at the
    // focus distance.
    internal sealed class MarkerPresenter : IMarkers, IStartable, ILateTickable
    {
        private const float ScaleBarTarget = 120f;
        private const float HighlightSeconds = 3f;

        private readonly float[] _lengths = { 0.01f, 0.02f, 0.05f, 0.1f, 0.2f, 0.5f, 1f, 2f, 5f, 10f, 20f, 50f, 100f };
        private readonly IUiLayout _layout;
        private readonly IOrganismRegistry _registry;
        private readonly ISelection _selection;
        private readonly ICameraRig _rig;
        private readonly Dictionary<IOrganism, float> _until = new Dictionary<IOrganism, float>();
        private readonly List<IOrganism> _expired = new List<IOrganism>();
        private readonly List<(MarkerElement Ring, Label Name)> _pool = new List<(MarkerElement, Label)>();
        private VisualElement _bar;
        private Label _barText;

        public MarkerPresenter(IUiLayout layout, IOrganismRegistry registry, ISelection selection, ICameraRig rig)
        {
            _layout = layout;
            _registry = registry;
            _selection = selection;
            _rig = rig;
        }

        private IOrganism _pointed;

        public void Highlight(IOrganism organism)
        {
            if (organism != null) _until[organism] = Time.unscaledTime + HighlightSeconds;
        }

        public void Point(IOrganism organism) => _pointed = organism;

        public void Start()
        {
            var scale = Widgets.Box("sw-scale");
            scale.pickingMode = PickingMode.Ignore;
            _bar = Widgets.Box("sw-scale-bar");
            _barText = Widgets.Text(string.Empty, "sw-scale-text");
            scale.Add(_bar);
            scale.Add(_barText);
            _layout.Overlay.Add(scale);
        }

        public void LateTick()
        {
            var overlay = _layout.Overlay;
            var panel = overlay.panel;
            if (panel == null) return;
            var camera = _rig.Camera;
            var perPixel = PanelMillimetresPerPixel(camera, panel);
            ShowScale(perPixel);

            var used = 0;
            _expired.Clear();
            foreach (var pair in _until) if (pair.Value < Time.unscaledTime) _expired.Add(pair.Key);
            foreach (var gone in _expired) _until.Remove(gone);
            var organisms = _registry.Organisms;
            for (var i = 0; i < organisms.Count; i++)
            {
                var organism = organisms[i];
                // A pinned animal fills the view; nothing needs to point at it.
                if (organism == _rig.Followed) continue;
                if (organism != _pointed && !_until.ContainsKey(organism)) continue;
                var screen = camera.WorldToScreenPoint(organism.Position);
                if (screen.z <= 0f || !camera.pixelRect.Contains(screen)) continue;

                var (ring, name) = Take(used++, overlay);
                var point = overlay.WorldToLocal(RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screen.x, Screen.height - screen.y)));
                ring.style.left = point.x;
                ring.style.top = point.y;
                ring.EnableInClassList("sw-on", organism == _selection.Selected);
                name.text = organism.Label;
            }

            for (var i = used; i < _pool.Count; i++) _pool[i].Ring.EnableInClassList("sw-hidden", true);
        }

        private (MarkerElement Ring, Label Name) Take(int index, VisualElement overlay)
        {
            if (index >= _pool.Count)
            {
                var ring = new MarkerElement();
                var name = Widgets.Text(string.Empty, "sw-marker-name");
                ring.Add(name);
                overlay.Add(ring);
                _pool.Add((ring, name));
            }

            _pool[index].Ring.EnableInClassList("sw-hidden", false);
            return _pool[index];
        }

        // Millimetres of the world one panel pixel covers at the distance the camera is looking from.
        private float PanelMillimetresPerPixel(Camera camera, IPanel panel)
        {
            var screenPerPanel = Screen.height / Mathf.Max(1f, panel.visualTree.layout.height);
            var perScreenPixel = 2f * _rig.Distance * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(1, camera.pixelHeight);
            return perScreenPixel * screenPerPanel;
        }

        private void ShowScale(float perPixel)
        {
            var length = _lengths[_lengths.Length - 1];
            foreach (var candidate in _lengths)
            {
                if (candidate / perPixel < ScaleBarTarget * 0.6f) continue;
                length = candidate;
                break;
            }

            _bar.style.width = length / perPixel;
            _barText.text = length < 1f ? $"{length * 1000f:0} µm" : $"{length:0} mm";
        }
    }
}
