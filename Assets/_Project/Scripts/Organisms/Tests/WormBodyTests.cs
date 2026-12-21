using NUnit.Framework;
using SynapseWorld.Organisms.Worm;
using UnityEngine;

namespace SynapseWorld.Organisms.Tests
{
    // The worm's body against what resistive force theory says of a body whose bends travel, and against the things
    // that must hold whatever it does: its length, staying where nothing moves it, stopping at what is in its way.
    public sealed class WormBodyTests
    {
        private const float Step = 1f / 120f;
        private const int Last = WormAnatomy.Segments;

        private static WormBody Body() => new WormBody(1f, WormAnatomy.Radii(1f), Vector3.zero, Vector3.right);

        // Joints asked for a travelling wave of bends, stiff enough to follow it.
        private static void Wave(WormBody body, float time, float bend, float wavelength, float frequency)
        {
            for (var joint = 1; joint < Last; joint++)
            {
                body.Rest[joint] = bend * body.Spacing * Mathf.Sin(2f * Mathf.PI * (frequency * time - (float)joint / Last / wavelength));
                body.Firmness[joint] = 2e-3f / body.Spacing;
            }
        }

        private static Vector3 Middle(WormBody body)
        {
            var sum = Vector3.zero;
            foreach (var node in body.Nodes) sum += node;
            return sum / body.Nodes.Length;
        }

        private static float Crawl(WormBody body, float bend, float wavelength, float frequency, float ratio)
        {
            body.SetMedium(1f, ratio);
            var start = Vector3.zero;
            var time = 0f;
            for (var step = 0; step < 120 * 30; step++)
            {
                time += Step;
                Wave(body, time, bend, wavelength, frequency);
                body.ClearLoads();
                body.Step(Step);
                if (step == 120 * 10) start = Middle(body);
            }

            return (Middle(body) - start).magnitude / 20f;
        }

        [TestCase(3.5f, 0.67f)]
        [TestCase(5f, 0.65f)]
        public void TravellingWave_CrawlsAsResistiveForceTheorySays(float bend, float wavelength)
        {
            const float frequency = 0.4f;
            const float ratio = 40f;
            var speed = Crawl(Body(), bend, wavelength, frequency, ratio);

            // For an endless sine wave of small slope the body advances by this share of the wave's own speed.
            var slope = bend * wavelength / (2f * Mathf.PI);
            var half = slope * slope / 2f;
            var share = (ratio - 1f) * half / (1f + ratio * half);
            Assert.That(speed / (wavelength * frequency), Is.EqualTo(share).Within(0.1f), "share of the wave speed");
        }

        [Test]
        public void TravellingWave_GoesNowhereWhereDragIsTheSameAllRound()
        {
            var speed = Crawl(Body(), 3.5f, 0.67f, 0.4f, 1f);
            Assert.That(speed, Is.LessThan(0.005f));
        }

        [Test]
        public void Body_KeepsItsLength()
        {
            var body = Body();
            Crawl(body, 5f, 0.65f, 0.4f, 40f);
            var length = 0f;
            for (var i = 0; i < Last; i++) length += Vector3.Distance(body.Nodes[i], body.Nodes[i + 1]);
            Assert.That(length, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void Body_AtRest_StaysWhereItIs()
        {
            var body = Body();
            body.SetMedium(1f, 40f);
            var before = Middle(body);
            for (var joint = 1; joint < Last; joint++) body.Firmness[joint] = 2e-3f / body.Spacing;
            for (var step = 0; step < 600; step++)
            {
                body.ClearLoads();
                body.Step(Step);
            }

            Assert.That((Middle(body) - before).magnitude, Is.LessThan(1e-5f));
        }

        [Test]
        public void Head_PushedAgainstAWall_StopsThere()
        {
            var body = Body();
            body.SetMedium(1f, 40f);
            const float wall = 0.05f;
            for (var step = 0; step < 120 * 20; step++)
            {
                Wave(body, step * Step, 5f, 0.65f, 0.4f);
                body.ClearLoads();
                // A wall across the way, a twentieth of a millimetre ahead of where the head starts.
                for (var i = 0; i < body.Nodes.Length; i++)
                {
                    var depth = body.Nodes[i].x - wall;
                    if (depth > 0f) body.Press(i, -1f, 0f, depth, WormContact.Stiffness);
                }

                body.Step(Step);
            }

            var farthest = float.MinValue;
            foreach (var node in body.Nodes) farthest = Mathf.Max(farthest, node.x);
            Assert.That(farthest, Is.LessThan(wall + 0.02f), "the body is held at the wall");
            Assert.That(farthest, Is.GreaterThan(wall - 0.1f), "and has not been thrown back from it");
        }

        [Test]
        public void BodyLaidOnAStep_BridgesItAndDrawsItsJointsTogether()
        {
            var body = Body();
            // The ground under the front half lies a fifth of a millimetre higher.
            for (var i = 0; i < body.Nodes.Length; i++) body.Support[i] = i < Last / 2 ? 0.2f : 0f;
            for (var step = 0; step < 60; step++) body.Settle(1f / 60f);

            Assert.That(body.Nodes[0].y, Is.EqualTo(0.2f + body.Radii[0]).Within(1e-3f));
            Assert.That(body.Nodes[Last].y, Is.EqualTo(body.Radii[Last]).Within(1e-3f));
            for (var i = 0; i < Last; i++)
                Assert.That(Mathf.Abs(body.Nodes[i + 1].y - body.Nodes[i].y), Is.LessThanOrEqualTo(0.86f * body.Spacing), "no stretch of it stands steeper than it can lie");
        }
    }
}
