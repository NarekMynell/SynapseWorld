using SynapseWorld.Simulation.Configs;
using UnityEngine;

namespace SynapseWorld.Simulation
{
    // Simulated time has a price, the milliseconds of work each second of it takes, and a frame takes as much as its budget
    // pays for. The price is known as soon as a step has been taken, whatever its length, so the pace finds its place at
    // once and comes back by itself when the work gets less.
    internal sealed class SimulationPace : ISimulationPace
    {
        // What a new frame leaves of the frames before it in the price: a single slow one hardly moves it.
        private const float Memory = 0.93f;
        private const float Behind = 1.02f;
        // How quickly longer steps are tried again after the graphics card has fallen behind.
        private const float Regain = 1.05f;
        private const float Longest = 1f;

        private readonly SimulationConfig _config;
        private double _seconds;
        private double _milliseconds;
        // The longest step the graphics card is known to keep up with, seconds.
        private float _room = Longest;

        public SimulationPace(SimulationConfig config) => _config = config;

        public float Take(float wanted)
        {
            var paid = _milliseconds > 0.0 ? (float)(_config.FrameBudgetMilliseconds * _seconds / _milliseconds) : wanted;
            return Mathf.Clamp(Mathf.Min(paid, _room), wanted * _config.MinimumThrottle, wanted);
        }

        public void Account(float step, float milliseconds, float lag)
        {
            if (step <= 0f) return;
            _seconds = _seconds * Memory + step;
            _milliseconds = _milliseconds * Memory + milliseconds;
            _room = lag > Behind ? step / Mathf.Lerp(1f, lag, 0.5f) : Mathf.Min(_room * Regain, Longest);
        }
    }
}
