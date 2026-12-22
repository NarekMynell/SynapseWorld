using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using SynapseWorld.Simulation;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    // The weight of loose things. A thing at rest costs nothing: the physics engine is stepped only while something is
    // falling, sliding or rolling, and stops when the last of them has come to rest.
    //
    // One unit is a millimetre, so gravity is 9810 of them per second squared. At that scale things fall fast: a drop of
    // 30 mm takes 78 ms. The steps are short enough that nothing moves more than a few millimetres in one.
    internal sealed class HabitatPhysics : IHabitatPhysics, IMovingThings, ISettling, ISimulationStep
    {
        public const float Gravity = 9810f;
        // The engine starts to see a contact at this distance. Things put down by hand are left a little farther apart
        // than that (see PropHand), so the two always agree that there is no contact.
        public const float ContactOffset = 0.02f;

        private const float Step = 1f / 240f;
        private const int MaxStepsPerFrame = 10;
        private const float SettleSeconds = 2.5f;
        // Of each frame while the tank is being built, of which nothing is seen but how far it is.
        private const float SettleFrameMilliseconds = 200f;
        private const float WaterDrag = 14f;

        private readonly IHabitatLayout _layout;
        private readonly IKnownRest _rest;
        private readonly List<ILooseBody> _bodies = new List<ILooseBody>();
        private readonly List<ILooseBody> _moving = new List<ILooseBody>();
        private readonly List<Collider> _colliders = new List<Collider>();
        private readonly Collider[] _touched = new Collider[64];
        private readonly Dictionary<Rigidbody, ILooseBody> _byBody = new Dictionary<Rigidbody, ILooseBody>();
        private readonly int _looseMask;
        private float _owed;
        private bool _settling;

        public HabitatPhysics(IHabitatLayout layout, IKnownRest rest)
        {
            _layout = layout;
            _rest = rest;
            _looseMask = LayerMask.GetMask(HabitatLayers.Habitat);
            Physics.simulationMode = SimulationMode.Script;
            Physics.gravity = new Vector3(0f, -Gravity, 0f);
            Physics.defaultContactOffset = ContactOffset;
            Physics.bounceThreshold = 120f;
            Physics.sleepThreshold = 6f;
            Physics.defaultMaxDepenetrationVelocity = 60f;
            Physics.defaultSolverIterations = 8;

            // Loose things meet the soil, the stones, the glass and each other. Animals and living leaves are not
            // obstacles to them, and neither is the thing in the hand, which looks for room by itself.
            var loose = LayerMask.NameToLayer(HabitatLayers.Habitat);
            foreach (var other in new[] { HabitatLayers.Organisms, HabitatLayers.Foliage, HabitatLayers.Water })
            {
                Physics.IgnoreLayerCollision(loose, LayerMask.NameToLayer(other));
                Physics.IgnoreLayerCollision(PropHand.HeldLayer, LayerMask.NameToLayer(other));
            }
        }

        public SimulationPhase Phase => SimulationPhase.Environment;

        public PhysicsMaterial Grip { get; } = new PhysicsMaterial("Loose things")
        {
            dynamicFriction = 0.75f,
            staticFriction = 0.9f,
            bounciness = 0.05f,
            frictionCombine = PhysicsMaterialCombine.Maximum,
            bounceCombine = PhysicsMaterialCombine.Minimum,
        };

        public IReadOnlyList<Collider> Colliders => _colliders;

        public Vector3 VelocityOf(Collider collider) => collider != null && collider.attachedRigidbody != null ? collider.attachedRigidbody.linearVelocity : Vector3.zero;

        public void Add(ILooseBody body)
        {
            _bodies.Add(body);
            _byBody[body.Body] = body;
        }

        public void Remove(ILooseBody body)
        {
            _bodies.Remove(body);
            _byBody.Remove(body.Body);
            Rest(body);
        }

        public bool TryFind(Collider collider, out ILooseBody body)
        {
            body = null;
            return collider != null && collider.attachedRigidbody != null && _byBody.TryGetValue(collider.attachedRigidbody, out body);
        }

        public void Wake(ILooseBody body)
        {
            if (body.Body.isKinematic) return;
            body.Body.WakeUp();
            if (_moving.Contains(body)) return;
            _moving.Add(body);
            foreach (var part in body.Shape) _colliders.Add(part);
        }

        public void WakeAround(Bounds bounds)
        {
            var count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents + Vector3.one * 0.6f, _touched, Quaternion.identity, _looseMask, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var other = _touched[i].attachedRigidbody;
                if (other != null && _byBody.TryGetValue(other, out var body)) Wake(body);
            }
        }

        public void Advance(float seconds)
        {
            // Animals are moved by their own models; their places have to be known before anyone looks for them.
            Physics.SyncTransforms();
            // While the tank is being built SettleAsync takes the steps. More of them from here, as many as the frames happen
            // to ask for, would leave the things lying differently on every visit.
            if (_moving.Count == 0 || _settling)
            {
                _owed = 0f;
                return;
            }

            _owed = Mathf.Min(_owed + seconds, Step * MaxStepsPerFrame);
            while (_owed >= Step)
            {
                _owed -= Step;
                StepOnce(Step);
            }

            Follow();
        }

        public async UniTask SettleAsync(IProgress<float> progress, CancellationToken cancellationToken)
        {
            var known = _rest.TryLay(_bodies);
            if (!known) await FallAsync(progress, cancellationToken);
            foreach (var body in _bodies)
            {
                Recover(body);
                body.Body.linearVelocity = Vector3.zero;
                body.Body.angularVelocity = Vector3.zero;
                body.Body.Sleep();
                body.Draw();
            }

            _moving.Clear();
            _colliders.Clear();
            if (!known) _rest.Learn(_bodies);
        }

        private async UniTask FallAsync(IProgress<float> progress, CancellationToken cancellationToken)
        {
            _settling = true;
            try
            {
                foreach (var body in _bodies) Wake(body);
                var watch = System.Diagnostics.Stopwatch.StartNew();
                for (var t = 0f; t < SettleSeconds && _moving.Count > 0; t += Step * 2f)
                {
                    StepOnce(Step * 2f);
                    Quieten(t / SettleSeconds);
                    Follow(false);
                    if (watch.Elapsed.TotalMilliseconds < SettleFrameMilliseconds) continue;
                    progress?.Report(t / SettleSeconds);
                    await UniTask.Yield(cancellationToken);
                    watch.Restart();
                }
            }
            finally
            {
                _settling = false;
            }
        }

        private void StepOnce(float seconds)
        {
            for (var i = 0; i < _moving.Count; i++) Float(_moving[i]);
            Physics.Simulate(seconds);
        }

        // A heap of hundreds of things comes to rest slowly; the last tremors are taken out of it.
        private void Quieten(float progress)
        {
            var damping = Mathf.Lerp(0.2f, 12f, progress);
            foreach (var body in _moving)
            {
                body.Body.linearDamping = damping;
                body.Body.angularDamping = damping + 1f;
            }
        }

        private void Follow(bool draw = true)
        {
            // A moving thing wakes the ones it hits; they are found here.
            for (var i = 0; i < _bodies.Count; i++) if (!_bodies[i].Body.isKinematic && !_bodies[i].Body.IsSleeping()) Wake(_bodies[i]);
            for (var i = _moving.Count - 1; i >= 0; i--)
            {
                var body = _moving[i];
                Recover(body);
                if (draw) body.Draw();
                if (body.Body.isKinematic || body.Body.IsSleeping()) Rest(body);
            }
        }

        private void Rest(ILooseBody body)
        {
            if (!_moving.Remove(body)) return;
            foreach (var part in body.Shape) _colliders.Remove(part);
        }

        // Seawater lifts what is lighter than it, and slows everything.
        private void Float(ILooseBody loose)
        {
            var body = loose.Body;
            if (body.isKinematic) return;
            var centre = body.worldCenterOfMass;
            var half = Mathf.Max(0.2f, loose.Shape[0].bounds.extents.y);
            var under = _layout.IsInPool(centre.x, centre.z) ? Mathf.Clamp01((_layout.WaterLevel - centre.y + half) / (2f * half)) : 0f;
            body.linearDamping = 0.05f + WaterDrag * under;
            body.angularDamping = 1.2f + WaterDrag * under;
            if (under > 0f) body.AddForce(Vector3.up * (Gravity * under / loose.RelativeDensity), ForceMode.Acceleration);
        }

        // Nothing leaves the tank or ends up under its soil, whatever it was squeezed between.
        private void Recover(ILooseBody loose)
        {
            var body = loose.Body;
            var p = body.position;
            var inside = _layout.Interior;
            var ground = _layout.GroundHeight(p.x, p.z);
            var lost = p.x < inside.min.x || p.x > inside.max.x || p.z < inside.min.z || p.z > inside.max.z || p.y < ground - 4f;
            if (!lost) return;
            var x = Mathf.Clamp(p.x, inside.min.x + 4f, inside.max.x - 4f);
            var z = Mathf.Clamp(p.z, inside.min.z + 4f, inside.max.z - 4f);
            body.position = new Vector3(x, _layout.GroundHeight(x, z) + 3f, z);
            if (!body.isKinematic) body.linearVelocity = Vector3.zero;
        }
    }
}
