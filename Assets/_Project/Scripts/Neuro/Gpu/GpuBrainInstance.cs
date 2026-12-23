using System;
using SynapseWorld.Neuro.Logic;
using Unity.Collections;
using UnityEngine;

namespace SynapseWorld.Neuro.Gpu
{
    // One animal's view of the shared GPU brain. Drives and stimuli are written into the cluster's staging rates;
    // outputs are smoothed firing rates of monitored cells from the latest readback.
    internal sealed class GpuBrainInstance : IGpuBrainInstance, IGpuActivity
    {
        private const float RateTimeConstant = 0.12f;

        private readonly IGpuBrainHost _cluster;
        private readonly float[] _sensory;
        private readonly float[] _stimulus;
        private readonly float[] _rate;
        private readonly bool[] _counted;

        public GpuBrainInstance(IGpuBrainHost cluster, int animal, IConnectome connectome)
        {
            _cluster = cluster;
            Animal = animal;
            Connectome = connectome;
            _sensory = new float[connectome.CellCount];
            _stimulus = new float[connectome.CellCount];
            _rate = new float[connectome.CellCount];
            _counted = new bool[connectome.CellCount];
        }

        public int Animal { get; }

        public IConnectome Connectome { get; }

        public double Time => _cluster.Time;

        public DriveUnit DriveUnit => DriveUnit.PoissonRateHz;

        public GraphicsBuffer State => _cluster.State;

        public int Offset => Animal * _cluster.Cells;

        // The cluster integrates every animal together in the neural phase.
        public void Advance(double seconds)
        {
        }

        public void SetDrive(int cell, float value)
        {
            value = Mathf.Max(0f, value);
            if (_sensory[cell] == value) return;
            _sensory[cell] = value;
            Push(cell);
        }

        public void SetDrive(int[] cells, float value)
        {
            value = Mathf.Max(0f, value);
            // Thousands of a fly's sensory cells are asked for every frame, and most of them feel what they felt before.
            foreach (var cell in cells)
            {
                if (_sensory[cell] == value) continue;
                _sensory[cell] = value;
                Push(cell);
            }
        }

        public void SetStimulus(int cell, float strength)
        {
            var rate = Mathf.Clamp01(strength) * 150f;
            if (Mathf.Approximately(_stimulus[cell], rate)) return;
            _stimulus[cell] = rate;
            if (rate > 0f) _cluster.EnsureMonitorSlot(cell);
            Push(cell);
        }

        public void ClearStimuli()
        {
            for (var cell = 0; cell < _stimulus.Length; cell++)
            {
                if (_stimulus[cell] == 0f) continue;
                _stimulus[cell] = 0f;
                Push(cell);
            }
        }

        public void SetBackgroundLevel(float level) => _cluster.SetBackgroundLevel(Animal, level);

        public float Activity(int cell) => Mathf.Clamp01(Output(cell) / 80f);

        // A cell whose spikes are not counted fires at least as often as it is driven; a receptor fires just so often.
        public float Output(int cell) => _counted[cell] ? _rate[cell] : _sensory[cell] + _stimulus[cell];

        public void Watch(int[] cells)
        {
            foreach (var cell in cells) _cluster.EnsureMonitorSlot(cell);
        }

        public void ReceiveCounts(NativeArray<uint> counts, int offset, int[] cells, int used, float duration)
        {
            if (duration <= 0f) return;
            var keep = Mathf.Exp(-duration / RateTimeConstant);
            for (var slot = 0; slot < used; slot++)
            {
                var cell = cells[slot];
                _counted[cell] = true;
                var observed = counts[offset + slot] / duration;
                _rate[cell] = _rate[cell] * keep + observed * (1f - keep);
            }
        }

        private void Push(int cell)
        {
            var total = _sensory[cell] + _stimulus[cell];
            var slot = _cluster.DriveSlot(cell);
            if (slot < 0)
            {
                if (total <= 0f) return;
                slot = _cluster.EnsureDriveSlot(cell);
                if (slot < 0) throw new InvalidOperationException("Stimulus capacity of the GPU brain is exhausted.");
            }

            _cluster.SetRate(Animal, slot, total);
        }
    }
}
