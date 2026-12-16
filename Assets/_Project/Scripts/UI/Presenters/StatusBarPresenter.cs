using SynapseWorld.Interaction;
using SynapseWorld.Simulation;
using UnityEngine;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The line under the view: what the mouse does here, and how well the computer keeps up. It also tells the camera
    // which part of the screen is the view.
    internal sealed class StatusBarPresenter : IStartable, ITickable
    {
        private readonly IUiLayout _layout;
        private readonly IViewport _viewport;
        private readonly ICameraRig _rig;
        private readonly ISelection _selection;
        private readonly IToolbox _tools;
        private readonly IPlacement _placement;
        private readonly ISimulationClock _clock;
        private Label _hint, _pace, _rate;
        private Rect _area;
        private float _refresh, _frames, _elapsed;

        public StatusBarPresenter(IUiLayout layout, IViewport viewport, ICameraRig rig, ISelection selection, IToolbox tools, IPlacement placement, ISimulationClock clock)
        {
            _layout = layout;
            _viewport = viewport;
            _rig = rig;
            _selection = selection;
            _tools = tools;
            _placement = placement;
            _clock = clock;
        }

        public void Start()
        {
            var status = _layout.Status;
            _hint = Widgets.Text(string.Empty, "sw-status-hint");
            status.Add(_hint);
            var right = Widgets.Box("sw-status-group");
            _pace = Widgets.Text(string.Empty, "sw-mono", "sw-status-item");
            _rate = Widgets.Text(string.Empty, "sw-mono", "sw-status-item");
            right.Add(_pace);
            right.Add(_rate);
            right.tooltip = "Simulated seconds per real second, and pictures drawn per second. When the computer cannot keep up, time in the tank slows; no neural step is skipped.";
            status.Add(right);
        }

        public void Tick()
        {
            FitCamera();
            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            _refresh -= Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.2f;
            _hint.text = Hint();
            _pace.text = _clock.IsPaused ? "paused" : $"{_clock.RealTimeFactor:0.00}× real time";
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
            if (_placement.Armed != null || _tools.Active != ToolKind.Select) return "Right-drag moves the view, the wheel zooms, Esc puts down what is in the hand";
            if (_selection.Hovered != null && _selection.Hovered != _rig.Followed) return "Click to select, double-click to follow";
            if (_selection.HoveredThing != null) return "Drag to move it, click to see what it is";
            return _rig.IsFollowing
                ? "Drag turns round the animal, the wheel sets the distance, right-drag or Esc lets it go"
                : "Drag turns the view, right-drag moves it, the wheel goes to the pointer, double-click flies there";
        }
    }
}
