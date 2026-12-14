using System.Collections.Generic;
using System.Diagnostics;
using SynapseWorld.Simulation.Configs;
using VContainer.Unity;

namespace SynapseWorld.Simulation
{
    // Advances every simulation system once per frame in phase order. When the work outgrows the frame budget the
    // clock slows simulated time instead of skipping neural steps, and reports the achieved real-time factor.
    internal sealed class SimulationClock : ISimulationClock, ISimulationControl, ITickable
    {
        private readonly SimulationConfig _config;
        private readonly ISimulationStep[] _steps;
        private readonly ISimulationLoad[] _loads;
        private readonly Stopwatch _watch = new Stopwatch();
        private float _throttle = 1f;
        private float _factor = 1f;

        public SimulationClock(SimulationConfig config, IEnumerable<ISimulationStep> steps, IEnumerable<ISimulationLoad> loads)
        {
            _config = config;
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

        public void SetSpeed(float speed) => RequestedSpeed = UnityEngine.Mathf.Clamp(speed, 0.01f, 8f);

        public void Tick()
        {
            var real = UnityEngine.Mathf.Min(UnityEngine.Time.unscaledDeltaTime, _config.MaxFrameSeconds);
            FrameStep = IsPaused ? 0f : real * RequestedSpeed * _throttle;

            _watch.Restart();
            for (var i = 0; i < _steps.Length; i++) _steps[i].Advance(FrameStep);
            _watch.Stop();

            Time += FrameStep;
            Regulate((float)_watch.Elapsed.TotalMilliseconds, real);
        }

        private void Regulate(float workMilliseconds, float realSeconds)
        {
            if (IsPaused) return;
            var budget = _config.FrameBudgetMilliseconds;
            var lag = 1f;
            for (var i = 0; i < _loads.Length; i++) lag = UnityEngine.Mathf.Max(lag, _loads[i].Lag);
            if (lag > 1.02f) _throttle /= UnityEngine.Mathf.Lerp(1f, lag, 0.5f);
            else if (workMilliseconds > budget) _throttle *= UnityEngine.Mathf.Lerp(1f, budget / workMilliseconds, 0.5f);
            else if (workMilliseconds < budget * 0.6f) _throttle *= 1.05f;
            _throttle = UnityEngine.Mathf.Clamp(_throttle, _config.MinimumThrottle, 1f);

            var achieved = realSeconds > 0f ? FrameStep / realSeconds : 0f;
            _factor = UnityEngine.Mathf.Lerp(_factor, achieved, 0.1f);
        }
    }
}
