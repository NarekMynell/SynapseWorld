using System.Collections.Generic;
using UnityEngine;
using VContainer.Unity;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class HabitatProps : IHabitatProps, IPropRegistry, ILateTickable
    {
        private readonly Dictionary<Collider, IHabitatProp> _byCollider = new Dictionary<Collider, IHabitatProp>();
        private readonly List<IHabitatProp> _all = new List<IHabitatProp>();
        private readonly List<IMovingProp> _moving = new List<IMovingProp>();

        public HabitatProps()
        {
            // One unit is a millimetre: gravity is 9810 of them per second squared, and loose things do not collide with
            // the animals' hit boxes, which only mark where an animal is.
            Physics.gravity = new Vector3(0f, -RigidProp.Gravity, 0f);
            Physics.IgnoreLayerCollision(LayerMask.NameToLayer(HabitatLayers.Habitat), LayerMask.NameToLayer(HabitatLayers.Organisms));
        }

        public PhysicsMaterial Grip { get; } = new PhysicsMaterial("Loose things")
        {
            dynamicFriction = 0.7f,
            staticFriction = 0.8f,
            bounciness = 0.05f,
            frictionCombine = PhysicsMaterialCombine.Maximum,
            bounceCombine = PhysicsMaterialCombine.Minimum,
        };

        public IReadOnlyList<IHabitatProp> All => _all;

        public bool TryFind(Collider collider, out IHabitatProp prop) => _byCollider.TryGetValue(collider, out prop);

        public void Register(Collider collider, IHabitatProp prop)
        {
            if (!_byCollider.ContainsKey(collider) && !_all.Contains(prop)) _all.Add(prop);
            _byCollider[collider] = prop;
        }

        public void Unregister(Collider collider)
        {
            if (_byCollider.TryGetValue(collider, out var prop)) _all.Remove(prop);
            _byCollider.Remove(collider);
        }

        public void Moving(IMovingProp prop)
        {
            if (!_moving.Contains(prop)) _moving.Add(prop);
        }

        public void LateTick()
        {
            for (var i = _moving.Count - 1; i >= 0; i--)
            {
                if (!_moving[i].Follow()) continue;
                _moving.RemoveAt(i);
            }
        }
    }
}
