using SynapseWorld.Audio;
using SynapseWorld.Interaction;
using SynapseWorld.Simulation;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // Across the top: how the animals are shown, how time runs, and the few switches that belong to the whole tank.
    internal sealed class TopBarPresenter : IStartable, ITickable
    {
        private readonly (float Speed, string Name)[] _speeds = { (0.1f, "1/10"), (0.5f, "1/2"), (1f, "1×"), (2f, "2×") };
        private readonly IUiLayout _layout;
        private readonly ISimulationClock _clock;
        private readonly ISimulationControl _control;
        private readonly ISoundscape _sound;
        private readonly ICameraRig _rig;
        private readonly INeuralView _neural;
        private readonly IHelpView _help;
        private Button[] _speedButtons;
        private Label _time;
        private Button _natural, _nervous, _monitor;
        private GlyphElement _playGlyph;
        private float _refresh;

        public TopBarPresenter(IUiLayout layout, ISimulationClock clock, ISimulationControl control, ISoundscape sound, ICameraRig rig, INeuralView neural,
            IHelpView help)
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
            var brand = Widgets.Box("sw-brand");
            var logo = new GlyphElement(Glyph.Logo);
            logo.AddToClassList("sw-brand-mark");
            brand.Add(logo);
            brand.Add(Widgets.Text("SynapseWorld", "sw-brand-name"));
            bar.Add(brand);

            var view = Widgets.Box("sw-segment");
            _natural = Widgets.Button(null, "Natural view", "The animals as they look (N)", () => Show(false));
            _nervous = Widgets.Button(Glyph.Neural, "Nervous system", "Every nerve cell inside the animals, lit by its activity (N)", () => Show(true));
            view.Add(_natural);
            view.Add(_nervous);
            bar.Add(view);

            var right = Widgets.Box("sw-cluster");
            _time = Widgets.Text("00:00", "sw-mono", "sw-clock");
            _time.pickingMode = PickingMode.Position;
            _time.tooltip = "Time in the tank since it was started";
            right.Add(_time);
            var play = Widgets.Button(Glyph.Pause, null, "Stop or run time (Space)", TogglePause, "sw-flat");
            _playGlyph = play.Q<GlyphElement>();
            right.Add(play);
            var speed = Widgets.Box("sw-segment");
            _speedButtons = new Button[_speeds.Length];
            for (var i = 0; i < _speeds.Length; i++)
            {
                var value = _speeds[i].Speed;
                _speedButtons[i] = Widgets.Button(null, _speeds[i].Name, value < 1f ? "Slow motion" : value > 1f ? "Faster than life" : "As fast as life", () => _control.SetSpeed(value));
                speed.Add(_speedButtons[i]);
            }

            right.Add(speed);
            right.Add(Widgets.Box("sw-divider"));
            _monitor = Widgets.Button(Glyph.Sound, null, "Hear the animals: the vibrations of their steps, wings and swimming (M)", () => _sound.BioacousticMonitor = !_sound.BioacousticMonitor, "sw-flat");
            right.Add(_monitor);
            right.Add(Widgets.Button(Glyph.Tank, null, "Show the whole tank (Home)", _rig.Overview, "sw-flat"));
            right.Add(Widgets.Button(Glyph.Help, null, "Controls, and how it works (?)", _help.Toggle, "sw-flat"));
            bar.Add(right);
        }

        public void Tick()
        {
            _refresh -= UnityEngine.Time.unscaledDeltaTime;
            if (_refresh > 0f) return;
            _refresh = 0.1f;
            var t = (int)_clock.Time;
            _time.text = $"{t / 60:00}:{t % 60:00}";
            _playGlyph.Set(_clock.IsPaused ? Glyph.Play : Glyph.Pause);
            Widgets.SetOn(_natural, !_neural.IsOn);
            Widgets.SetOn(_nervous, _neural.IsOn);
            Widgets.SetOn(_monitor, _sound.BioacousticMonitor);
            for (var i = 0; i < _speeds.Length; i++) Widgets.SetOn(_speedButtons[i], UnityEngine.Mathf.Approximately(_speeds[i].Speed, _clock.RequestedSpeed));
        }

        private void Show(bool nervous)
        {
            if (_neural.IsOn != nervous) _neural.Toggle();
        }

        private void TogglePause() => _control.SetPaused(!_clock.IsPaused);
    }
}
