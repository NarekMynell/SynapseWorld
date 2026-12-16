using System;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class LooseBodyFactory : ILooseBodyFactory
    {
        private readonly IHabitatPhysics _physics;

        public LooseBodyFactory(IHabitatPhysics physics) => _physics = physics;

        public ILooseBody Create(GameObject owner, float density, float volume, Action draw = null)
        {
            var shape = owner.GetComponents<Collider>();
            foreach (var part in shape) part.sharedMaterial = _physics.Grip;
            var body = owner.AddComponent<Rigidbody>();
            body.mass = Mathf.Max(0.05f, volume * density);
            body.linearDamping = 0.05f;
            body.angularDamping = 1.2f;
            body.maxAngularVelocity = 60f;
            body.maxLinearVelocity = 3000f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.Sleep();
            var loose = new LooseBody(body, shape, density, draw);
            _physics.Add(loose);
            return loose;
        }
    }
}
