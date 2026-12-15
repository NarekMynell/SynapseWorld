using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The line under the view: what the pointer would do here, how wide the field of view is, how many animals there
    // are and how fast the picture is drawn. It also tells the camera which part of the screen is the view.
    internal sealed class StatusBarPresenter : IStartable, ITickable
    {
        private readonly IUiLayout _layout;
        private readonly IViewport _viewport;
        private readonly ICameraRig _rig;
        private readonly ISelection _selection;
        private readonly IToolbox _tools;
        private readonly IPlacement _placement;
        private readonly IPropGrab _grab;
        private readonly IOrganismRegistry _registry;
        private Label _hint, _field, _count, _rate;
        private Rect _area;
        private float _refresh, _frames, _elapsed;

        public StatusBarPresenter(IUiLayout layout, IViewport viewport, ICameraRig rig, ISelection selection, IToolbox tools, IPlacement placement,
            IPropGrab grab, IOrganismRegistry registry)
        {
            _layout = layout;
            _viewport = viewport;
            _rig = rig;
            _selection = selection;
            _tools = tools;
            _placement = placement;
            _grab = grab;
            _registry = registry;
        }

        public void Start()
        {
            var status = _layout.Status;
            _hint = Widgets.Text(string.Empty, "sw-status-hint");
            status.Add(_hint);
            var right = Widgets.Box("sw-status-group");
            _field = Widgets.Text(string.Empty, "sw-mono", "sw-status-item");
            _count = Widgets.Text(string.Empty, "sw-mono", "sw-status-item");
            _rate = Widgets.Text(string.Empty, "sw-mono", "sw-status-item");
            right.Add(_field);
            right.Add(_count);
            right.Add(_rate);
            status.Add(right);
        }

        public void Tick()
        {
            FitCamera();
            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.25f;
            _hint.text = Hint();
            var width = 2f * _rig.Distance * Mathf.Tan(_rig.Camera.fieldOfView * 0.5f * Mathf.Deg2Rad) * _rig.Camera.aspect;
            _field.text = width < 1f ? $"field {width * 1000f:0} µm" : $"field {width:0.#} mm";
            _count.text = $"{_registry.Organisms.Count} animals";
            if (_elapsed < 0.5f) return;
            _rate.text = $"{_frames / _elapsed:0} fps";
            _frames = 0f;
            _elapsed = 0f;
        }

        private void FitCamera()
        {
            var view = _layout.Viewport;
            var root = _layout.Root;
            if (view.panel == null || root.layout.height <= 0f) return;
            var bound = view.worldBound;
            var scale = Screen.height / root.layout.height;
            var area = new Rect(bound.xMin * scale, (root.layout.height - bound.yMax) * scale, bound.width * scale, bound.height * scale);
            if (area == _area) return;
            _area = area;
            _viewport.SetArea(area);
        }

        private string Hint()
        {
            if (_placement.Armed != null) return $"Click in the tank to put a {_placement.Armed.CommonName.ToLowerInvariant()} there · Esc to cancel";
            if (_grab.Held != null) return $"Carrying {_grab.Held.Label.ToLowerInvariant()} · release to put it down";
            if (_tools.Active != ToolKind.Select) return "Esc or V returns to the pointer · right-drag moves the view · wheel zooms";
            if (_selection.Hovered != null) return $"{_selection.Hovered.Label} · click to select · double-click to pin the camera";
            if (_grab.Hovered != null) return $"{_grab.Hovered.Label} · drag to move it";
            return _rig.IsFollowing
                ? "Pinned · drag to turn round the animal · wheel sets the distance · Esc releases"
                : "Drag to turn the view about the point under the pointer · right-drag moves it · wheel zooms · double-click flies there";
        }
    }
}
