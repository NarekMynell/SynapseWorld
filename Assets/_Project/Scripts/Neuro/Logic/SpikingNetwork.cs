using System;
using Unity.IL2CPP.CompilerServices;

namespace SynapseWorld.Neuro.Logic
{
    // Leaky integrate-and-fire network on the CPU, the equations of Shiu et al. (2024):
    //   dv/dt = (v0 - v + g - a) / tm,  dg/dt = -g / ts,  da/dt = -a / ta
    // integrated exactly between steps. Spikes reach their targets after a fixed synaptic delay. While refractory a cell
    // holds v and g, but incoming events still add to g, as in the reference Brian2 model. Cells that have relaxed to
    // rest are skipped until something reaches them.
    internal sealed class SpikingNetwork : INeuralNetwork
    {
        private const float QuietThreshold = 1e-4f;
        // What has decayed below this is nothing. Left to itself it would shrink on to the smallest numbers there are, and
        // a processor takes a hundred times as long over those as over any other.
        private const float Nothing = 1e-9f;
        private const float RateTimeConstant = 0.1f;
        private const float CalciumTimeConstant = 0.4f;
        private const float CalciumPerSpike = 0.3f;

        private readonly SpikingNetworkSettings _settings;
        private readonly RandomStream _random;
        private readonly int _count;
        private readonly int[] _outStart;
        private readonly int[] _outTarget;
        private readonly float[] _outWeight;
        private readonly float[] _deviation;
        private readonly float[] _input;
        private readonly float[] _adaptation;
        private readonly int[] _refractory;
        private readonly float[] _delayed;
        private readonly bool[] _quiet;
        private readonly float[] _drive;
        private readonly float[] _stimulus;
        private readonly long[] _nextBackground;
        private readonly float[] _rate;
        private readonly float[] _calcium;
        private readonly int _delaySteps;
        private readonly int _refractorySteps;
        private readonly float _synapticDecay;
        private readonly float _membraneDecay;
        private readonly float _crossCoefficient;
        private readonly float _adaptationDecay;
        private readonly float _rateDecay;
        private readonly float _calciumDecay;
        private long _step;
        private double _pending;
        private float _backgroundLevel = 1f;

        public SpikingNetwork(IConnectome connectome, SpikingNetworkSettings settings)
        {
            Connectome = connectome ?? throw new ArgumentNullException(nameof(connectome));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = new RandomStream(settings.Seed);
            _count = connectome.CellCount;

            var chemical = connectome.Chemical;
            _outStart = chemical.RowStart;
            _outTarget = chemical.Targets;
            _outWeight = new float[chemical.EntryCount];
            for (var k = 0; k < chemical.EntryCount; k++) _outWeight[k] = chemical.Weights[k] * settings.WeightPerUnit;

            var dt = settings.TimeStep;
            _delaySteps = Math.Max(1, (int)Math.Round(settings.SynapticDelay / dt));
            _refractorySteps = Math.Max(1, (int)Math.Round(settings.RefractoryPeriod / dt));
            _synapticDecay = (float)Math.Exp(-dt / settings.SynapticTimeConstant);
            _membraneDecay = (float)Math.Exp(-dt / settings.MembraneTimeConstant);
            _crossCoefficient = settings.SynapticTimeConstant / (settings.SynapticTimeConstant - settings.MembraneTimeConstant);
            _adaptationDecay = (float)Math.Exp(-dt / settings.AdaptationTimeConstant);
            _rateDecay = (float)Math.Exp(-dt / RateTimeConstant);
            _calciumDecay = (float)Math.Exp(-dt / CalciumTimeConstant);

            _deviation = new float[_count];
            _input = new float[_count];
            _adaptation = new float[_count];
            _refractory = new int[_count];
            // One extra slot so a spike emitted mid-step never lands in the slot being read this step.
            _delayed = new float[_count * (_delaySteps + 1)];
            _quiet = new bool[_count];
            _drive = new float[_count];
            _stimulus = new float[_count];
            _nextBackground = new long[_count];
            _rate = new float[_count];
            _calcium = new float[_count];
            for (var i = 0; i < _count; i++)
            {
                _quiet[i] = true;
                _nextBackground[i] = NextBackgroundStep(0);
            }
        }

        public IConnectome Connectome { get; }

        public double Time => _step * (double)_settings.TimeStep;

        public DriveUnit DriveUnit => DriveUnit.PoissonRateHz;

        public void SetDrive(int cell, float value) => _drive[cell] = Math.Max(0f, value);

