using UnityEngine;

namespace SynapseWorld.Interaction
{
    // Follows a moving point smoothly and without falling behind it: a critically damped tracking filter, which knows
    // the point's velocity as well as its place. An animal walking over grains bobs up and down with every step; the
    // view that follows it does not.
    internal sealed class PointTracker
    {
        private readonly float _seconds;
        private Vector3 _velocity;

        public PointTracker(float seconds) => _seconds = seconds;

        public Vector3 Position { get; private set; }

        public void Start(Vector3 position)
        {
            Position = position;
            _velocity = Vector3.zero;
        }

        public void Follow(Vector3 target, float dt)
        {
            if (dt <= 0f) return;
            var keep = Mathf.Exp(-dt / _seconds);
            var predicted = Position + _velocity * dt;
            var miss = target - predicted;
            Position = predicted + miss * (1f - keep * keep);
            _velocity += miss * ((1f - keep) * (1f - keep) / dt);
        }
    }
}
