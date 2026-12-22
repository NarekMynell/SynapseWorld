using System;
using SynapseWorld.Habitat.Configs;
using SynapseWorld.Simulation;
using Unity.IL2CPP.CompilerServices;
using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    // Temperature, humidity and odorant concentrations on a regular grid filling the tank. Explicit diffusion with
    // zero-flux walls, semi-Lagrangian transport by the airflow, ventilation through the lid, sources from habitat
    // items, the pool surface, moist soil and the heat probe. Stable for the configured cell size and update rate.
    // A step of the field is not done in one frame: its fields are taken a few at a time over the frames until the next
    // step is due, each advancing by the whole step when its turn comes. An odorant that is at its ambient level
    // everywhere stays so until something is let off into it, and is passed over.
    internal sealed class AirField : IAirField, IOdorRelease, ISimulationStep
    {
        private const float ThermalDiffusivity = 45f;
        private const float VapourDiffusivity = 30f;
        private const float AmbientCarbonDioxidePpm = 420f;
        private const float ThermostatSeconds = 90f;
        private const float HumidifierSeconds = 160f;
        // The odorants, then temperature and humidity.
        private const int Fields = OdorantInfo.Count + 2;
        private const int MostStepsAFrame = 4;
        private const int MostPlaces = 32;
        private const float GoldenAngle = 2.39996f;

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
        private readonly bool[] _stirred;
        private float[] _temperature;
        private float[] _humidity;
        private float[] _scratch;
        // The cell of air just above the ground or the water in each column, and whether it is water.
        private int[] _surfaceCell;
        private bool[] _overWater;
        // The step that is under way: which of its fields comes next, how long ago it began, and what it began with.
        private int _nextField;
        private float _sinceStep;
        private ClimateState _stepClimate;
        private Vector3 _stepWind;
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
            _stirred = new bool[OdorantInfo.Count];
            _nextField = Fields;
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
            if (seconds <= 0f) return;
            _pending += seconds;
            _sinceStep += seconds;
            var step = 1f / _config.AirUpdateHz;
            for (var guard = 0; guard < MostStepsAFrame; guard++)
            {
                // As many fields as the time since the step began calls for, so that the last is done when the next
                // step is due.
                var due = _nextField < Fields ? Mathf.Min(Fields, Mathf.CeilToInt(Fields * _sinceStep / step)) : Fields;
                if (_pending >= step) due = Fields;
                while (_nextField < due) Carry(_nextField++, step);
                if (_pending < step) return;
                _pending -= step;
                _sinceStep = _pending;
                Begin(step);
            }

            _pending = 0f;
        }

        public float Odor(Odorant odorant, Vector3 position) => Interpolate(_odor[(int)odorant], position);

        public float Temperature(Vector3 position) => Interpolate(_temperature, position);

        public float Humidity(Vector3 position) => Mathf.Clamp01(Interpolate(_humidity, position));

        public void Release(Odorant odorant, Vector3 position, float amount) => Inject(odorant, position, amount);

        // What is let off goes to the eight cells around the place, each by its share, so that a source that moves does
        // not jump from cell to cell.
        public void Inject(Odorant odorant, Vector3 position, float amount)
        {
            if (IndexOf(position) < 0) return;
            var local = (position - _origin) / _cell - new Vector3(0.5f, 0.5f, 0.5f);
            var x = Mathf.Clamp(local.x, 0f, _nx - 1.001f);
            var y = Mathf.Clamp(local.y, 0f, _ny - 1.001f);
            var z = Mathf.Clamp(local.z, 0f, _nz - 1.001f);
            var ix = (int)x;
            var iy = (int)y;
            var iz = (int)z;
            var fx = x - ix;
            var fy = y - iy;
            var fz = z - iz;
            var field = _odor[(int)odorant];
            var density = amount / (_cell * _cell * _cell);
            var first = (iy * _nz + iz) * _nx + ix;
            var up = _nx * _nz;
            for (var corner = 0; corner < 8; corner++)
            {
                var share = ((corner & 1) != 0 ? fx : 1f - fx) * ((corner & 2) != 0 ? fz : 1f - fz) * ((corner & 4) != 0 ? fy : 1f - fy);
                field[first + (corner & 1) + ((corner & 2) != 0 ? _nx : 0) + ((corner & 4) != 0 ? up : 0)] += density * share;
            }

            _stirred[(int)odorant] = true;
        }

        // A step begins: what was let off since the last one goes into the air, and the weather is read once for all of it.
        private void Begin(float dt)
        {
            _stepClimate = _climate.State;
            _stepWind = WindVector(_stepClimate);
            InjectSources(dt, _stepClimate);
            _nextField = 0;
        }

        // One field through the step: it spreads, drifts with the wind, and is drawn toward the air outside or toward
        // what the thermostat and the humidifier ask for.
        private void Carry(int field, float dt)
        {
            var windy = _stepWind.sqrMagnitude > 0.25f;
            if (field < OdorantInfo.Count)
            {
                if (!_stirred[field]) return;
                var ambient = field == (int)Odorant.CarbonDioxide ? AmbientCarbonDioxidePpm : 0f;
                var exchange = 1f - Mathf.Exp(-_config.VentilationPerMinute / 60f * dt * (1f + _stepWind.magnitude * 0.02f));
                _stirred[field] = Spread(ref _odor[field], OdorantInfo.Diffusivity((Odorant)field), dt, windy, ambient, exchange);
            }
            else if (field == OdorantInfo.Count)
            {
                Spread(ref _temperature, ThermalDiffusivity, dt, windy, _stepClimate.AirTemperature, 1f - Mathf.Exp(-dt / ThermostatSeconds));
            }
            else
            {
                Spread(ref _humidity, VapourDiffusivity, dt, windy, _stepClimate.Humidity, 1f - Mathf.Exp(-dt / HumidifierSeconds));
            }
        }

        public static Vector3 WindVector(ClimateState climate) => new Vector3(1f, 0f, 0.35f).normalized * climate.WindSpeed;

        private void InjectSources(float dt, ClimateState climate)
        {
            while (_releases.TryTake(out var released, out var at, out var amount)) Inject(released, at, amount);
            if (_surfaceCell == null) FindSurface();

            var items = _items.Items;
            for (var k = 0; k < items.Count; k++)
            {
                var item = items[k];
                var above = item.Position + item.Normal * (_cell * 0.5f);
                var index = IndexOf(above);
                if (index < 0) continue;
                var odors = item.Substance.Odors;
                for (var e = 0; e < odors.Length; e++)
                {
                    var given = odors[e].Rate * item.Amount * dt;
                    if (given != 0f) GiveOff(odors[e].Odorant, above, item.Substance.Radius, given);
                }

                if (item.Substance.TemperatureOffset != 0f) _temperature[index] += item.Substance.TemperatureOffset * dt * 0.05f;
            }

            // Evaporation: air just above water or wet soil tends toward saturation.
            var moistening = 1f - Mathf.Exp(-dt / 20f);
            var warming = 1f - Mathf.Exp(-dt / 30f);
            for (var column = 0; column < _surfaceCell.Length; column++)
            {
                var index = _surfaceCell[column];
                var water = _overWater[column];
                var wetness = water ? 1f : climate.SoilMoisture * 0.9f;
                _humidity[index] += (wetness - _humidity[index]) * moistening * wetness;
                if (water) _temperature[index] += (climate.WaterTemperature - _temperature[index]) * warming;
            }

            if (_stimuli.HeatProbeActive)
            {
                var index = IndexOf(_stimuli.HeatProbePosition);
                if (index >= 0) _temperature[index] += (_stimuli.HeatProbeTemperature - _temperature[index]) * (1f - Mathf.Exp(-dt / 0.5f));
            }
        }

        // What a thing gives off leaves it over the whole of its surface: a lawn 28 mm across is not a point, and the
        // air over it smells the same from edge to edge. Places spread evenly over its disc share the amount.
        private void GiveOff(Odorant odorant, Vector3 centre, float radius, float amount)
        {
            var places = Mathf.Clamp(Mathf.CeilToInt(Mathf.PI * radius * radius / (0.25f * _cell * _cell)), 1, MostPlaces);
            if (places == 1)
            {
                Inject(odorant, centre, amount);
                return;
            }

            for (var place = 0; place < places; place++)
            {
                var reach = radius * Mathf.Sqrt((place + 0.5f) / places);
                var turn = place * GoldenAngle;
                Inject(odorant, centre + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * reach, amount / places);
            }
        }

        // The ground does not change once the tank is built: where the air meets it in each column is found once.
        private void FindSurface()
        {
            _surfaceCell = new int[_nx * _nz];
            _overWater = new bool[_nx * _nz];
            for (var ix = 0; ix < _nx; ix++)
            {
                for (var iz = 0; iz < _nz; iz++)
                {
                    var ground = _layout.GroundHeight(_origin.x + (ix + 0.5f) * _cell, _origin.z + (iz + 0.5f) * _cell);
                    var water = ground < _layout.WaterLevel;
                    var iy = Mathf.Clamp(Mathf.FloorToInt(((water ? _layout.WaterLevel : ground) - _origin.y) / _cell) + 1, 0, _ny - 1);
                    _surfaceCell[ix * _nz + iz] = (iy * _nz + iz) * _nx + ix;
                    _overWater[ix * _nz + iz] = water;
                }
            }
        }

        // Diffusion with walls that let nothing through, drift with the wind, then the pull toward a level. Returns whether
        // any cell is still off that level. The result takes the place of the field, and the old field becomes the scratch.
        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private bool Spread(ref float[] field, float diffusivity, float dt, bool windy, float level, float pull)
        {
            // A cell within a millionth of the level is at it: without this the last of an odour would be carried
            // along for ever, in numbers too small to mean anything.
            var near = 1e-6f + 1e-7f * Mathf.Abs(level);
            var off = false;
            var k = diffusivity * dt / (_cell * _cell);
            var strideZ = _nx;
            var strideY = _nx * _nz;
            var lastX = _nx - 1;
            var next = _scratch;
            for (var iy = 0; iy < _ny; iy++)
            {
                for (var iz = 0; iz < _nz; iz++)
                {
                    var row = (iy * _nz + iz) * _nx;
                    var inside = iy > 0 && iy < _ny - 1 && iz > 0 && iz < _nz - 1;
                    for (var ix = 0; ix < _nx; ix++)
                    {
                        var i = row + ix;
                        var c = field[i];
                        float sum;
                        if (inside && ix > 0 && ix < lastX)
                        {
                            sum = field[i - 1] + field[i + 1] + field[i - strideZ] + field[i + strideZ] + field[i - strideY] + field[i + strideY];
                        }
                        else
                        {
                            sum = (ix > 0 ? field[i - 1] : c) + (ix < lastX ? field[i + 1] : c)
                                + (iz > 0 ? field[i - strideZ] : c) + (iz < _nz - 1 ? field[i + strideZ] : c)
                                + (iy > 0 ? field[i - strideY] : c) + (iy < _ny - 1 ? field[i + strideY] : c);
                        }

                        var spread = c + k * (sum - 6f * c);
                        if (!windy)
                        {
                            // In still air the pull toward the level follows at once, in the same pass.
                            spread += (level - spread) * pull;
                            if (Mathf.Abs(spread - level) < near) spread = level;
                            else off = true;
                        }

                        next[i] = spread;
                    }
                }
            }

            (field, _scratch) = (next, field);
            if (windy)
            {
                var shift = _stepWind * dt / _cell;
                next = _scratch;
                for (var iy = 0; iy < _ny; iy++)
                {
                    for (var iz = 0; iz < _nz; iz++)
                    {
                        var row = (iy * _nz + iz) * _nx;
                        for (var ix = 0; ix < _nx; ix++) next[row + ix] = SampleCells(field, ix - shift.x, iy - shift.y, iz - shift.z);
                    }
                }

                (field, _scratch) = (next, field);
            }

            if (!windy) return off;
            for (var i = 0; i < field.Length; i++)
            {
                var value = field[i] + (level - field[i]) * pull;
                if (Mathf.Abs(value - level) < near) value = level;
                else off = true;
                field[i] = value;
            }

            return off;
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
