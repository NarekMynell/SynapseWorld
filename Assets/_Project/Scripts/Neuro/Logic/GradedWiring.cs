using System;
using System.Collections.Generic;

namespace SynapseWorld.Neuro.Logic
{
    // Works out what the networks of one connectome share. The resting state is the solution of as many equations as there
    // are cells: far more work than the rest of an animal's nervous system, so it is found once and not for every animal.
    internal sealed class GradedWiring : IGradedWiring
    {
        private readonly GradedNetworkSettings _settings;

        public GradedWiring(IConnectome connectome, GradedNetworkSettings settings)
        {
            Connectome = connectome ?? throw new ArgumentNullException(nameof(connectome));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));

            var incoming = connectome.Chemical.Transpose();
            InStart = incoming.RowStart;
            InSource = incoming.Targets;
            InConductance = new float[incoming.EntryCount];
            InPull = new float[incoming.EntryCount];
            for (var k = 0; k < incoming.EntryCount; k++)
            {
                var weight = incoming.Weights[k];
                InConductance[k] = Math.Abs(weight) * settings.SynapticConductancePerSynapse;
                InPull[k] = InConductance[k] * (weight >= 0 ? settings.ExcitatoryReversal : settings.InhibitoryReversal);
            }

            var gaps = connectome.GapJunctions;
            GapStart = gaps.RowStart;
            GapOther = gaps.Targets;
            GapConductance = new float[gaps.EntryCount];
            for (var k = 0; k < gaps.EntryCount; k++) GapConductance[k] = gaps.Weights[k] * settings.GapConductancePerJunction;
            GapTotal = new float[connectome.CellCount];
            for (var i = 0; i < GapTotal.Length; i++)
                for (var k = GapStart[i]; k < GapStart[i + 1]; k++) GapTotal[i] += GapConductance[k];

            var classes = connectome.Cells.Classes;
            var noisy = new List<int>(classes.Length);
            for (var i = 0; i < classes.Length; i++)
                if (classes[i] != CellClass.Muscle) noisy.Add(i);
            Noisy = noisy.ToArray();
            RestingActivation = settings.ActivationRate * 0.5f / (settings.ActivationRate * 0.5f + settings.DeactivationRate);
            RestingPotential = Rest(connectome.CellCount);
        }

        public IConnectome Connectome { get; }

        public int[] InStart { get; }

        public int[] InSource { get; }

        public float[] InConductance { get; }

        public float[] InPull { get; }

        public int[] GapStart { get; }

        public int[] GapOther { get; }

        public float[] GapConductance { get; }

        public float[] GapTotal { get; }

        public int[] Noisy { get; }

        public float[] RestingPotential { get; }

        public float RestingActivation { get; }

        public bool Suits(GradedNetworkSettings settings) =>
            settings.LeakConductance == _settings.LeakConductance && settings.LeakReversal == _settings.LeakReversal &&
            settings.GapConductancePerJunction == _settings.GapConductancePerJunction &&
            settings.SynapticConductancePerSynapse == _settings.SynapticConductancePerSynapse &&
            settings.ExcitatoryReversal == _settings.ExcitatoryReversal && settings.InhibitoryReversal == _settings.InhibitoryReversal &&
            settings.ActivationRate == _settings.ActivationRate && settings.DeactivationRate == _settings.DeactivationRate;

        // The potentials at which no current flows while every synapse is at the midpoint of its sigmoid.
        private float[] Rest(int n)
        {
            var s = RestingActivation;
            var matrix = new double[n * n];
            var rhs = new double[n];
            for (var i = 0; i < n; i++)
            {
                var diagonal = (double)_settings.LeakConductance;
                rhs[i] = _settings.LeakConductance * _settings.LeakReversal;
                for (var k = InStart[i]; k < InStart[i + 1]; k++)
                {
                    var g = InConductance[k] * s;
                    diagonal += g;
                    rhs[i] += InPull[k] * s;
                }

                for (var k = GapStart[i]; k < GapStart[i + 1]; k++)
                {
                    diagonal += GapConductance[k];
                    matrix[i * n + GapOther[k]] -= GapConductance[k];
                }

                matrix[i * n + i] += diagonal;
            }

            return Array.ConvertAll(DenseSolver.Solve(matrix, rhs, n), potential => (float)potential);
        }
    }
}
