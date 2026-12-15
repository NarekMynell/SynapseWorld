using System;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class RigidPropFactory : IRigidPropFactory
    {
        private readonly IPropRegistry _registry;

        public RigidPropFactory(IPropRegistry registry) => _registry = registry;

        public IRigidProp Attach(GameObject owner, Action moved = null)
        {
            var body = owner.AddComponent<Rigidbody>();
            var volume = 0f;
            foreach (var collider in owner.GetComponents<Collider>())
            {
                collider.sharedMaterial = _registry.Grip;
                var size = collider.bounds.size;
                volume += size.x * size.y * size.z * 0.5f;
            }

            return new RigidProp(body, _registry, volume, moved);
        }
    }
}
