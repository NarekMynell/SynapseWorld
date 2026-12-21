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
        private readonly int[] _inStart;
        private readonly int[] _inSource;
        private readonly float[] _inConductance;
        // Conductance times reversal potential of each incoming synapse, so the step multiplies once.
        private readonly float[] _inPull;
        private readonly int[] _gapStart;
        private readonly int[] _gapOther;
        private readonly float[] _gapConductance;
        // All the gap-junction conductance of a cell, which never changes.
        private readonly float[] _gapTotal;
        // Release level of each cell (the sigmoid of its potential), kept from the last step.
        private readonly float[] _release;
        private readonly float[] _voltage;
        private readonly float[] _activation;
        private readonly float[] _threshold;
        private readonly float[] _drive;
        private readonly float[] _stimulus;
        private readonly float[] _noise;
        // The cells that channel noise moves: neurons. A muscle cell is a thousand times larger, and its channels average out.
        private readonly int[] _noisy;
        private readonly RandomStream _random;
        private double _time;
        private double _pending;
        private float _noiseLevel = 1f;

        public GradedNetwork(IConnectome connectome, GradedNetworkSettings settings)
        {
            Connectome = connectome ?? throw new ArgumentNullException(nameof(connectome));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _count = connectome.CellCount;

            var incoming = connectome.Chemical.Transpose();
            _inStart = incoming.RowStart;
            _inSource = incoming.Targets;
            _inConductance = new float[incoming.EntryCount];
            _inPull = new float[incoming.EntryCount];
            for (var k = 0; k < incoming.EntryCount; k++)
            {
                var weight = incoming.Weights[k];
                _inConductance[k] = Math.Abs(weight) * settings.SynapticConductancePerSynapse;
                _inPull[k] = _inConductance[k] * (weight >= 0 ? settings.ExcitatoryReversal : settings.InhibitoryReversal);
            }

            var gaps = connectome.GapJunctions;
            _gapStart = gaps.RowStart;
            _gapOther = gaps.Targets;
            _gapConductance = new float[gaps.EntryCount];
            for (var k = 0; k < gaps.EntryCount; k++) _gapConductance[k] = gaps.Weights[k] * settings.GapConductancePerJunction;
            _gapTotal = new float[_count];
            for (var i = 0; i < _count; i++)
                for (var k = _gapStart[i]; k < _gapStart[i + 1]; k++) _gapTotal[i] += _gapConductance[k];
            _release = new float[_count];

            _voltage = new float[_count];
            _activation = new float[_count];
            _threshold = new float[_count];
            _drive = new float[_count];
            _stimulus = new float[_count];
            _noise = new float[_count];
            var classes = connectome.Cells.Classes;
            var noisy = new System.Collections.Generic.List<int>(_count);
            for (var i = 0; i < _count; i++)
                if (classes[i] != CellClass.Muscle) noisy.Add(i);
            _noisy = noisy.ToArray();
            _random = new RandomStream(settings.Seed);
            SettleAtRest();
        }

        public IConnectome Connectome { get; }

        public double Time => _time;

        public DriveUnit DriveUnit => DriveUnit.CurrentPicoamperes;

        private float RestingActivation => _settings.ActivationRate * 0.5f / (_settings.ActivationRate * 0.5f + _settings.DeactivationRate);

        public void SetDrive(int cell, float value) => _drive[cell] = value;

        public void SetStimulus(int cell, float strength) => _stimulus[cell] = Math.Max(0f, Math.Min(1f, strength));

        public void ClearStimuli() => Array.Clear(_stimulus, 0, _stimulus.Length);

        public void SetBackgroundLevel(float level) => _noiseLevel = Math.Max(0f, level);

        public float Activity(int cell) => 2f * _release[cell] - 1f;

        public float Output(int cell) => _release[cell];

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

        private void SettleAtRest()
        {
            var n = _count;
            var s = RestingActivation;
            var matrix = new double[n * n];
            var rhs = new double[n];
            for (var i = 0; i < n; i++)
            {
                var diagonal = (double)_settings.LeakConductance;
                rhs[i] = _settings.LeakConductance * _settings.LeakReversal;
                for (var k = _inStart[i]; k < _inStart[i + 1]; k++)
                {
                    var g = _inConductance[k] * s;
                    diagonal += g;
                    rhs[i] += _inPull[k] * s;
                }

                for (var k = _gapStart[i]; k < _gapStart[i + 1]; k++)
                {
                    diagonal += _gapConductance[k];
                    matrix[i * n + _gapOther[k]] -= _gapConductance[k];
                }

                matrix[i * n + i] += diagonal;
            }

            var rest = DenseSolver.Solve(matrix, rhs, n);
            for (var i = 0; i < n; i++)
            {
                _voltage[i] = (float)rest[i];
                _threshold[i] = (float)rest[i];
                _activation[i] = s;
                _release[i] = 0.5f;
            }
        }
    }
}
