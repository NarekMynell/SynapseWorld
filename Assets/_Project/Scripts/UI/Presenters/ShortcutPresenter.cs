using SynapseWorld.Audio;
using SynapseWorld.Interaction;
using SynapseWorld.Organisms;
using SynapseWorld.Simulation;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    internal sealed class ShortcutPresenter : ITickable
    {
        private static readonly float[] Speeds = { 0.1f, 0.25f, 0.5f, 1f, 2f };

        private readonly IToolbox _tools;
        private readonly ISimulationClock _clock;
        private readonly ISimulationControl _control;
        private readonly INeuralView _neural;
        private readonly ISoundscape _sound;
        private readonly IHelpView _help;
        private readonly ISelection _selection;
        private readonly IOrganismSpawner _spawner;

        public ShortcutPresenter(IToolbox tools, ISimulationClock clock, ISimulationControl control, INeuralView neural, ISoundscape sound, IHelpView help,
            ISelection selection, IOrganismSpawner spawner)
        {
            _tools = tools;
            _clock = clock;
            _control = control;
            _neural = neural;
            _sound = sound;
            _help = help;
            _selection = selection;
            _spawner = spawner;
        }

        public void Tick()
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.vKey.wasPressedThisFrame) _tools.Use(ToolKind.Select);
            if (k.tKey.wasPressedThisFrame) _tools.Use(ToolKind.Touch);
            if (k.pKey.wasPressedThisFrame) _tools.Use(ToolKind.Pipette);
            if (k.hKey.wasPressedThisFrame) _tools.Use(ToolKind.Heat);
            if (k.lKey.wasPressedThisFrame) _tools.Use(ToolKind.Light);
            if (k.kKey.wasPressedThisFrame) _tools.Use(ToolKind.Tap);
            if (k.gKey.wasPressedThisFrame) _tools.Use(ToolKind.Air);
            if (k.xKey.wasPressedThisFrame) _tools.Use(ToolKind.Remove);
            if (k.spaceKey.wasPressedThisFrame) _control.SetPaused(!_clock.IsPaused);
            if (k.nKey.wasPressedThisFrame) _neural.Toggle();
            if (k.mKey.wasPressedThisFrame) _sound.BioacousticMonitor = !_sound.BioacousticMonitor;
            if (k.slashKey.wasPressedThisFrame) _help.Toggle();
            if (k.deleteKey.wasPressedThisFrame && _selection.Selected != null) _spawner.Despawn(_selection.Selected);
            if (k.digit1Key.wasPressedThisFrame) _control.SetSpeed(Speeds[0]);
            if (k.digit2Key.wasPressedThisFrame) _control.SetSpeed(Speeds[1]);
            if (k.digit3Key.wasPressedThisFrame) _control.SetSpeed(Speeds[2]);
            if (k.digit4Key.wasPressedThisFrame) _control.SetSpeed(Speeds[3]);
            if (k.digit5Key.wasPressedThisFrame) _control.SetSpeed(Speeds[4]);
        }
    }
}
