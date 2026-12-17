using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal sealed class EnvironmentProbe : IEnvironmentProbe
    {
        private const float SoilHardness = 0.35f;
        private const float AtmosphericOxygen = 20.9f;
        // What has soaked into the soil is tasted on the soil, not on a blade above it.
        private const float SoakedReach = 1.2f;

        private readonly IHabitatLayout _layout;
        private readonly IAirField _air;
        private readonly ILightModel _light;
        private readonly IStimulusPhysics _stimuli;
        private readonly IStimulusReadout _stimulusState;
        private readonly IClimateReadout _climate;
        private readonly IHabitatItems _items;
        private readonly IPheromoneField _pheromones;

        public EnvironmentProbe(IHabitatLayout layout, IAirField air, ILightModel light, IStimulusPhysics stimuli,
            IStimulusReadout stimulusState, IClimateReadout climate, IHabitatItems items, IPheromoneField pheromones)
        {
            _layout = layout;
            _air = air;
            _light = light;
            _stimuli = stimuli;
            _stimulusState = stimulusState;
            _climate = climate;
            _items = items;
            _pheromones = pheromones;
        }

        public EnvironmentSample Sample(Vector3 position)
        {
            var climate = _climate.State;
            var submerged = _layout.IsSubmerged(position);
            var temperature = submerged ? climate.WaterTemperature : _air.Temperature(position);
            if (_stimulusState.HeatProbeActive)
            {
                var distance = Vector3.Distance(position, _stimulusState.HeatProbePosition);
                var reach = Mathf.Exp(-distance / 6f);
                temperature = Mathf.Lerp(temperature, _stimulusState.HeatProbeTemperature, reach);
            }

            var carbonDioxide = _air.Odor(Odorant.CarbonDioxide, position);
            var oxygen = submerged ? AtmosphericOxygen * 0.95f : AtmosphericOxygen - carbonDioxide * 1e-4f;
            var vibration = _stimuli.Vibration(position, submerged);
            var sound = submerged ? _stimuli.SoundVelocity() * 0.02f : _stimuli.SoundVelocity();
            var airflow = submerged ? Vector3.zero : AirField.WindVector(climate) + _stimuli.Airflow(position);
            return new EnvironmentSample(temperature, submerged ? 1f : _air.Humidity(position), submerged, submerged ? climate.Salinity : 0f,
                oxygen, _light.Sample(position), vibration, vibration > 0.01f ? 180f : 0f, sound,
                _stimulusState.TonePlaying ? _stimulusState.ToneFrequency : 0f, airflow);
        }

        public float Odor(Odorant odorant, Vector3 position) => _layout.IsSubmerged(position) ? 0f : _air.Odor(odorant, position);

        public LightSample Light(Vector3 position) => _light.Sample(position);

        public float Ascaroside(Vector3 position) => _layout.IsSubmerged(position) ? 0f : _pheromones.Concentration(position);

        // Dissolved substances spread from each item through the moist substrate as a Gaussian profile; touching the
        // item itself gives its full composition.
        public ContactTaste Taste(Vector3 position)
        {
            var climate = _climate.State;
            var submerged = _layout.IsSubmerged(position);
            float sugar = 0f, salt = submerged ? climate.Salinity * 17.1f : 0f, bitter = 0f, water = submerged ? 1f : 0f, acid = 0f, bacteria = 0f;
            var hardness = submerged ? 0f : SoilHardness;
            var moisture = submerged ? 1f : climate.SoilMoisture;
            var items = _items.Items;
            var onSoil = submerged || position.y - _layout.GroundHeight(position.x, position.z) < SoakedReach;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                var s = item.Substance;
                var outside = item.DistanceTo(position);
                if (outside > 0f && !onSoil) continue;
                var spread = Mathf.Max(0.5f, s.Spread);
                var w = outside <= 0f ? 1f : Mathf.Exp(-outside * outside / (2f * spread * spread)) * moisture;
                if (w < 1e-3f) continue;
                w *= item.Amount;
                sugar += s.Sugar * w;
                salt += s.Salt * w;
                bitter += s.Bitter * w;
                water = Mathf.Max(water, s.Water * w);
                acid += s.Acid * w;
                bacteria = Mathf.Max(bacteria, s.Bacteria * w);
                if (outside <= 0f)
                {
                    hardness = s.Hardness;
                    moisture = Mathf.Max(moisture, s.Water);
                }
            }

            return new ContactTaste(sugar, salt, bitter, water, acid, bacteria, moisture, hardness);
        }
    }
}
