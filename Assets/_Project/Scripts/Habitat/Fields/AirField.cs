using System;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Temperature, humidity and odorant concentrations on a regular grid filling the tank. Explicit diffusion with
    // zero-flux walls, semi-Lagrangian transport by the airflow, ventilation through the lid, sources from habitat
    // items, the pool surface, moist soil and the heat probe. Stable for the configured cell size and update rate.
    internal sealed class AirField : IAirField, ISimulationStep
    {
        private const float ThermalDiffusivity = 45f;
        private const float VapourDiffusivity = 30f;
        private const float AmbientCarbonDioxidePpm = 420f;
        private const float ThermostatSeconds = 90f;
        private const float HumidifierSeconds = 160f;

        private readonly HabitatConfig _config;
        private readonly IHabitatLayout _layout;
        private readonly IClimateReadout _climate;
        private readonly IHabitatItems _items;
        private readonly IStimulusReadout _stimuli;
        private readonly IOdorReleaseQueue _releases;
        private readonly int _nx, _ny, _nz;
        private readonly float _cell;
        private readonly Vector3 _origin;
        private readonly float[][] _odor;
        private readonly float[] _temperature;
        private readonly float[] _humidity;
        private readonly float[] _scratch;
        private readonly float[] _surfaceMoisture;
        private float _pending;

        public AirField(HabitatConfig config, IHabitatLayout layout, IClimateReadout climate, IHabitatItems items, IStimulusReadout stimuli, IOdorReleaseQueue releases)
        {
            _config = config;
            _layout = layout;
            _climate = climate;
            _items = items;
            _stimuli = stimuli;
            _releases = releases;
            _cell = config.AirCell;
            var size = layout.Interior.size;
            _nx = Mathf.CeilToInt(size.x / _cell);
            _ny = Mathf.CeilToInt(size.y / _cell);
            _nz = Mathf.CeilToInt(size.z / _cell);
            _origin = layout.Interior.min;
            var count = _nx * _ny * _nz;
            _odor = new float[OdorantInfo.Count][];
            for (var o = 0; o < OdorantInfo.Count; o++) _odor[o] = new float[count];
            _temperature = new float[count];
            _humidity = new float[count];
            _scratch = new float[count];
            _surfaceMoisture = new float[_nx * _nz];
            Array.Fill(_temperature, config.AirTemperature);
            Array.Fill(_humidity, config.Humidity);
            Array.Fill(_odor[(int)Odorant.CarbonDioxide], AmbientCarbonDioxidePpm);
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public void Advance(float seconds)
        {
            _pending += seconds;
            var step = 1f / _config.AirUpdateHz;
            var guard = 0;
            while (_pending >= step && guard++ < 4)
            {
                Step(step);
                _pending -= step;
            }

            if (guard >= 4) _pending = 0f;
        }

        public float Odor(Odorant odorant, Vector3 position) => Interpolate(_odor[(int)odorant], position);

        public float Temperature(Vector3 position) => Interpolate(_temperature, position);

        public float Humidity(Vector3 position) => Mathf.Clamp01(Interpolate(_humidity, position));

        public void Inject(Odorant odorant, Vector3 position, float amount)
        {
            var index = IndexOf(position);
            if (index >= 0) _odor[(int)odorant][index] += amount / (_cell * _cell * _cell);
        }

        private void Step(float dt)
        {
            var climate = _climate.State;
            InjectSources(dt, climate);

            for (var o = 0; o < OdorantInfo.Count; o++) Diffuse(_odor[o], OdorantInfo.Diffusivity((Odorant)o), dt);
            Diffuse(_temperature, ThermalDiffusivity, dt);
            Diffuse(_humidity, VapourDiffusivity, dt);

            var wind = WindVector(climate);
            if (wind.sqrMagnitude > 0.25f)
            {
                for (var o = 0; o < OdorantInfo.Count; o++) Advect(_odor[o], wind, dt);
                Advect(_temperature, wind, dt);
                Advect(_humidity, wind, dt);
            }

            var exchange = 1f - Mathf.Exp(-_config.VentilationPerMinute / 60f * dt * (1f + wind.magnitude * 0.02f));
            for (var o = 0; o < OdorantInfo.Count; o++)
            {
                var ambient = o == (int)Odorant.CarbonDioxide ? AmbientCarbonDioxidePpm : 0f;
                var field = _odor[o];
                for (var i = 0; i < field.Length; i++) field[i] += (ambient - field[i]) * exchange;
            }

            var toTarget = 1f - Mathf.Exp(-dt / ThermostatSeconds);
            var toHumidity = 1f - Mathf.Exp(-dt / HumidifierSeconds);
            for (var i = 0; i < _temperature.Length; i++)
            {
                _temperature[i] += (climate.AirTemperature - _temperature[i]) * toTarget;
                _humidity[i] += (climate.Humidity - _humidity[i]) * toHumidity;
            }
        }

        public static Vector3 WindVector(ClimateState climate) => new Vector3(1f, 0f, 0.35f).normalized * climate.WindSpeed;

        private void InjectSources(float dt, ClimateState climate)
        {
            var volume = _cell * _cell * _cell;
            while (_releases.TryTake(out var released, out var at, out var amount)) Inject(released, at, amount);

            var items = _items.Items;
            for (var k = 0; k < items.Count; k++)
            {
                var item = items[k];
                var index = IndexOf(item.Position + item.Normal * (_cell * 0.5f));
                if (index < 0) continue;
                var odors = item.Substance.Odors;
                for (var e = 0; e < odors.Length; e++) _odor[(int)odors[e].Odorant][index] += odors[e].Rate * item.Amount * dt / volume;
                if (item.Substance.TemperatureOffset != 0f) _temperature[index] += item.Substance.TemperatureOffset * dt * 0.05f;
            }

            // Evaporation: air just above water or wet soil tends toward saturation.
            for (var ix = 0; ix < _nx; ix++)
            {
                for (var iz = 0; iz < _nz; iz++)
                {
                    var x = _origin.x + (ix + 0.5f) * _cell;
                    var z = _origin.z + (iz + 0.5f) * _cell;
                    var ground = _layout.GroundHeight(x, z);
                    var water = ground < _layout.WaterLevel;
                    var surface = water ? _layout.WaterLevel : ground;
                    var iy = Mathf.Clamp(Mathf.FloorToInt((surface - _origin.y) / _cell) + 1, 0, _ny - 1);
                    var index = (iy * _nz + iz) * _nx + ix;
                    var wetness = water ? 1f : climate.SoilMoisture * 0.9f;
                    _humidity[index] += (wetness - _humidity[index]) * (1f - Mathf.Exp(-dt / 20f)) * wetness;
                    if (water) _temperature[index] += (climate.WaterTemperature - _temperature[index]) * (1f - Mathf.Exp(-dt / 30f));
                }
            }

            if (_stimuli.HeatProbeActive)
            {
                var index = IndexOf(_stimuli.HeatProbePosition);
                if (index >= 0) _temperature[index] += (_stimuli.HeatProbeTemperature - _temperature[index]) * (1f - Mathf.Exp(-dt / 0.5f));
            }
        }

        private void Diffuse(float[] field, float diffusivity, float dt)
        {
            var k = diffusivity * dt / (_cell * _cell);
            var strideZ = _nx;
            var strideY = _nx * _nz;
            for (var iy = 0; iy < _ny; iy++)
            {
                for (var iz = 0; iz < _nz; iz++)
                {
                    for (var ix = 0; ix < _nx; ix++)
                    {
                        var i = (iy * _nz + iz) * _nx + ix;
                        var c = field[i];
                        var sum = (ix > 0 ? field[i - 1] : c) + (ix < _nx - 1 ? field[i + 1] : c)
                                + (iz > 0 ? field[i - strideZ] : c) + (iz < _nz - 1 ? field[i + strideZ] : c)
                                + (iy > 0 ? field[i - strideY] : c) + (iy < _ny - 1 ? field[i + strideY] : c);
                        _scratch[i] = c + k * (sum - 6f * c);
                    }
                }
            }

            Array.Copy(_scratch, field, field.Length);
        }

        private void Advect(float[] field, Vector3 wind, float dt)
        {
            var shift = wind * dt / _cell;
            for (var iy = 0; iy < _ny; iy++)
            {
                for (var iz = 0; iz < _nz; iz++)
                {
                    for (var ix = 0; ix < _nx; ix++)
                    {
                        _scratch[(iy * _nz + iz) * _nx + ix] = SampleCells(field, ix - shift.x, iy - shift.y, iz - shift.z);
                    }
                }
            }

            Array.Copy(_scratch, field, field.Length);
        }

        private int IndexOf(Vector3 position)
        {
            var local = (position - _origin) / _cell;
            var ix = Mathf.FloorToInt(local.x);
            var iy = Mathf.FloorToInt(local.y);
            var iz = Mathf.FloorToInt(local.z);
            if (ix < 0 || iy < 0 || iz < 0 || ix >= _nx || iy >= _ny || iz >= _nz) return -1;
            return (iy * _nz + iz) * _nx + ix;
        }

        private float Interpolate(float[] field, Vector3 position)
        {
            var local = (position - _origin) / _cell - new Vector3(0.5f, 0.5f, 0.5f);
            return SampleCells(field, local.x, local.y, local.z);
        }

        private float SampleCells(float[] field, float x, float y, float z)
        {
            x = Mathf.Clamp(x, 0f, _nx - 1.001f);
            y = Mathf.Clamp(y, 0f, _ny - 1.001f);
            z = Mathf.Clamp(z, 0f, _nz - 1.001f);
            var ix = (int)x;
            var iy = (int)y;
            var iz = (int)z;
            var fx = x - ix;
            var fy = y - iy;
            var fz = z - iz;
            var i000 = (iy * _nz + iz) * _nx + ix;
            var sy = _nx * _nz;
            var sz = _nx;
            var c00 = Mathf.Lerp(field[i000], field[i000 + 1], fx);
            var c10 = Mathf.Lerp(field[i000 + sz], field[i000 + sz + 1], fx);
            var c01 = Mathf.Lerp(field[i000 + sy], field[i000 + sy + 1], fx);
            var c11 = Mathf.Lerp(field[i000 + sy + sz], field[i000 + sy + sz + 1], fx);
            return Mathf.Lerp(Mathf.Lerp(c00, c10, fz), Mathf.Lerp(c01, c11, fz), fy);
        }
    }
}
