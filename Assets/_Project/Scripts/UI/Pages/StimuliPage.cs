using System;
using System.Collections.Generic;
using SynapseWorld.Habitat;
using SynapseWorld.Interaction;
using SynapseWorld.UI.Elements;
using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Pages
{
    // Things done to the animals by hand. Each tool says in a line how it is used; its setting opens under it when it is
    // picked up.
    internal sealed class StimuliPage : IDockPage
    {
        private readonly IToolbox _tools;
        private readonly IStimulusControl _stimuli;
        private readonly IStimulusReadout _state;
        private readonly Dictionary<ToolKind, (Button Row, VisualElement Setting)> _rows = new Dictionary<ToolKind, (Button, VisualElement)>();

        public StimuliPage(IToolbox tools, IStimulusControl stimuli, IStimulusReadout state)
        {
            _tools = tools;
            _stimuli = stimuli;
            _state = state;
        }

        public int Order => 2;

        public string Name => "Stimuli";

        public Glyph Glyph => Glyph.Touch;

        public string Tip => "Touch, warm, light, shake or blow on the animals";

        public void Build(VisualElement page)
        {
            var section = Widgets.Section(page, "By hand");
            Tool(section, ToolKind.Touch, Glyph.Touch, "Touch", "Click an animal", setting => Widgets.Slider(setting, "Force", 0.05f, 1f, _tools.TouchForce,
                v => v < 0.55f ? "gentle, like a hair" : "harsh, like a pick", v => _tools.Configure(v, _tools.ProbeTemperature, _tools.BeamIrradiance)));
            Tool(section, ToolKind.Heat, Glyph.Heat, "Heat or cold", "Hold the button on a spot", setting => Widgets.Slider(setting, "Probe", 0f, 50f, _tools.ProbeTemperature,
                v => $"{v:0} °C", v => _tools.Configure(_tools.TouchForce, v, _tools.BeamIrradiance)));
            Tool(section, ToolKind.Light, Glyph.Light, "Light beam", "Hold the button on a spot", setting => Widgets.Slider(setting, "Irradiance", 10f, 1500f, _tools.BeamIrradiance,
                v => $"{v:0} W/m²", v => _tools.Configure(_tools.TouchForce, _tools.ProbeTemperature, v)));
            Tool(section, ToolKind.Tap, Glyph.Tap, "Tap", "Click the ground: it shakes", null);
            Tool(section, ToolKind.Air, Glyph.Air, "Puff of air", "Click where it should blow", null);

            var sound = Widgets.Section(page, "Sound");
            Widgets.Toggle(sound, "Play a tone", _state.TonePlaying, on => _stimuli.SetTone(_state.ToneFrequency, _state.ToneDecibels, on));
            Widgets.Slider(sound, "Pitch", Mathf.Log10(20f), Mathf.Log10(20000f), Mathf.Log10(_state.ToneFrequency), v => $"{Mathf.Pow(10f, v):0} Hz",
                v => _stimuli.SetTone(Mathf.Pow(10f, v), _state.ToneDecibels, _state.TonePlaying));
            Widgets.Slider(sound, "Loudness", 40f, 110f, _state.ToneDecibels, v => $"{v:0} dB", v => _stimuli.SetTone(_state.ToneFrequency, v, _state.TonePlaying));
            sound.Add(Widgets.Text("Flies hear best between 150 and 300 Hz, the pitch of their own wing song.", "sw-hint"));
        }

        public void Refresh()
        {
            foreach (var pair in _rows)
            {
                var active = _tools.Active == pair.Key;
                Widgets.SetOn(pair.Value.Row, active);
                pair.Value.Setting?.EnableInClassList("sw-hidden", !active);
            }
        }

        private void Tool(VisualElement section, ToolKind kind, Glyph glyph, string name, string use, Action<VisualElement> setting)
        {
            var row = new Button(() =>
            {
                _tools.Use(_tools.Active == kind ? ToolKind.Select : kind);
                Refresh();
            }) { text = string.Empty };
            row.AddToClassList("sw-row-button");
            row.Add(new GlyphElement(glyph));
            var text = Widgets.Box("sw-row-text");
            text.pickingMode = PickingMode.Ignore;
            text.Add(Widgets.Text(name, "sw-title"));
            text.Add(Widgets.Text(use, "sw-small"));
            row.Add(text);
            section.Add(row);
            VisualElement options = null;
            if (setting != null)
            {
                options = Widgets.Box("sw-setting", "sw-hidden");
                setting(options);
                section.Add(options);
            }

            _rows[kind] = (row, options);
        }
    }
}
