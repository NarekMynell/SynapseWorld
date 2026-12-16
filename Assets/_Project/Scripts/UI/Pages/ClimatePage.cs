using SynapseWorld.Habitat;
using SynapseWorld.UI.Elements;
using UnityEngine.UIElements;

namespace SynapseWorld.UI.Pages
{
    // The air, the light and the water of the tank. Every change is applied as a new climate state.
    internal sealed class ClimatePage : IDockPage
    {
        private const float LampIrradiance = 180f;

        private readonly IClimateReadout _climate;
        private readonly IClimateControl _control;

        public ClimatePage(IClimateReadout climate, IClimateControl control)
        {
            _climate = climate;
            _control = control;
        }

        public int Order => 3;

        public string Name => "Climate";

        public Glyph Glyph => Glyph.Climate;

        public string Tip => "Temperature, humidity, light and water";

        public void Build(VisualElement page)
        {
            var s = _climate.State;
            var air = Widgets.Section(page, "Air and soil");
            Widgets.Slider(air, "Temperature", 10f, 35f, s.AirTemperature, v => $"{v:0.0} °C", v => Apply(airTemperature: v));
            Widgets.Slider(air, "Humidity", 0.2f, 1f, s.Humidity, v => $"{v * 100f:0} %", v => Apply(humidity: v));
            Widgets.Slider(air, "Soil moisture", 0.05f, 1f, s.SoilMoisture, v => $"{v * 100f:0} %", v => Apply(soilMoisture: v));
            Widgets.Slider(air, "Breeze", 0f, 80f, s.WindSpeed, v => $"{v:0} mm/s", v => Apply(windSpeed: v));

            var light = Widgets.Section(page, "Light");
            Widgets.Slider(light, "Brightness", 0f, 1f, s.LightLevel, v => $"{v * LampIrradiance:0} W/m²", v => Apply(lightLevel: v));
            Widgets.Toggle(light, "Day and night, 12 minutes a day", s.DayNightCycle, on => Apply(cycle: on));

            var colour = Widgets.Section(page, "Colour of the light", "share of each band");
            Widgets.Slider(colour, "Ultraviolet, 365 nm", 0f, 1f, s.Ultraviolet, v => $"{v * 100f:0} %", v => Apply(ultraviolet: v));
            Widgets.Slider(colour, "Blue, 450 nm", 0f, 1f, s.Blue, v => $"{v * 100f:0} %", v => Apply(blue: v));
            Widgets.Slider(colour, "Green, 525 nm", 0f, 1f, s.Green, v => $"{v * 100f:0} %", v => Apply(green: v));
            Widgets.Slider(colour, "Red, 630 nm", 0f, 1f, s.Red, v => $"{v * 100f:0} %", v => Apply(red: v));
            colour.Add(Widgets.Text("Flies see ultraviolet and hardly any red. Worms keep away from ultraviolet and blue.", "sw-hint"));

            var water = Widgets.Section(page, "Seawater pool");
            Widgets.Slider(water, "Temperature", 5f, 30f, s.WaterTemperature, v => $"{v:0.0} °C", v => Apply(waterTemperature: v));
            Widgets.Slider(water, "Salinity", 0f, 45f, s.Salinity, v => $"{v:0} g/kg", v => Apply(salinity: v));
        }

        public void Refresh()
        {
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
