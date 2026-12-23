using System;
using Unity.IL2CPP.CompilerServices;

namespace SynapseWorld.Neuro.Logic
{
    // Non-spiking network: membrane potentials with leak, ohmic gap junctions and graded chemical synapses whose
    // activation s follows ds/dt = ar * phi(V) * (1 - s) - ad * s. Thresholds are set so every cell sits at the midpoint
    // of its synaptic sigmoid at rest (Kunert et al. 2014). Gauss-Seidel exponential-Euler steps keep the stiff gap-junction
    // coupling stable without flip-flopping between neighbours.
    internal sealed class GradedNetwork : INeuralNetwork
    {
        private readonly GradedNetworkSettings _settings;
        private readonly int _count;
        // The wiring, which every network of this connectome reads and none writes.
        private readonly int[] _inStart;
        private readonly int[] _inSource;
        private readonly float[] _inConductance;
        private readonly float[] _inPull;
        private readonly int[] _gapStart;
        private readonly int[] _gapOther;
        private readonly float[] _gapConductance;
        private readonly float[] _gapTotal;
        private readonly int[] _noisy;
        // Release level of each cell (the sigmoid of its potential), kept from the last step.
        private readonly float[] _release;
        private readonly float[] _voltage;
        private readonly float[] _activation;
        private readonly float[] _threshold;
        private readonly float[] _drive;
        private readonly float[] _stimulus;
        private readonly float[] _noise;
        private readonly RandomStream _random;
        private double _time;
        private double _pending;
        private float _noiseLevel = 1f;

        public GradedNetwork(IGradedWiring wiring, GradedNetworkSettings settings)
        {
            Connectome = (wiring ?? throw new ArgumentNullException(nameof(wiring))).Connectome;
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _count = Connectome.CellCount;
            _inStart = wiring.InStart;
            _inSource = wiring.InSource;
            _inConductance = wiring.InConductance;
            _inPull = wiring.InPull;
            _gapStart = wiring.GapStart;
            _gapOther = wiring.GapOther;
            _gapConductance = wiring.GapConductance;
            _gapTotal = wiring.GapTotal;
            _noisy = wiring.Noisy;
            _threshold = wiring.RestingPotential;
            _voltage = (float[])wiring.RestingPotential.Clone();
            _activation = new float[_count];
            _release = new float[_count];
            Array.Fill(_activation, wiring.RestingActivation);
            Array.Fill(_release, 0.5f);
            _drive = new float[_count];
            _stimulus = new float[_count];
            _noise = new float[_count];
            _random = new RandomStream(settings.Seed);
        }

        public IConnectome Connectome { get; }

        public double Time => _time;

        public DriveUnit DriveUnit => DriveUnit.CurrentPicoamperes;

        public void SetDrive(int cell, float value) => _drive[cell] = value;

        public void SetDrive(int[] cells, float value)
        {
            foreach (var cell in cells) _drive[cell] = value;
        }

        public void SetStimulus(int cell, float strength) => _stimulus[cell] = Math.Max(0f, Math.Min(1f, strength));

        public void ClearStimuli() => Array.Clear(_stimulus, 0, _stimulus.Length);

        public void SetBackgroundLevel(float level) => _noiseLevel = Math.Max(0f, level);

        public float Activity(int cell) => 2f * _release[cell] - 1f;

        public float Output(int cell) => _release[cell];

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
                _time += dt;
            }
        }

        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void Step(float dt)
        {
            UpdateNoise(dt);
            var leak = _settings.LeakConductance;
            var rest = leak * _settings.LeakReversal;
            var light = _settings.StimulusCurrent;
            var pace = -dt / _settings.Capacitance;
            var voltage = _voltage;
            var activation = _activation;
            var conductance = _inConductance;
            var pull = _inPull;
            var source = _inSource;
            for (var i = 0; i < _count; i++)
            {
                // pA x 1000 = pS x mV, the unit of every other term here.
                var total = leak + _gapTotal[i];
                var numerator = rest + (_drive[i] + _stimulus[i] * light + _noise[i]) * 1000f;
                var end = _inStart[i + 1];
                for (var k = _inStart[i]; k < end; k++)
                {
                    var a = activation[source[k]];
                    total += conductance[k] * a;
                    numerator += pull[k] * a;
                }

                end = _gapStart[i + 1];
                for (var k = _gapStart[i]; k < end; k++) numerator += _gapConductance[k] * voltage[_gapOther[k]];

                var target = numerator / total;
                voltage[i] = target + (voltage[i] - target) * MathF.Exp(pace * total);
            }

            var rise = _settings.ActivationRate;
            var decay = _settings.DeactivationRate;
            var slope = -_settings.SigmoidSlope;
            for (var i = 0; i < _count; i++)
            {
                var release = 1f / (1f + MathF.Exp(slope * (voltage[i] - _threshold[i])));
                _release[i] = release;
                var a = rise * release;
                var b = a + decay;
                var steady = a / b;
                activation[i] = steady + (activation[i] - steady) * MathF.Exp(-b * dt);
            }
        }

        [Il2CppSetOption(Option.NullChecks, false), Il2CppSetOption(Option.ArrayBoundsChecks, false)]
        private void UpdateNoise(float dt)
        {
            var sigma = _settings.NoiseCurrent * _noiseLevel;
            if (sigma <= 0f) return;
            var decay = (float)Math.Exp(-dt / _settings.NoiseTimeConstant);
            var spread = sigma * (float)Math.Sqrt(1f - decay * decay);
            for (var k = 0; k < _noisy.Length; k++)
            {
                // Sum of uniforms approximates a Gaussian increment cheaply.
                var i = _noisy[k];
                var g = (_random.NextFloat() + _random.NextFloat() + _random.NextFloat() - 1.5f) * 2f;
                _noise[i] = _noise[i] * decay + spread * g;
            }
        }
    }
}
