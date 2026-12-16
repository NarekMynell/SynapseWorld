using System;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // One line at the top of the view whenever the pointer or the camera is doing something special: what it is, how it
    // is used, and a button that ends it.
    internal sealed class StripPresenter : IStartable, ITickable
    {
        private readonly IUiLayout _layout;
        private readonly ICameraRig _rig;
        private readonly IToolbox _tools;
        private readonly IPlacement _placement;
        private Label _what, _how;
        private Button _end;
        private string _shown;
        private Action _ending;

        public StripPresenter(IUiLayout layout, ICameraRig rig, IToolbox tools, IPlacement placement)
        {
            _layout = layout;
            _rig = rig;
            _tools = tools;
            _placement = placement;
        }

        public void Start()
        {
            _what = Widgets.Text(string.Empty, "sw-strip-what");
            _how = Widgets.Text(string.Empty, "sw-strip-how");
            _end = Widgets.Button(Glyph.Remove, "Stop", "Esc", () => _ending?.Invoke());
            _layout.Strip.Add(_what);
            _layout.Strip.Add(_how);
            _layout.Strip.Add(_end);
        }

        public void Tick()
        {
            var (what, how, ending) = Current();
            _layout.Strip.EnableInClassList("sw-hidden", what == null);
            _ending = ending;
            if (what == _shown) return;
            _shown = what;
            _what.text = what ?? string.Empty;
            _how.text = how ?? string.Empty;
        }

        private (string What, string How, Action Ending) Current()
        {
            if (_placement.Armed != null)
            {
                var where = _placement.Armed.Habitat == Organisms.Configs.HabitatNeed.Seawater ? "click in the pool" : "click on the land";
                return ($"Adding: {_placement.Armed.CommonName}", where, _placement.Cancel);
            }

            switch (_tools.Active)
            {
                case ToolKind.Pipette: return ($"Placing: {_tools.Substance.DisplayName}", "click where it should go", PutDown);
                case ToolKind.Touch: return ("Touch", "click an animal", PutDown);
                case ToolKind.Heat: return ($"Probe at {_tools.ProbeTemperature:0} °C", "hold the button on a spot", PutDown);
                case ToolKind.Light: return ("Light beam", "hold the button on a spot", PutDown);
                case ToolKind.Tap: return ("Tap", "click the ground", PutDown);
                case ToolKind.Air: return ("Puff of air", "click where it should blow", PutDown);
            }

            return _rig.Followed != null ? ($"Following {_rig.Followed.Label}", "drag to look round it, wheel for distance", (Action)_rig.StopFollowing) : (null, null, null);
        }

        private void PutDown() => _tools.Use(ToolKind.Select);
    }
}
