using NUnit.Framework;
using SynapseWorld.Organisms.Worm;
using UnityEngine;

namespace SynapseWorld.Organisms.Tests
{
    // A worm's growth from the egg to its full length, and the body that is made the size it has reached.
    public sealed class WormLifeTests
    {
        [Test]
        public void Larva_GrowsFromAQuarterOfItsLengthToAllOfIt_AndNeverShrinks()
        {
            Assert.That(WormLife.Length(0f), Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(WormLife.Length(WormLife.FullHours), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(WormLife.Length(WormLife.Grown), Is.EqualTo(1f));
            var before = 0f;
            for (var hours = 0f; hours < WormLife.FullHours + 5f; hours += 0.25f)
            {
                var length = WormLife.Length(hours);
                Assert.That(length, Is.GreaterThanOrEqualTo(before));
                before = length;
            }
        }

        [Test]
        public void Stages_FollowOneAnotherUpToTheAdult()
        {
            Assert.That(WormLife.Stage(0f), Is.EqualTo(1));
            Assert.That(WormLife.Stage(WormLife.AdultHours - 0.01f), Is.EqualTo(4));
            Assert.That(WormLife.Stage(WormLife.AdultHours), Is.EqualTo(5));
        }

        [Test]
        public void ResizedBody_IsAsLongAndAsThickAsAsked()
        {
            var body = new WormBody(1f, WormAnatomy.Radii(1f), Vector3.zero, Vector3.right);
            var full = body.Radii[WormAnatomy.Segments / 2];
            body.Resize(0.25f, 0.2f);
            // Level ground under the thinner body.
            for (var i = 0; i <= WormAnatomy.Segments; i++) body.Support[i] = -body.Radii[i];
            body.ClearLoads();
            body.Settle(0f);
            body.Step(1f / 120f);
            var length = 0f;
            for (var i = 0; i < WormAnatomy.Segments; i++) length += Vector3.Distance(body.Nodes[i], body.Nodes[i + 1]);

            Assert.That(length, Is.EqualTo(0.25f).Within(2.5e-4f));
            Assert.That(body.Radii[WormAnatomy.Segments / 2], Is.EqualTo(full * 0.2f).Within(1e-6f));
        }
    }
}
