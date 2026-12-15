using SynapseWorld.Audio;
using SynapseWorld.Interaction;
using SynapseWorld.Simulation;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Brand, simulated time, achieved real-time factor, transport, and the view switches.
    internal sealed class TopBarPresenter : IStartable, ITickable
    {
        private static readonly float[] Speeds = { 0.1f, 0.25f, 0.5f, 1f, 2f };

        private readonly IUiLayout _layout;
        private readonly ISimulationClock _clock;
        private readonly ISimulationControl _control;
        private readonly ISoundscape _sound;
        private readonly ICameraRig _rig;
        private readonly INeuralView _neural;
        private readonly IHelpView _help;
        private readonly Button[] _speedButtons = new Button[Speeds.Length];
        private Label _clockLabel, _factorLabel;
        private Button _play, _neuralButton, _monitorButton;
        private GlyphElement _playGlyph;
        private float _refresh;

        public TopBarPresenter(IUiLayout layout, ISimulationClock clock, ISimulationControl control, ISoundscape sound, ICameraRig rig, INeuralView neural, IHelpView help)
        {
            _layout = layout;
            _clock = clock;
            _control = control;
            _sound = sound;
            _rig = rig;
            _neural = neural;
            _help = help;
        }

        public void Start()
        {
            var bar = _layout.TopBar;
            var left = Widgets.Box("sw-cluster", "sw-panel");
            var brand = Widgets.Box("sw-brand");
            var logo = new GlyphElement(Glyph.Logo);
            logo.style.color = new StyleColor(new UnityEngine.Color(1f, 0.54f, 0.24f));
            brand.Add(logo);
            brand.Add(Widgets.Text("SynapseWorld", "sw-brand-name", "sw-medium"));
            left.Add(brand);
            left.Add(Widgets.Box("sw-divider"));
            _play = Widgets.Button(Glyph.Pause, null, "Pause or resume (Space)", TogglePause);
            _playGlyph = _play.Q<GlyphElement>();
            left.Add(_play);
            var segment = Widgets.Box("sw-segment");
            for (var i = 0; i < Speeds.Length; i++)
            {
                var speed = Speeds[i];
                _speedButtons[i] = Widgets.Button(null, speed < 1f ? $"{speed:0.##}×" : $"{speed:0}×", $"Simulation speed {speed}× real time ({i + 1})", () => SetSpeed(speed));
                segment.Add(_speedButtons[i]);
            }

            left.Add(segment);
            left.Add(Widgets.Box("sw-divider"));
            _clockLabel = Widgets.Text("T+ 00:00.0", "sw-mono", "sw-clock");
            _factorLabel = Widgets.Text("1.00× real time", "sw-mono", "sw-rtf", "sw-faint");
            left.Add(_clockLabel);
            left.Add(_factorLabel);
            bar.Add(left);

            var right = Widgets.Box("sw-cluster", "sw-panel");
            _neuralButton = Widgets.Button(Glyph.Neural, "Nervous system", "Show the selected animal's nervous system with live activity (N)", () => _neural.Toggle());
            _monitorButton = Widgets.Button(Glyph.Sound, "Bio-acoustics", "Hear substrate and water vibrations made by the animals (M)", () => _sound.BioacousticMonitor = !_sound.BioacousticMonitor);
            right.Add(_neuralButton);
            right.Add(_monitorButton);
            right.Add(Widgets.Button(Glyph.Overview, null, "Whole habitat (Home)", _rig.Overview));
            right.Add(Widgets.Button(Glyph.Help, null, "Controls and science notes (?)", _help.Toggle));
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
            _clockLabel.text = $"T+ {minutes:00}:{t - minutes * 60.0:00.0}";
            _factorLabel.text = _clock.IsPaused ? "paused" : $"{_clock.RealTimeFactor:0.00}× real time";
            _playGlyph.Set(_clock.IsPaused ? Glyph.Play : Glyph.Pause);
            Widgets.SetOn(_neuralButton, _neural.IsOn);
            Widgets.SetOn(_monitorButton, _sound.BioacousticMonitor);
        }

        private void TogglePause() => _control.SetPaused(!_clock.IsPaused);

        private void SetSpeed(float speed)
        {
            _control.SetSpeed(speed);
            for (var i = 0; i < Speeds.Length; i++) Widgets.SetOn(_speedButtons[i], UnityEngine.Mathf.Approximately(Speeds[i], speed));
        }
    }
}
