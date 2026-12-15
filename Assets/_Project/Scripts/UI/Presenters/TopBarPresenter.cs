using SynapseWorld.Audio;
using SynapseWorld.Interaction;
using SynapseWorld.Simulation;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Across the top: the clock and its speed on the left, how the animals are shown in the middle, and the view's
    // switches on the right.
    internal sealed class TopBarPresenter : IStartable, ITickable
    {
        private readonly float[] _speeds = { 0.1f, 0.25f, 0.5f, 1f, 2f };
        private readonly IUiLayout _layout;
        private readonly ISimulationClock _clock;
        private readonly ISimulationControl _control;
        private readonly ISoundscape _sound;
        private readonly ICameraRig _rig;
        private readonly INeuralView _neural;
        private readonly IMarkers _markers;
        private readonly IHelpView _help;
        private readonly Button[] _speedButtons = new Button[5];
        private Label _clockLabel, _factorLabel;
        private Button _natural, _nervous, _markerButton, _monitorButton, _panelButton;
        private GlyphElement _playGlyph;
        private float _refresh;

        public TopBarPresenter(IUiLayout layout, ISimulationClock clock, ISimulationControl control, ISoundscape sound, ICameraRig rig, INeuralView neural,
            IMarkers markers, IHelpView help)
        {
            _layout = layout;
            _clock = clock;
            _control = control;
            _sound = sound;
            _rig = rig;
            _neural = neural;
            _markers = markers;
            _help = help;
        }

        public void Start()
        {
            var bar = _layout.TopBar;
            var left = Widgets.Box("sw-cluster");
            var brand = Widgets.Box("sw-brand");
            var logo = new GlyphElement(Glyph.Logo);
            logo.style.color = new StyleColor(new UnityEngine.Color(0.95f, 0.64f, 0.24f));
            brand.Add(logo);
            brand.Add(Widgets.Text("SynapseWorld", "sw-brand-name"));
            left.Add(brand);
            left.Add(Widgets.Box("sw-divider"));
            var play = Widgets.Button(Glyph.Pause, null, "Pause or resume the simulation (Space)", TogglePause);
            _playGlyph = play.Q<GlyphElement>();
            left.Add(play);
            var speed = Widgets.Box("sw-segment");
            for (var i = 0; i < _speeds.Length; i++)
            {
                var value = _speeds[i];
                _speedButtons[i] = Widgets.Button(null, value < 1f ? $"{value:0.##}×" : $"{value:0}×", $"Run at {value}× real time ({i + 1})", () => SetSpeed(value));
                speed.Add(_speedButtons[i]);
            }

            left.Add(speed);
            left.Add(Widgets.Box("sw-divider"));
            _clockLabel = Widgets.Text("00:00.0", "sw-mono", "sw-clock");
            _clockLabel.tooltip = "Simulated time since the tank was started";
            _factorLabel = Widgets.Text(string.Empty, "sw-mono", "sw-rtf", "sw-faint");
            _factorLabel.tooltip = "Simulated seconds per real second. Below the chosen speed, the computer cannot keep up and time slows rather than skip neural steps.";
            left.Add(_clockLabel);
            left.Add(_factorLabel);
            bar.Add(left);

            var view = Widgets.Box("sw-segment");
            _natural = Widgets.Button(null, "Natural", "Show the animals as they look (N)", () => Show(false));
            _nervous = Widgets.Button(Glyph.Neural, "Nervous system", "Dim the tank and show every cell of the nervous systems, lit by its activity (N)", () => Show(true));
            view.Add(_natural);
            view.Add(_nervous);
            bar.Add(view);

            var right = Widgets.Box("sw-cluster");
            _markerButton = Widgets.Button(Glyph.Follow, "Markers", "Ring each animal that is too small to see at this distance", _markers.Toggle);
            _monitorButton = Widgets.Button(Glyph.Sound, "Bio-acoustics", "Hear the vibrations the animals make in the substrate and the water (M)", () => _sound.BioacousticMonitor = !_sound.BioacousticMonitor);
            _panelButton = Widgets.Button(null, "Panels", "Hide or show the side panels (Tab)", () => _layout.ShowPanels(!_layout.PanelsShown));
            right.Add(_markerButton);
            right.Add(_monitorButton);
            right.Add(Widgets.Box("sw-divider"));
            right.Add(Widgets.Button(Glyph.Overview, null, "Whole tank (Home)", _rig.Overview));
            right.Add(_panelButton);
            right.Add(Widgets.Button(Glyph.Help, null, "Controls and notes on the science (?)", _help.Toggle));
            bar.Add(right);
            SetSpeed(1f);
        }

        public void Tick()
        {
            _refresh -= UnityEngine.Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.1f;
            var t = _clock.Time;
            var minutes = (int)(t / 60.0);
            _clockLabel.text = $"{minutes:00}:{t - minutes * 60.0:00.0}";
            _factorLabel.text = _clock.IsPaused ? "paused" : $"{_clock.RealTimeFactor:0.00}× real time";
            _playGlyph.Set(_clock.IsPaused ? Glyph.Play : Glyph.Pause);
            Widgets.SetOn(_natural, !_neural.IsOn);
            Widgets.SetOn(_nervous, _neural.IsOn);
            Widgets.SetOn(_markerButton, _markers.Shown);
            Widgets.SetOn(_monitorButton, _sound.BioacousticMonitor);
            Widgets.SetOn(_panelButton, _layout.PanelsShown);
        }

        private void Show(bool nervous)
        {
            if (_neural.IsOn != nervous) _neural.Toggle();
        }

        private void TogglePause() => _control.SetPaused(!_clock.IsPaused);

        private void SetSpeed(float speed)
        {
            _control.SetSpeed(speed);
            for (var i = 0; i < _speeds.Length; i++) Widgets.SetOn(_speedButtons[i], UnityEngine.Mathf.Approximately(_speeds[i], speed));
        }
    }
}
