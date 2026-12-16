using System;
using System.Collections.Generic;
using UnityEngine;

namespace SynapseWorld.Habitat.Items
{
    internal sealed class LooseBody : ILooseBody
    {
        // Seawater, milligrams per cubic millimetre.
        private const float WaterDensity = 1.025f;

        private readonly Action _draw;
        private readonly List<Rider> _riders = new List<Rider>();

        public LooseBody(Rigidbody body, Collider[] shape, float density, Action draw)
        {
            Body = body;
            Shape = shape;
            RelativeDensity = density / WaterDensity;
            _draw = draw;
        }

        public Rigidbody Body { get; }

        public Collider[] Shape { get; }

        public float RelativeDensity { get; }

        public void Draw()
        {
            _draw?.Invoke();
            var t = Body.transform;
            for (var i = 0; i < _riders.Count; i++)
            {
                var rider = _riders[i];
                if (rider.Transform != null) rider.Transform.SetPositionAndRotation(t.position + t.rotation * rider.Offset, t.rotation * rider.Turn);
            }
        }

        public void Attach(Transform rider)
        {
            var t = Body.transform;
            var back = Quaternion.Inverse(t.rotation);
            _riders.Add(new Rider(rider, back * (rider.position - t.position), back * rider.rotation));
        }

        public void Detach(Transform rider) => _riders.RemoveAll(r => r.Transform == rider);

        private readonly struct Rider
        {
            public Rider(Transform transform, Vector3 offset, Quaternion turn)
            {
                Transform = transform;
                Offset = offset;
                Turn = turn;
            }

            public Transform Transform { get; }

            public Vector3 Offset { get; }

            public Quaternion Turn { get; }
        }
    }
}
