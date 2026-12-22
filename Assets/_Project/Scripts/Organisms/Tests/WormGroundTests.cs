using System;
using System.Collections.Generic;
using NUnit.Framework;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Worm;
using UnityEngine;

namespace SynapseWorld.Organisms.Tests
{
    // What a worm lies on where the ground goes under water: it sinks to the bottom, and its body knows how much of it
    // is in the water.
    public sealed class WormGroundTests
    {
        private const float Shore = 0.5f;
        private const float Depth = 3f;

        // Level land with a pool that begins at the shore, its water level with the land.
        private sealed class Pool : ISurface, IHabitatLayout, IMovingThings
        {
            public Bounds Interior { get; } = new Bounds(Vector3.zero, Vector3.one * 100f);

            public Vector3 PoolCentre => new Vector3(20f, 0f, 0f);

            public Vector2 PoolRadii => new Vector2(20f - Shore, 50f);

            public float WaterLevel => 0f;

            public IReadOnlyList<Collider> Colliders { get; } = Array.Empty<Collider>();

            public float GroundHeight(float x, float z) => x > Shore ? -Depth : 0f;

            public bool IsInPool(float x, float z) => GroundHeight(x, z) < WaterLevel;

            public bool IsSubmerged(Vector3 position) => position.y < WaterLevel && IsInPool(position.x, position.z);

            public float Ground(Vector3 point, float clearance) => GroundHeight(point.x, point.z);

            public Vector3 VelocityOf(Collider collider) => Vector3.zero;

            public bool Clear(Vector3 centre, float radius) => true;

            public bool Cast(Vector3 origin, Vector3 direction, float distance, bool waterCarries, out SurfaceContact contact)
            {
                contact = default;
                return false;
            }

            public bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 reached, out SurfaceContact contact)
            {
                contact = default;
                reached = to;
                return false;
            }
        }

        // The body lies from its head at x back toward smaller x.
        private static (WormBody Body, WormGround Ground) Worm(float headAt)
        {
            var body = new WormBody(1f, WormAnatomy.Radii(1f), new Vector3(headAt, 0.03f, 0f), Vector3.right);
            var pool = new Pool();
            return (body, new WormGround(pool, pool, pool, body, body));
        }

        private static void Lie(WormBody body, WormGround ground, float seconds)
        {
            const float step = 1f / 60f;
            for (var time = 0f; time < seconds; time += step)
            {
                ground.Survey(step, true);
                body.Settle(step);
            }
        }

        [Test]
        public void OnLand_NothingOfTheBodyIsUnderWater()
        {
            var (body, ground) = Worm(0f);
            Lie(body, ground, 1f);
            Assert.That(ground.Submerged, Is.Zero);
            foreach (var support in body.Support) Assert.That(support, Is.Zero);
        }

        [Test]
        public void OverDeepWater_TheBodySinksSlowlyToTheBottom()
        {
            var (body, ground) = Worm(10f);
            Lie(body, ground, 2f);
            var middle = WormAnatomy.Segments / 2;
            Assert.That(ground.Submerged, Is.EqualTo(1f));
            Assert.That(body.Nodes[middle].y, Is.LessThan(-0.3f).And.GreaterThan(-Depth / 2f));

            Lie(body, ground, 20f);
            Assert.That(body.Nodes[middle].y, Is.EqualTo(body.Radii[middle] - Depth).Within(0.01f));
        }

        [Test]
        public void AcrossTheShore_TheShareUnderWaterIsThatPastIt()
        {
            var (body, ground) = Worm(Shore + 0.5f);
            Lie(body, ground, 0.5f);
            Assert.That(ground.Submerged, Is.EqualTo(0.5f).Within(0.05f));
        }
    }
}
