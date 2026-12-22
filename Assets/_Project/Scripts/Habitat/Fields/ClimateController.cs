using SynapseWorld.Core.Mathematics;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Holds the experimenter's climate settings, runs the optional day-night cycle and keeps the scene's lamp,
    // ambient light and shader globals in step with them, and the light beam in step with the tool.
    internal sealed class ClimateController : IClimateReadout, IClimateControl, ISimulationStep
    {
        // Of the lamp in the picture when it burns at full.
        private const float LampBrightness = 2.9f;
        private static readonly int MoistureId = Shader.PropertyToID("_SW_Moisture");
        private static readonly int WindId = Shader.PropertyToID("_SW_Wind");
        private static readonly int WaterLevelId = Shader.PropertyToID("_SW_WaterLevel");
        private static readonly int PoolBoundsId = Shader.PropertyToID("_SW_PoolBounds");
        private static readonly int CausticsId = Shader.PropertyToID("_SW_Caustics");

        private readonly HabitatConfig _config;
        private readonly ILightRig _rig;
        private readonly IHabitatLayout _layout;
        private readonly IStimulusReadout _stimuli;
        private ClimateState _state;

        public ClimateController(HabitatConfig config, ILightRig rig, IHabitatLayout layout, IStimulusReadout stimuli)
        {
            _config = config;
            _rig = rig;
            _layout = layout;
            _stimuli = stimuli;
            var s = config.Spectrum;
            _state = new ClimateState(config.AirTemperature, config.Humidity, config.LightLevel, s.x, s.y, s.z, s.w, 12f, false, 0f,
                config.WaterTemperature, config.Salinity, config.SoilMoisture);
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public ClimateState State => _state;

        public void Apply(ClimateState state) => _state = state;

        public void Advance(float seconds)
        {
            if (_state.DayNightCycle && seconds > 0f)
            {
                var hours = (_state.TimeOfDay + seconds * 24f / (_config.DayLengthMinutes * 60f)) % 24f;
                _state = new ClimateState(_state.AirTemperature, _state.Humidity, _state.LightLevel, _state.Ultraviolet, _state.Blue,
                    _state.Green, _state.Red, hours, true, _state.WindSpeed, _state.WaterTemperature, _state.Salinity, _state.SoilMoisture);
            }

            Present();
        }

        private void Present()
        {
            var daylight = 1f;
            if (_state.DayNightCycle) daylight = Mathf.Max(0.004f, Curves.Smoothstep(-0.05f, 0.35f, Mathf.Sin((_state.TimeOfDay - 6f) / 12f * Mathf.PI)));
            var level = _state.LightLevel * daylight;
            var colour = SpectrumColour(_state.Ultraviolet, _state.Blue, _state.Green, _state.Red);
            _rig.SetLamp(_config.LampDirection, colour, 0.15f + level * LampBrightness);

            var shares = _config.BeamSpectrum;
            var beam = _stimuli.LightBeamActive ? _stimuli.LightBeamIrradiance / _config.LampIrradiance * LampBrightness : 0f;
            _rig.SetBeam(_stimuli.LightBeamTarget, _config.BeamRadius, SpectrumColour(shares.x, shares.y, shares.z, shares.w), beam);

            var night = new Color(0.05f, 0.07f, 0.12f);
            // The room lights the tank from all sides, and the soil throws some of it back up.
            var sky = Color.Lerp(night, colour * 0.95f, Mathf.Sqrt(level));
            _rig.SetAmbient(sky, sky * 0.72f, new Color(0.26f, 0.21f, 0.16f) * (0.2f + level));

            Shader.SetGlobalFloat(MoistureId, _state.SoilMoisture);
            var wind = AirField.WindVector(_state);
            Shader.SetGlobalVector(WindId, new Vector4(1f, 0f, 0.35f, Mathf.Clamp01(wind.magnitude / 60f)));
            Shader.SetGlobalFloat(WaterLevelId, _layout.WaterLevel);
            var c = _layout.PoolCentre;
            var r = _layout.PoolRadii * 1.25f;
            Shader.SetGlobalVector(PoolBoundsId, new Vector4(c.x - r.x, c.z - r.y, c.x + r.x, c.z + r.y));
            Shader.SetGlobalFloat(CausticsId, 0.9f * level);
        }

        // Perceived colour of a light for the human camera from its four emission bands (UV is invisible to us).
        private static Color SpectrumColour(float ultraviolet, float blue, float green, float red)
        {
            var c = new Color(red * 1.05f + green * 0.25f, green * 0.95f + red * 0.1f + blue * 0.1f, blue * 1.1f + ultraviolet * 0.35f);
            var max = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
            return max > 1e-4f ? c / max : Color.black;
        }
    }
}
