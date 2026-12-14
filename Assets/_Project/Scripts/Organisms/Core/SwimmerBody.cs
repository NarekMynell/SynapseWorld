using SynapseWorld.Habitat;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // Rigid swimmer at low Reynolds number: velocity and turning follow propulsion almost instantly (inertia is
    // negligible), the body rolls about its long axis while swimming, and sinks when propulsion stops.
    internal sealed class SwimmerBody
    {
        private readonly IHabitatLayout _layout;
        private readonly float _radius;

        public SwimmerBody(IHabitatLayout layout, Vector3 position, Quaternion rotation, float radius)
        {
            _layout = layout;
            Position = position;
            Rotation = rotation;
            _radius = radius;
        }

        public Vector3 Position { get; private set; }

        public Quaternion Rotation { get; private set; }

        public Vector3 Velocity { get; private set; }

        // Thrust along the body's +Z (mm/s), turning rates about body Y and X (rad/s), roll about Z (rad/s), sinking (mm/s).
        public void Step(float dt, float thrust, float yaw, float pitch, float roll, float sinking, float responseSeconds)
        {
            Rotation *= Quaternion.Euler(pitch * Mathf.Rad2Deg * dt, yaw * Mathf.Rad2Deg * dt, roll * Mathf.Rad2Deg * dt);
            var target = Rotation * Vector3.forward * thrust + Vector3.down * sinking;
            Velocity = Vector3.Lerp(Velocity, target, 1f - Mathf.Exp(-dt / Mathf.Max(responseSeconds, 1e-3f)));
            Position += Velocity * dt;
            Contain();
        }

        public void Nudge(Vector3 displacement)
        {
            Position += displacement;
            Contain();
        }

        private void Contain()
        {
            var p = Position;
            var top = _layout.WaterLevel - _radius;
            if (p.y > top) p.y = top;
            var floor = _layout.GroundHeight(p.x, p.z) + _radius;
            if (p.y < floor) p.y = floor;
            if (!_layout.IsInPool(p.x, p.z))
            {
                var centre = _layout.PoolCentre;
                var toCentre = new Vector3(centre.x - p.x, 0f, centre.z - p.z);
                p += toCentre.normalized * Mathf.Min(toCentre.magnitude, 0.5f);
                Rotation = Quaternion.Slerp(Rotation, Quaternion.LookRotation(toCentre.normalized + Vector3.up * 0.01f), 0.2f);
            }

            Position = p;
        }
    }
}
