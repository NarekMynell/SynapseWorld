using System.Linq;
using NUnit.Framework;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Fly;
using UnityEngine;

namespace SynapseWorld.Organisms.Tests
{
    // How a fly stands: on level ground its feet are down and still, and on a blade narrower than its stance they all
    // find a hold and bring the body over it.
    public sealed class FlyFeetTests
    {
        private const float Step = 1f / 60f;

        private static FlyAnatomy Anatomy => new FlyAnatomy(1f);

        // A flat strip through the origin, along the world's z.
        private sealed class Strip : ISurface
        {
            private readonly float _half;

            public Strip(float half)
            {
                _half = half;
            }

            public int Casts { get; private set; }

            public bool Holds(Vector3 point) => Mathf.Abs(point.y) < 1e-3f && Mathf.Abs(point.x) <= _half;

            public bool Cast(Vector3 origin, Vector3 direction, float distance, bool waterCarries, out SurfaceContact contact)
            {
                Casts++;
                contact = default;
                if (direction.y > -1e-3f || origin.y < 0f || origin.y / -direction.y > distance) return false;
                var point = origin + direction * (origin.y / -direction.y);
                if (Mathf.Abs(point.x) > _half) return false;
                contact = new SurfaceContact(new Vector3(point.x, 0f, point.z), Vector3.up, SurfaceMedium.Solid, null);
                return true;
            }

            public float Ground(Vector3 point, float clearance) => 0f;

            public bool Clear(Vector3 centre, float radius) => true;

            public bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 reached, out SurfaceContact contact)
            {
                contact = default;
                reached = to;
                return false;
            }
        }

        private static Pose Body(float x, float heading) => new Pose(new Vector3(x, Anatomy.StandHeight, 0f), Quaternion.Euler(0f, heading, 0f));

        private static Pose Stand(IFlyFeet feet, Pose body, float seconds)
        {
            for (var t = 0f; t < seconds; t += Step) body = feet.Stand(body, Step);
            return body;
        }

        [Test]
        public void AFlyThatStopsInTheMiddleOfAStep_PutsAllItsFeetDown()
        {
            var ground = new Strip(100f);
            var feet = new FlyFeet(ground, Anatomy);
            var body = Body(0f, 30f);
            feet.SetDown(body);
            for (var i = 0; i < 40; i++)
            {
                body.position += body.forward * (12f * Step);
                body = feet.Walk(body, 12f, 0f, Step);
            }

            Assert.That(feet.Places.Any(place => !ground.Holds(place)), "some feet are in the air while it walks");
            Stand(feet, body, 0.3f);
            Assert.That(feet.Places.All(ground.Holds), "a foot stayed in the air");
        }

        [Test]
        public void AFlyThatStandsStill_LooksForNothing()
        {
            var ground = new Strip(100f);
            var feet = new FlyFeet(ground, Anatomy);
            var body = Body(3f, 75f);
            feet.SetDown(body);
            var stood = Stand(feet, body, 0.5f);
            var casts = ground.Casts;
            stood = Stand(feet, stood, 1f);
            Assert.That(ground.Casts, Is.EqualTo(casts));
            Assert.That(Vector3.Distance(stood.position, body.position), Is.LessThan(1e-4f));
            Assert.That(Quaternion.Angle(stood.rotation, body.rotation), Is.LessThan(0.01f));
        }

        [TestCase(0.2f, 0.15f, 50f)]
        [TestCase(0.35f, -0.3f, -70f)]
        [TestCase(0.35f, 0f, 90f)]
        public void OnABladeNarrowerThanItsStance_AFlyComesToLieAlongIt(float half, float x, float heading)
        {
            var blade = new Strip(half);
            var feet = new FlyFeet(blade, Anatomy);
            var body = Body(x, heading);
            feet.SetDown(body);
            body = Stand(feet, body, 4f);
            Assert.That(feet.Places.Count(blade.Holds), Is.EqualTo(6), "feet with a hold");
            Assert.That(Mathf.Abs(body.position.x), Is.LessThan(0.12f), "beside the middle of the blade");
            Assert.That(Mathf.Abs(Vector3.Dot(body.forward, Vector3.forward)), Is.GreaterThan(Mathf.Cos(8f * Mathf.Deg2Rad)), "across the blade");
        }
    }
}
