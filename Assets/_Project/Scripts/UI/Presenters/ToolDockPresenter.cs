using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;
using VContainer.Unity;

namespace SynapseWorld.UI.Presenters
{
    // The experimenter's tools on a rail at the edge of the view, with the settings of the one in hand beside it.
    internal sealed class ToolDockPresenter : IStartable
    {
        private readonly (ToolKind Tool, Glyph Glyph, string Key, string Tip)[] _catalogue =
        {
            (ToolKind.Select, Glyph.Select, "V", "Pointer: select an animal, drag a pebble, twig, leaf or food to move it."),
            (ToolKind.Touch, Glyph.Touch, "T", "Touch an animal with a hair (gentle) or a probe (harsh)."),
            (ToolKind.Pipette, Glyph.Pipette, "P", "Place a substance on the substrate."),
            (ToolKind.Heat, Glyph.Heat, "H", "Hold to warm or cool a spot with a thermal probe."),
            (ToolKind.Light, Glyph.Light, "L", "Hold to shine a focused white light beam."),
            (ToolKind.Tap, Glyph.Tap, "K", "Tap the substrate or the glass: a mechanical vibration."),
            (ToolKind.Air, Glyph.Air, "G", "Puff of air toward the point."),
            (ToolKind.Remove, Glyph.Remove, "X", "Remove an animal or an item."),
        };

        private readonly IUiLayout _layout;
        private readonly IToolbox _tools;
        private readonly IHabitatItems _items;
        private readonly Dictionary<ToolKind, Button> _buttons = new Dictionary<ToolKind, Button>();
        private VisualElement _options;

        public ToolDockPresenter(IUiLayout layout, IToolbox tools, IHabitatItems items)
        {
            _layout = layout;
            _tools = tools;
            _items = items;
        }

        public void Start()
        {
            foreach (var (tool, glyph, key, tip) in _catalogue)
            {
                var button = Widgets.Button(glyph, null, $"{tip} ({key})", () => _tools.Use(tool), "sw-tool");
                button.Add(Widgets.Text(key, "sw-key", "sw-mono"));
                _buttons[tool] = button;
                // The pointer stands apart from the tools that do something to the tank.
                if (tool == ToolKind.Touch || tool == ToolKind.Remove) _layout.ToolRail.Add(Widgets.Box("sw-tool-gap"));
                _layout.ToolRail.Add(button);
            }

            _options = _layout.Options;
            _tools.Changed += Refresh;
            Refresh();
        }

        private void Refresh()
        {
            foreach (var pair in _buttons) Widgets.SetOn(pair.Value, pair.Key == _tools.Active);
            _options.Clear();
            var visible = true;
            switch (_tools.Active)
            {
                case ToolKind.Touch:
                    _options.Add(Widgets.Text("TOUCH", "sw-caps"));
                    Widgets.Slider(_options, "Force", 0.05f, 1f, _tools.TouchForce, v => v < 0.55f ? $"gentle · {v:0.00}" : $"harsh · {v:0.00}",
                        v => _tools.Configure(v, _tools.ProbeTemperature, _tools.BeamIrradiance));
                    break;
                case ToolKind.Heat:
                    _options.Add(Widgets.Text("THERMAL PROBE", "sw-caps"));
                    Widgets.Slider(_options, "Probe temperature", 0f, 50f, _tools.ProbeTemperature, v => $"{v:0.0} °C",
                        v => _tools.Configure(_tools.TouchForce, v, _tools.BeamIrradiance));
                    break;
                case ToolKind.Light:
                    _options.Add(Widgets.Text("LIGHT BEAM", "sw-caps"));
                    Widgets.Slider(_options, "Irradiance", 10f, 1500f, _tools.BeamIrradiance, v => $"{v:0} W/m²",
                        v => _tools.Configure(_tools.TouchForce, _tools.ProbeTemperature, v));
                    break;
                case ToolKind.Pipette:
                    _options.Add(Widgets.Text("SUBSTANCE", "sw-caps"));
                    var chips = Widgets.Box("sw-chips");
                    chips.style.marginTop = 6;
                    foreach (var substance in _items.Catalog)
                    {
                        var chip = new Button(() => _tools.Choose(substance)) { text = substance.DisplayName, tooltip = substance.Description };
                        chip.AddToClassList("sw-chip");
                        Widgets.SetOn(chip, substance == _tools.Substance);
                        chips.Add(chip);
                    }

                    _options.Add(chips);
                    if (_tools.Substance != null) _options.Add(Widgets.Text(_tools.Substance.Description, "sw-hint"));
                    break;
                default:
                    visible = false;
                    break;
            }

            _options.EnableInClassList("sw-hidden", !visible);
        }
    }
}
