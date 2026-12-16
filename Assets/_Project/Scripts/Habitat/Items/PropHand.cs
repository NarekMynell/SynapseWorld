using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // Moves a held thing. Each frame the thing starts at the near side of the tank on the pointer's line of sight and is
    // swept along it, with its real solid shape, until it would touch something. That is where it is shown: always in
    // plain view under the pointer, never inside anything. The same shapes and a slightly wider margin than the physics
    // engine's are used, so when it is let go the engine finds it free and simply lets it fall.
    internal sealed class PropHand : IPropHand
    {
        // Out of reach of the pointer, the animals and the camera while it is held.
        public const int HeldLayer = 2;

        private const float Skin = 0.05f;
        private const int Attempts = 14;
        private const float GlideSeconds = 0.03f;

        private readonly IHabitatLayout _layout;
        private readonly IHabitatPhysics _physics;
        private readonly int _solidMask;
        private readonly int _restMask;
        private readonly int _layer;
        private readonly Collider[] _near = new Collider[48];
        private IHeldProp _held;
        private Vector3 _free;
        private Quaternion _rotation;
        // From the point of the thing that was taken hold of to its centre, across the line of sight.
        private Vector3 _grip;

        public PropHand(IHabitatLayout layout, IHabitatPhysics physics)
        {
            _layout = layout;
            _physics = physics;
            _layer = LayerMask.NameToLayer(HabitatLayers.Habitat);
            _solidMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Glass);
            _restMask = LayerMask.GetMask(HabitatLayers.Habitat, HabitatLayers.Foliage);
        }

        public IHabitatProp Held => _held;

        public bool Fits { get; private set; } = true;

        public void Take(IHabitatProp prop, Ray pointer)
        {
            if (!(prop is IHeldProp held)) return;
            _held = held;
            Fits = true;
            var centre = prop.Position;
            _grip = centre - pointer.GetPoint(Vector3.Dot(centre - pointer.origin, pointer.direction));
            SetLayer(held.Root, HeldLayer);
            var loose = held.Loose;
            if (loose == null) return;
            _free = loose.Body.position;
            _rotation = loose.Body.rotation;
            var left = loose.Shape[0].bounds;
            foreach (var part in loose.Shape) left.Encapsulate(part.bounds);
            loose.Body.linearVelocity = Vector3.zero;
            loose.Body.angularVelocity = Vector3.zero;
            loose.Body.isKinematic = true;
            // What lay on it loses its support now.
            _physics.WakeAround(left);
        }

        public void Carry(Ray pointer, float seconds)
        {
            if (_held == null) return;
            var ray = new Ray(pointer.origin + _grip, pointer.direction);
            var loose = _held.Loose;
            if (loose == null)
            {
                // A drop or a film has no body of its own: it lies on whatever surface is under the pointer.
                Fits = Physics.Raycast(pointer, out var hit, 5000f, _restMask, QueryTriggerInteraction.Ignore);
                if (Fits) _held.Lay(hit.point, hit.normal);
                return;
            }

            Fits = FindRoom(loose, ray, out var place);
            if (Fits) _free = place;
            // The place can jump, from the top of a stone to the ground behind it; the thing glides there.
            var body = loose.Body.transform;
            body.SetPositionAndRotation(Vector3.Lerp(body.position, _free, seconds <= 0f ? 1f : 1f - Mathf.Exp(-seconds / GlideSeconds)), _rotation);
            loose.Draw();
        }

        public void Turn(float degrees) => _rotation = Quaternion.AngleAxis(degrees, Vector3.up) * _rotation;

        public void Release()
        {
            if (_held == null) return;
            SetLayer(_held.Root, _layer);
            var loose = _held.Loose;
            _held = null;
            if (loose == null)
            {
                Physics.SyncTransforms();
                return;
            }

            loose.Body.transform.SetPositionAndRotation(_free, _rotation);
            Physics.SyncTransforms();
            loose.Body.isKinematic = false;
            loose.Body.linearVelocity = Vector3.zero;
            loose.Body.angularVelocity = Vector3.zero;
            loose.Draw();
            _physics.Wake(loose);
            Fits = true;
        }

        private bool FindRoom(ILooseBody loose, Ray ray, out Vector3 place)
        {
            var reach = Reach(loose);
            var room = _layout.Interior;
            room.Expand(new Vector3(-2f * Mathf.Min(reach, room.extents.x * 0.9f), 0f, -2f * Mathf.Min(reach, room.extents.z * 0.9f)));
            ray = Into(room, ray);
            place = _free;
            var start = room.Contains(ray.origin) || !room.IntersectRay(ray, out var enter) ? 0f : Mathf.Max(0f, enter) + 0.01f;

            var direction = ray.direction;
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var from = room.ClosestPoint(ray.GetPoint(start));
                // Pointing at the cut face of the soil behind the glass means the edge of the ground above it.
                var soil = _layout.GroundHeight(from.x, from.z) + reach;
                if (from.y < soil)
                {
                    from.y = soil + 1f;
                    direction = Vector3.down;
                }

                if (IsFree(loose, from))
                {
                    Put(loose, from);
                    var far = loose.Body.SweepTest(direction, out var hit, 2000f, QueryTriggerInteraction.Ignore) ? hit.distance : 0f;
                    place = Inside(room, from + direction * Mathf.Max(0f, far - Skin));
                    return MakeRoom(loose, ref place);
                }

                // The near side is taken (a stone against the glass): look a little farther along, or higher.
                if (direction == Vector3.down) ray.origin += Vector3.up * (reach * 0.5f);
                else start += reach * 0.5f;
            }

            return false;
        }

        // A line of sight that passes beside the room there is for the thing is moved to its nearest edge, so the thing
        // slides along the glass.
        private static Ray Into(Bounds room, Ray ray)
        {
            if (room.Contains(ray.origin) || room.IntersectRay(ray)) return ray;
            var along = Mathf.Max(0f, Vector3.Dot(room.center - ray.origin, ray.direction));
            var nearest = ray.GetPoint(along);
            var edge = Vector3.MoveTowards(room.ClosestPoint(nearest), room.center, 0.1f);
            return new Ray(ray.origin + edge - nearest, ray.direction);
        }

        private Vector3 Inside(Bounds room, Vector3 p)
        {
            p.x = Mathf.Clamp(p.x, room.min.x, room.max.x);
            p.z = Mathf.Clamp(p.z, room.min.z, room.max.z);
            p.y = Mathf.Clamp(p.y, _layout.GroundHeight(p.x, p.z), room.max.y);
            return p;
        }

        private bool IsFree(ILooseBody loose, Vector3 at)
        {
            var count = Around(loose, at);
            for (var i = 0; i < count; i++)
            {
                foreach (var part in loose.Shape) if (Overlap(part, at, _near[i], out _, out _)) return false;
            }

            return true;
        }

        // Pushes the place out of whatever it still overlaps, by the shortest way.
        private bool MakeRoom(ILooseBody loose, ref Vector3 place)
        {
            for (var attempt = 0; attempt < Attempts; attempt++)
            {
                var clear = true;
                var count = Around(loose, place);
                for (var i = 0; i < count; i++)
                {
                    foreach (var part in loose.Shape)
                    {
                        if (!Overlap(part, place, _near[i], out var way, out var depth)) continue;
                        place += way * (depth + Skin);
                        clear = false;
                    }
                }

                if (clear) return true;
            }

            return false;
        }

        private int Around(ILooseBody loose, Vector3 at) => Physics.OverlapSphereNonAlloc(at, Reach(loose) + Skin, _near, _solidMask, QueryTriggerInteraction.Ignore);

        private bool Overlap(Collider part, Vector3 at, Collider other, out Vector3 way, out float depth)
        {
            var t = other.transform;
            return Physics.ComputePenetration(part, at, _rotation, other, t.position, t.rotation, out way, out depth) && depth > 1e-4f;
        }

        // Farthest point of the thing from its own origin.
        private static float Reach(ILooseBody loose)
        {
            var origin = loose.Body.position;
            var reach = 0f;
            foreach (var part in loose.Shape)
            {
                var b = part.bounds;
                reach = Mathf.Max(reach, Vector3.Distance(b.center, origin) + b.extents.magnitude);
            }

            return reach;
        }

        private void Put(ILooseBody loose, Vector3 at)
        {
            loose.Body.transform.SetPositionAndRotation(at, _rotation);
            Physics.SyncTransforms();
        }

        private static void SetLayer(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            for (var i = 0; i < root.childCount; i++) root.GetChild(i).gameObject.layer = layer;
        }
    }
}
