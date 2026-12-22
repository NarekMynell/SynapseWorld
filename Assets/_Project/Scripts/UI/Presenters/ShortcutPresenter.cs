using SynapseWorld.Audio;
using SynapseWorld.Simulation;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The few keys that save a trip to the bar. Everything they do has a button.
    internal sealed class ShortcutPresenter : ITickable
    {
        private readonly ISimulationClock _clock;
        private readonly ISimulationControl _control;
        private readonly INeuralView _neural;
        private readonly ISoundscape _sound;
        private readonly IHelpView _help;

        public ShortcutPresenter(ISimulationClock clock, ISimulationControl control, INeuralView neural, ISoundscape sound, IHelpView help)
        {
            _clock = clock;
            _control = control;
            _neural = neural;
            _sound = sound;
            _help = help;
        }

        public void Tick()
        {
            var keys = Keyboard.current;
            if (keys == null) return;
            if (keys.spaceKey.wasPressedThisFrame) _control.SetPaused(!_clock.IsPaused);
            if (keys.nKey.wasPressedThisFrame) _neural.Toggle();
            if (keys.mKey.wasPressedThisFrame) _sound.BioacousticMonitor = !_sound.BioacousticMonitor;
            if (keys.slashKey.wasPressedThisFrame) _help.Toggle();
            if (keys.escapeKey.wasPressedThisFrame) _help.Close();
        }
    }
}
