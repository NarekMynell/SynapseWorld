using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace SynapseWorld.Interaction.Tests
{
    // The choice of resolution against made-up machines: a player that works so long on a frame, and a graphics card that
    // needs so long for one of full resolution, before a display of 60 frames a second.
    public sealed class PictureResolutionTests
    {
        private const float Display = 1f / 60f;

        [Test]
        public void KeepsFullResolutionWhereTheCardKeepsUp()
        {
            var resolution = new PictureResolution();
            Run(resolution, 120f, work: _ => 0.007f, card: _ => 0.012f, share => Assert.That(share, Is.EqualTo(1f)));
        }

        [Test]
        public void FindsAResolutionTheCardKeepsUpWith([Values(0.024f, 0.035f, 0.05f)] float card)
        {
            var resolution = new PictureResolution();
            Run(resolution, 10f, work: _ => 0.007f, card: _ => card);
            Assert.That(resolution.Share, Is.LessThan(1f));
            Assert.That(card * resolution.Share * resolution.Share, Is.LessThan(0.0205f));
        }

        [Test]
        public void LeavesThePictureAloneWhenThePlayerIsWhatIsSlow()
        {
            var resolution = new PictureResolution();
            Run(resolution, 60f, work: _ => 0.03f, card: _ => 0.01f, share => Assert.That(share, Is.EqualTo(1f)));
        }

        [Test]
        public void TakesTheResolutionBackWhenItWasNotTheReason()
        {
            // A browser that saves energy shows 30 frames a second whatever is drawn.
            var resolution = new PictureResolution();
            var coarse = 0f;
            Run(resolution, 600f, work: _ => 0.007f, card: _ => 0.01f, share => coarse += share < 1f ? 1f / 30f : 0f, display: 1f / 30f);
            Assert.That(resolution.Share, Is.EqualTo(1f));
            Assert.That(coarse, Is.LessThan(12f));
        }

        [Test]
        public void ReturnsToFullResolutionWhenThereIsLessToDraw()
        {
            var resolution = new PictureResolution();
            Run(resolution, 200f, work: _ => 0.007f, card: at => at < 60f ? 0.04f : 0.01f);
            Assert.That(resolution.Share, Is.EqualTo(1f));
        }

        [Test]
        public void ChangesLessAndLessOftenWhileFullResolutionIsTooMuch()
        {
            var resolution = new PictureResolution();
            var changes = new List<float>();
            var (at, last) = (0f, 1f);
            Run(resolution, 1800f, work: _ => 0.007f, card: _ => 0.03f, share =>
            {
                at += Display;
                if (Math.Abs(share - last) > 0.01f) changes.Add(at);
                last = share;
            });
            Assert.That(changes.Count, Is.LessThan(20));
            Assert.That(changes[changes.Count - 1] - changes[changes.Count - 3], Is.GreaterThan(400f));
        }

        [Test]
        public void IgnoresAPageThatWasHidden()
        {
            var resolution = new PictureResolution();
            for (var i = 0; i < 40; i++)
            {
                resolution.Account(5f, 0.007f);
                for (var f = 0; f < 30; f++) resolution.Account(Display, 0.007f);
                Assert.That(resolution.Share, Is.EqualTo(1f));
            }
        }

        // Frames follow at the pace of the slowest of the three, and never quite evenly.
        private static void Run(IPictureResolution resolution, float seconds, Func<float, float> work, Func<float, float> card, Action<float> each = null, float display = Display)
        {
            var random = new Random(5);
            for (var at = 0f; at < seconds;)
            {
                var busy = work(at) * (0.9f + 0.2f * (float)random.NextDouble());
                var drawing = card(at) * resolution.Share * resolution.Share * (0.9f + 0.2f * (float)random.NextDouble());
                var interval = Math.Max(display, Math.Max(busy, drawing));
                resolution.Account(interval, busy);
                each?.Invoke(resolution.Share);
                at += interval;
            }
        }
    }
}
