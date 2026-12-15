using SynapseWorld.Habitat;
using UnityEngine;

namespace SynapseWorld.Organisms.Core
{
    // Rigid swimmer at low Reynolds number: velocity and turning follow propulsion almost instantly (inertia is
    // negligible), the body rolls about its long axis while swimming, and sinks when propulsion stops. It cannot pass
    // through anything solid: it stops against it and slides along it.
    internal sealed class SwimmerBody
    {
        private readonly float _radius;
        private readonly float _reach;

        // `radius` is the body's thickness for bumping into things; `reach` is how far it extends from its centre,
        // which is how deep the centre has to stay for the whole animal to be under water.
        public SwimmerBody(Vector3 position, Quaternion rotation, float radius, float reach)
        {
            Position = position;
            Rotation = rotation;
            _radius = radius;
            _reach = reach;
        }

        public Vector3 Position { get; private set; }

        public Quaternion Rotation { get; private set; }

        public Vector3 Velocity { get; private set; }

        // Thrust along the body's +Z (mm/s), turning rates about body Y and X (rad/s), roll about Z (rad/s), sinking (mm/s).
        // Returns true, with the contact, when the body ran into something this step.
        public bool Step(IHabitatLayout layout, ISurface surface, float dt, float thrust, float yaw, float pitch, float roll, float sinking,
            float responseSeconds, out SurfaceContact contact)
        {
            Rotation = Quaternion.Normalize(Rotation * Quaternion.Euler(pitch * Mathf.Rad2Deg * dt, yaw * Mathf.Rad2Deg * dt, roll * Mathf.Rad2Deg * dt));
            var target = Rotation * Vector3.forward * thrust + Vector3.down * sinking;
            Velocity = Vector3.Lerp(Velocity, target, 1f - Mathf.Exp(-dt / Mathf.Max(responseSeconds, 1e-3f)));
            var touched = surface.Sweep(Position, Position + Velocity * dt, _radius, out var reached, out contact);
            if (touched) Velocity = Vector3.ProjectOnPlane(Velocity, contact.Normal);
            Position = reached;
            Contain(layout);
            return touched;
        }

        private void Contain(IHabitatLayout layout)
        {
            var p = Position;
            var top = layout.WaterLevel - _reach;
            if (p.y > top) p.y = top;
            var floor = layout.GroundHeight(p.x, p.z) + _radius;
            if (p.y < floor) p.y = floor;
            if (!layout.IsInPool(p.x, p.z))
            {
                var centre = layout.PoolCentre;
                var toCentre = new Vector3(centre.x - p.x, 0f, centre.z - p.z);
                p += toCentre.normalized * Mathf.Min(toCentre.magnitude, 0.5f);
                Rotation = Quaternion.Slerp(Rotation, Quaternion.LookRotation(toCentre.normalized + Vector3.up * 0.01f), 0.2f);
            }

            Position = p;
        }
    }
}
