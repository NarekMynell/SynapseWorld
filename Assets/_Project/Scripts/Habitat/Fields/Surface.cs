using UnityEngine;

namespace SynapseWorld.Habitat.Fields
{
    internal sealed class Surface : ISurface
    {
        // Rays that land on ground this flat, coming from above, also meet the relief lying on it.
        private const float FlatNormal = 0.5f;
        private const float Skin = 0.005f;

        private readonly IHabitatLayout _layout;
        private readonly IReliefMap _relief;
        private readonly int _solid;
        private readonly int _ground;

        public Surface(IHabitatLayout layout, IReliefMap relief)
        {
            _layout = layout;
            _relief = relief;
            _solid = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Glass, HabitatLayers.Foliage);
            _ground = LayerMask.GetMask(HabitatLayers.Habitat);
        }

        public bool Cast(Vector3 origin, Vector3 direction, float distance, bool waterCarries, out SurfaceContact contact)
        {
            contact = default;
            // Relief has no collider: a ray that ends inside a cushion of moss finds it by the ground the moss lies on.
            var down = direction.y < -FlatNormal;
            var found = Physics.Raycast(origin, direction, out var hit, down ? distance - _relief.Tallest / direction.y : distance, _solid,
                QueryTriggerInteraction.Ignore);
            var reach = hit.distance;
            if (found)
            {
                var point = hit.point;
                if (down && hit.normal.y > FlatNormal)
                {
                    point.y = _relief.Top(point.x, point.z, point.y);
                    reach = (point.y - origin.y) / direction.y;
                }

                found = reach <= distance;
                if (found) contact = new SurfaceContact(point, hit.normal, SurfaceMedium.Solid, hit.collider);
            }

            if (!waterCarries || direction.y >= 0f || origin.y < _layout.WaterLevel) return found;
            var along = (origin.y - _layout.WaterLevel) / -direction.y;
            if (along > distance || found && along >= reach) return found;
            var wet = origin + direction * along;
            if (!_layout.IsInPool(wet.x, wet.z)) return found;
            contact = new SurfaceContact(wet, Vector3.up, SurfaceMedium.Water, null);
            return true;
        }

        public float Ground(Vector3 point, float clearance)
        {
            var from = new Vector3(point.x, point.y + clearance, point.z);
            var height = Physics.Raycast(from, Vector3.down, out var hit, clearance + 20f, _ground, QueryTriggerInteraction.Ignore)
                ? hit.point.y
                : _layout.GroundHeight(point.x, point.z);
            return _relief.Top(point.x, point.z, height);
        }

        public bool Clear(Vector3 centre, float radius) => !Physics.CheckSphere(centre, radius, _solid, QueryTriggerInteraction.Ignore);

        public bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 reached, out SurfaceContact contact)
        {
            contact = default;
            reached = to;
            var travel = to - from;
            var distance = travel.magnitude;
            if (distance < 1e-6f) return false;
            var direction = travel / distance;
            if (!Physics.SphereCast(from, radius, direction, out var hit, distance + Skin, _solid, QueryTriggerInteraction.Ignore)) return false;
            reached = from + direction * Mathf.Max(0f, hit.distance - Skin);
            contact = new SurfaceContact(hit.point, hit.normal, SurfaceMedium.Solid, hit.collider);
            return true;
        }
    }
}
