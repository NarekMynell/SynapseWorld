using NUnit.Framework;
using SynapseWorld.Habitat.Fields;
using UnityEngine;

namespace SynapseWorld.Habitat.Tests
{
    public sealed class PheromoneFieldTests
    {
        private const float Diffusivity = 5e-4f;
        private const float Footprint = 0.03f;
        private const float Film = 0.01f;
        private const float Released = 1000f;
        private static readonly Vector3 Point = new Vector3(10.13f, 0f, -5.07f);

        // Surface concentration of an instantaneous source on wet ground below, pM, until the wet layer (1 mm) is full.
        private static float HalfSpace(float age, float distance)
        {
            var spread = Footprint * Footprint + 2f * Diffusivity * age;
            var depth = Mathf.Min(1f, Mathf.Sqrt(Film * Film + Mathf.PI * Diffusivity * age));
            return Released / (2f * Mathf.PI * spread * depth) * Mathf.Exp(-distance * distance / (2f * spread));
        }

        [TestCase(10f, 0f)]
        [TestCase(60f, 0f)]
        [TestCase(60f, 0.3f)]
        [TestCase(300f, 0f)]
        [TestCase(300f, 1f)]
        public void YoungDeposit_MatchesDiffusionIntoWetGround(float age, float distance)
        {
            var field = new PheromoneField(new OpenFloor());
            field.Release(Point, Released);

            Run(field, age);

            var picomolar = field.Concentration(Point + Vector3.right * distance) * 1000f;
            Assert.That(picomolar, Is.EqualTo(HalfSpace(age, distance)).Within(5).Percent);
        }

        [Test]
        public void HandOverToTheGrid_KeepsTheAmount()
        {
            var field = new PheromoneField(new OpenFloor());
            field.Release(Point, Released);

            Run(field, 700f);

            // pM over mm² of ground, through its 1 mm of water, is attomoles.
            const float step = 0.1f;
            var total = 0f;
            for (var x = -5f; x <= 5f; x += step)
            for (var z = -5f; z <= 5f; z += step)
                total += field.Concentration(Point + new Vector3(x, 0f, z)) * 1000f * step * step;
            Assert.That(total, Is.EqualTo(Released).Within(3).Percent);
        }

        [Test]
        public void Trail_IsNarrowWhileFresh()
        {
            var field = new PheromoneField(new OpenFloor());
            for (var i = 0; i < 100; i++)
            {
                field.Release(Point + Vector3.forward * (i * 0.02f), 6f);
                field.Advance(0.1f);
            }

            Run(field, 5f);

            var onTrail = field.Concentration(Point + Vector3.forward);
            var aside = field.Concentration(Point + Vector3.forward + Vector3.right * 0.5f);
            Assert.That(aside, Is.LessThan(onTrail * 0.01f));
        }

        private static void Run(PheromoneField field, float seconds)
        {
            for (var t = 0f; t < seconds - 1e-3f; t += 0.1f) field.Advance(0.1f);
        }

        private sealed class OpenFloor : IHabitatLayout
        {
            public Bounds Interior => new Bounds(Vector3.zero, new Vector3(60f, 20f, 40f));

            public Vector3 PoolCentre => new Vector3(1000f, 0f, 1000f);

            public Vector2 PoolRadii => Vector2.zero;

            public float WaterLevel => -100f;

            public float GroundHeight(float x, float z) => 0f;

            public bool IsSubmerged(Vector3 position) => false;

            public bool IsInPool(float x, float z) => false;
        }
    }
}