        public void SetDrive(int[] cells, float value)
        {
            value = Math.Max(0f, value);
            foreach (var cell in cells) _drive[cell] = value;
        }

        public void SetStimulus(int cell, float strength) => _stimulus[cell] = Math.Max(0f, Math.Min(1f, strength));

        public void ClearStimuli() => Array.Clear(_stimulus, 0, _stimulus.Length);

        public void SetBackgroundLevel(float level) => _backgroundLevel = Math.Max(0f, level);

        public float Activity(int cell) => Math.Min(1f, _calcium[cell]);

        public float Output(int cell) => _rate[cell];

        public void Watch(int[] cells)
        {
        }

        public void Advance(double seconds)
        {
            if (seconds <= 0) return;
            _pending += seconds;
            var dt = _settings.TimeStep;
            while (_pending >= dt)
            {
                Step(dt);
                _pending -= dt;
            }
        }

        private long NextBackgroundStep(long from)
        {
            var rate = _settings.BackgroundRate * _backgroundLevel;
            if (rate <= 0) return from + (long)(1.0 / _settings.TimeStep);
            var u = Math.Max(1e-7f, _random.NextFloat());
            return from + 1 + (long)(-Math.Log(u) / (rate * _settings.TimeStep));
        }

        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void Step(float dt)
        {
            var ring = _delaySteps + 1;
            var slot = (int)(_step % ring) * _count;
            var target = (int)((_step + _delaySteps) % ring) * _count;
            var threshold = _settings.Threshold - _settings.RestingPotential;
            var reset = _settings.ResetPotential - _settings.RestingPotential;
            var poisson = _settings.PoissonEventWeight;
            var stimulusRate = _settings.StimulusRate;
            var background = _settings.BackgroundRate * _backgroundLevel > 0f ? _settings.BackgroundWeight : 0f;
            var leak = 1f - _membraneDecay;
            var (deviation, input, adaptation, delayed, quiet) = (_deviation, _input, _adaptation, _delayed, _quiet);
            var (drive, stimulus, rate, calcium, refractory, nextBackground) = (_drive, _stimulus, _rate, _calcium, _refractory, _nextBackground);

            for (var i = 0; i < _count; i++)
            {
                // The rate falls off sooner than the calcium, so where there is no calcium there is no rate either.
                var trace = calcium[i];
                if (trace != 0f)
                {
                    calcium[i] = trace > Nothing ? trace * _calciumDecay : 0f;
                    var hertz = rate[i];
                    rate[i] = hertz > Nothing ? hertz * _rateDecay : 0f;
                }

                var arriving = delayed[slot + i];
                if (arriving != 0f)
                {
                    input[i] += arriving;
                    delayed[slot + i] = 0f;
                    quiet[i] = false;
                }

                var driven = drive[i] + stimulus[i] * stimulusRate;
                if (driven > 0f && _random.NextFloat() < driven * dt)
                {
                    input[i] += poisson;
                    quiet[i] = false;
                }

                if (_step >= nextBackground[i])
                {
                    if (background != 0f)
                    {
                        input[i] += background;
                        quiet[i] = false;
                    }

                    nextBackground[i] = NextBackgroundStep(_step);
                }

                if (quiet[i]) continue;

                if (refractory[i] > 0)
                {
                    refractory[i]--;
                    continue;
                }

                var g = input[i];
                var a = adaptation[i];
                var crossed = _crossCoefficient * g;
                var u = crossed * _synapticDecay + (deviation[i] - crossed) * _membraneDecay - a * leak;
                input[i] = Math.Abs(g) > Nothing ? g * _synapticDecay : 0f;
                adaptation[i] = a * _adaptationDecay;

                if (u > threshold)
                {
                    Fire(i, target);
                    u = reset;
                }

                deviation[i] = u;
                if (Math.Abs(u) < QuietThreshold && Math.Abs(input[i]) < QuietThreshold && adaptation[i] < QuietThreshold && refractory[i] == 0)
                {
                    deviation[i] = 0f;
                    input[i] = 0f;
                    adaptation[i] = 0f;
                    quiet[i] = true;
                }
            }

            _step++;
        }

        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void Fire(int cell, int deliverySlot)
        {
            _input[cell] = 0f;
            _adaptation[cell] += _settings.AdaptationIncrement;
            _refractory[cell] = _refractorySteps;
            _rate[cell] += 1f / RateTimeConstant;
            _calcium[cell] += CalciumPerSpike;
            for (var k = _outStart[cell]; k < _outStart[cell + 1]; k++) _delayed[deliverySlot + _outTarget[k]] += _outWeight[k];
        }
    }
}
