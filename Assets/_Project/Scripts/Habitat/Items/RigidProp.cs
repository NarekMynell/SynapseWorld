using System;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // The physics of a loose thing. Until it is picked up it lies parked where it was placed, as a body that does not
    // move. Carried, it is out of the world. Let go, it is an ordinary rigid body: it falls under gravity, lands on
    // whatever is below, rolls, and is parked again once it has come to rest.
    //
    // One unit is a millimetre, so gravity and the limits on speed are scaled to it.
    internal sealed class RigidProp : IMovingProp
    {
        public const float Gravity = 9810f;
        private const float DensityMgPerMm3 = 0.0024f;
        private const float MaxActiveSeconds = 25f;

        private readonly Rigidbody _body;
        private readonly IPropRegistry _registry;
        private readonly Action _moved;
        private float _active;

        // `moved` carries the drawing along when it is not on the body itself.
        public RigidProp(GameObject owner, IPropRegistry registry, Action moved = null)
        {
            _registry = registry;
            _moved = moved;
            _body = owner.AddComponent<Rigidbody>();
            var volume = 0f;
            foreach (var collider in owner.GetComponents<Collider>())
            {
                collider.sharedMaterial = registry.Grip;
                var size = collider.bounds.size;
                volume += size.x * size.y * size.z * 0.5f;
            }

            _body.mass = Mathf.Clamp(volume * DensityMgPerMm3, 0.02f, 40f);
            _body.linearDamping = 0.05f;
            _body.angularDamping = 1.2f;
            _body.maxLinearVelocity = 4000f;
            _body.maxAngularVelocity = 60f;
            _body.maxDepenetrationVelocity = 80f;
            _body.sleepThreshold = 0.5f;
            _body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            _body.isKinematic = true;
        }

        // Picked up: out of the world until it is put down.
        public void Hold()
        {
            _body.isKinematic = true;
            _body.detectCollisions = false;
        }

        public void Place(Vector3 position, Quaternion rotation)
        {
            _body.transform.SetPositionAndRotation(position, rotation);
            _moved?.Invoke();
        }

        // Put down: from here on gravity decides.
        public void Release()
        {
            Physics.SyncTransforms();
            _body.detectCollisions = true;
            _body.isKinematic = false;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _body.WakeUp();
            _active = 0f;
            _registry.Moving(this);
        }

        public bool Follow()
        {
            _moved?.Invoke();
            _active += Time.unscaledDeltaTime;
            if (_body == null) return true;
            if (!_body.IsSleeping() && _active < MaxActiveSeconds) return false;
            _body.isKinematic = true;
            return true;
        }
    }
}
