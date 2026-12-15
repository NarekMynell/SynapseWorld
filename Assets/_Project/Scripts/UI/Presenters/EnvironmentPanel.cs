using SynapseWorld.Habitat;
using UnityEngine;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Presenters
{
    // Climate, light spectrum, water and sound controls. Every change is applied as a new climate state.
    internal sealed class EnvironmentPanel : IEnvironmentPanel
    {
        private readonly IClimateReadout _climate;
        private readonly IClimateControl _control;
        private readonly IStimulusControl _stimuli;
        private readonly IStimulusReadout _stimulusState;

        public EnvironmentPanel(IClimateReadout climate, IClimateControl control, IStimulusControl stimuli, IStimulusReadout stimulusState)
        {
            _climate = climate;
            _control = control;
            _stimuli = stimuli;
            _stimulusState = stimulusState;
        }

        public void Build(VisualElement page)
        {
            var s = _climate.State;
            var air = Widgets.Section(page, "Air and substrate");
            Widgets.Slider(air, "Air temperature", 10f, 35f, s.AirTemperature, v => $"{v:0.0} °C", v => Apply(airTemperature: v));
            Widgets.Slider(air, "Relative humidity", 0.2f, 1f, s.Humidity, v => $"{v * 100f:0} %", v => Apply(humidity: v));
            Widgets.Slider(air, "Soil moisture", 0.05f, 1f, s.SoilMoisture, v => $"{v * 100f:0} %", v => Apply(soilMoisture: v));
            Widgets.Slider(air, "Air flow", 0f, 80f, s.WindSpeed, v => $"{v:0} mm/s", v => Apply(windSpeed: v));

            var light = Widgets.Section(page, "Light");
            Widgets.Slider(light, "Lamp", 0f, 1f, s.LightLevel, v => $"{v * 180f:0} W/m²", v => Apply(lightLevel: v));
            Widgets.Slider(light, "Ultraviolet 365 nm", 0f, 1f, s.Ultraviolet, v => $"{v:0.00}", v => Apply(ultraviolet: v));
            Widgets.Slider(light, "Blue 450 nm", 0f, 1f, s.Blue, v => $"{v:0.00}", v => Apply(blue: v));
            Widgets.Slider(light, "Green 525 nm", 0f, 1f, s.Green, v => $"{v:0.00}", v => Apply(green: v));
            Widgets.Slider(light, "Red 630 nm", 0f, 1f, s.Red, v => $"{v:0.00}", v => Apply(red: v));
            var cycle = Widgets.Box("sw-toggle-row");
            cycle.Add(Widgets.Text("Day–night cycle (12 min day)", "sw-muted"));
            var toggle = new Toggle { value = s.DayNightCycle };
            toggle.RegisterValueChangedCallback(e => Apply(cycle: e.newValue));
            cycle.Add(toggle);
            light.Add(cycle);
            light.Add(Widgets.Text("Flies see ultraviolet and are nearly blind to red; worms avoid ultraviolet and blue light.", "sw-hint"));

            var water = Widgets.Section(page, "Seawater pool");
            Widgets.Slider(water, "Water temperature", 5f, 30f, s.WaterTemperature, v => $"{v:0.0} °C", v => Apply(waterTemperature: v));
            Widgets.Slider(water, "Salinity", 0f, 45f, s.Salinity, v => $"{v:0.0} PSU", v => Apply(salinity: v));

            var sound = Widgets.Section(page, "Sound");
            Widgets.Slider(sound, "Tone frequency", Mathf.Log10(20f), Mathf.Log10(20000f), Mathf.Log10(_stimulusState.ToneFrequency), v => $"{Mathf.Pow(10f, v):0} Hz",
                v => _stimuli.SetTone(Mathf.Pow(10f, v), _stimulusState.ToneDecibels, _stimulusState.TonePlaying));
            Widgets.Slider(sound, "Sound level", 40f, 110f, _stimulusState.ToneDecibels, v => $"{v:0} dB SPL",
                v => _stimuli.SetTone(_stimulusState.ToneFrequency, v, _stimulusState.TonePlaying));
            var play = Widgets.Box("sw-toggle-row");
            play.Add(Widgets.Text("Tone generator", "sw-muted"));
            var tone = new Toggle { value = _stimulusState.TonePlaying };
            tone.RegisterValueChangedCallback(e => _stimuli.SetTone(_stimulusState.ToneFrequency, _stimulusState.ToneDecibels, e.newValue));
            play.Add(tone);
            sound.Add(play);
            sound.Add(Widgets.Text("Johnston's organ in the fly's antenna is most sensitive around 150–300 Hz, the band of its courtship song.", "sw-hint"));
        }

        private void Apply(float? airTemperature = null, float? humidity = null, float? lightLevel = null, float? ultraviolet = null, float? blue = null,
            float? green = null, float? red = null, bool? cycle = null, float? windSpeed = null, float? waterTemperature = null, float? salinity = null,
            float? soilMoisture = null)
        {
            var s = _climate.State;
            _control.Apply(new ClimateState(airTemperature ?? s.AirTemperature, humidity ?? s.Humidity, lightLevel ?? s.LightLevel, ultraviolet ?? s.Ultraviolet,
                blue ?? s.Blue, green ?? s.Green, red ?? s.Red, s.TimeOfDay, cycle ?? s.DayNightCycle, windSpeed ?? s.WindSpeed,
                waterTemperature ?? s.WaterTemperature, salinity ?? s.Salinity, soilMoisture ?? s.SoilMoisture));
        }
    }
}
