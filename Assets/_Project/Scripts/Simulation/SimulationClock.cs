using System.Collections.Generic;
using System.Diagnostics;
using SynapseWorld.Simulation.Configs;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Simulation
{
    // Advances every simulation system once per frame in phase order. When simulated time costs more work than a frame has
    // room for, the clock slows it instead of skipping neural steps, and reports the achieved real-time factor.
    internal sealed class SimulationClock : ISimulationClock, ISimulationControl, ITickable
    {
        private readonly SimulationConfig _config;
        private readonly ISimulationPace _pace;
        private readonly ISimulationStep[] _steps;
        private readonly ISimulationLoad[] _loads;
        private readonly Stopwatch _watch = new Stopwatch();
        private float _factor = 1f;

        public SimulationClock(SimulationConfig config, ISimulationPace pace, IEnumerable<ISimulationStep> steps, IEnumerable<ISimulationLoad> loads)
        {
            _config = config;
            _pace = pace;
            var ordered = new List<ISimulationStep>(steps);
            ordered.Sort((a, b) => a.Phase.CompareTo(b.Phase));
            _steps = ordered.ToArray();
            _loads = new List<ISimulationLoad>(loads).ToArray();
        }

        public double Time { get; private set; }

        public float RequestedSpeed { get; private set; } = 1f;

        public float RealTimeFactor => IsPaused ? 0f : _factor;

        public bool IsPaused { get; private set; }

        public float FrameStep { get; private set; }

        public void SetPaused(bool paused) => IsPaused = paused;

        public void SetSpeed(float speed) => RequestedSpeed = Mathf.Clamp(speed, 0.01f, 8f);

        public void Tick()
        {
            var real = UnityEngine.Time.unscaledDeltaTime;
            FrameStep = IsPaused ? 0f : _pace.Take(Mathf.Min(real, _config.MaxFrameSeconds) * RequestedSpeed);

            _watch.Reset();
            for (var i = 0; i < _steps.Length; i++)
            {
                if (GrowsWithTime(_steps[i].Phase)) _watch.Start();
                else _watch.Stop();
                _steps[i].Advance(FrameStep);
            }

            _watch.Stop();
            if (IsPaused) return;

            Time += FrameStep;
            var lag = 1f;
            for (var i = 0; i < _loads.Length; i++) lag = Mathf.Max(lag, _loads[i].Lag);
            _pace.Account(FrameStep, (float)_watch.Elapsed.TotalMilliseconds, lag);
            if (real > 0f) _factor = Mathf.Lerp(_factor, FrameStep / real, 0.1f);
        }

        // The phases that integrate over the step. What the others do they do once a frame, however short the step, and
        // slowing the world down for them would gain nothing.
        private static bool GrowsWithTime(SimulationPhase phase) =>
            phase == SimulationPhase.Environment || phase == SimulationPhase.Neural || phase == SimulationPhase.Mechanics;
    }
}
