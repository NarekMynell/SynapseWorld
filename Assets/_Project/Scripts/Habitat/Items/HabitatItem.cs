using System.Collections.Generic;
using SynapseWorld.Core.Meshes;
using SynapseWorld.Habitat.Configs;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatItem : IOwnedHabitatItem, IHeldProp
    {
        private readonly IHabitatPhysics _physics;
        private readonly int _groundMask;
        private ILooseBody _base;

        // `loose` is null for what has no solid shape of its own: a drop, a paste, a film.
        public HabitatItem(int id, SubstanceDefinition substance, Vector3 normal, IHabitatItemView view, ILooseBody loose, IHabitatPhysics physics)
        {
            Id = id;
            Substance = substance;
            Normal = normal;
            View = view;
            Loose = loose;
            _physics = physics;
            _groundMask = LayerMask.GetMask(HabitatLayers.Habitat);
            StayOnBase();
        }

        public int Id { get; }

        public SubstanceDefinition Substance { get; }

        public Vector3 Position => View.Position;

        public Vector3 Normal { get; private set; }

        public string Label => Substance.DisplayName;

        public float Radius => Substance.Radius;

        public float Amount { get; private set; } = 1f;

        public IHabitatItemView View { get; }

        public Transform Root => View.Root;

        public ILooseBody Loose { get; }

        public void AppendShapes(List<DrawnShape> shapes) => View.AppendShapes(shapes);

        public void Lay(Vector3 point, Vector3 normal)
        {
            Normal = normal;
            LeaveBase();
            View.Lay(point, normal);
            StayOnBase();
        }

        public float DistanceTo(Vector3 point)
        {
            var local = View.Root.InverseTransformPoint(point);
            var across = new Vector2(local.x, local.z).magnitude;
            var r = Radius;
            switch (Substance.Shape)
            {
                case SubstanceShape.Slice:
                    var height = r * 0.34f;
                    return Gap(across - r * 1.05f, Mathf.Max(-local.y, local.y - height));
                case SubstanceShape.Lawn:
                    return Gap(across - r * 0.9f, Mathf.Abs(local.y) - 0.5f);
                default:
                    // Domes and lozenges: how far outside the ellipsoid, measured along its own proportions.
                    var flat = Substance.Shape == SubstanceShape.Drop ? 0.42f : 0.52f;
                    var out01 = Mathf.Sqrt(across * across + local.y * local.y / (flat * flat)) / r;
                    return Mathf.Max(0f, out01 - 1f) * r * (across > r ? 1f : flat);
            }
        }

        private static float Gap(float across, float above)
        {
            // Feet rest on a surface, not in it: a tenth of a millimetre is contact.
            const float touch = 0.1f;
            var a = Mathf.Max(0f, across - touch);
            var b = Mathf.Max(0f, above - touch);
            return Mathf.Sqrt(a * a + b * b);
        }

        public void Consume(float fraction)
        {
            Amount = Mathf.Max(0f, Amount - Mathf.Max(0f, fraction));
            View.ShowAmount(Amount);
        }

        public void Dispose()
        {
            LeaveBase();
            if (Loose != null) _physics.Remove(Loose);
            View.Dispose();
        }

        // A drop on a stone goes with the stone when the stone is moved.
        private void StayOnBase()
        {
            if (Loose != null) return;
            var up = Normal;
            if (!Physics.Raycast(Position + up * 0.6f, -up, out var hit, 1.6f, _groundMask, QueryTriggerInteraction.Ignore)) return;
            if (!_physics.TryFind(hit.collider, out _base)) return;
            _base.Attach(Root);
        }

        private void LeaveBase()
        {
            _base?.Detach(Root);
            _base = null;
        }
    }
}
