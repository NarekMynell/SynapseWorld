using System;
using NUnit.Framework;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Tests
{
    public sealed class GradedNetworkTests
    {
        [Test]
        public void AtRest_StaysAtEquilibrium()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var network = new NeuralNetworkFactory(null).CreateGraded(worm, new GradedNetworkSettings());

            network.Advance(2.0);

            for (var i = 0; i < worm.CellCount; i++) Assert.That(Math.Abs(network.Activity(i)), Is.LessThan(0.02f), worm.Cells.Names[i]);
        }

        [Test]
        public void NociceptorDrive_ActivatesReversalCommandInterneurons()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var network = new NeuralNetworkFactory(null).CreateGraded(worm, new GradedNetworkSettings());
            foreach (var cell in worm.Group("nociception")) network.SetDrive(cell, 20f);

            network.Advance(2.0);

            Assert.That(network.Activity(Array.IndexOf(worm.Cells.Names, "ASHL")), Is.GreaterThan(0.4f));
            Assert.That(network.Activity(Array.IndexOf(worm.Cells.Names, "AVAL")), Is.GreaterThan(0.005f));
        }

        [Test]
        public void AnimalsOfOneConnectome_ShareItsWiringAndNothingElse()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var factory = new NeuralNetworkFactory(null);
            var disturbed = factory.CreateGraded(worm, new GradedNetworkSettings { NoiseCurrent = 1f, Seed = 1 });
            var beside = factory.CreateGraded(worm, new GradedNetworkSettings { NoiseCurrent = 1f, Seed = 2 });
            var alone = new NeuralNetworkFactory(null).CreateGraded(worm, new GradedNetworkSettings { NoiseCurrent = 1f, Seed = 2 });
            foreach (var cell in worm.Group("nociception")) disturbed.SetDrive(cell, 20f);

            disturbed.Advance(1.0);
            beside.Advance(1.0);
            alone.Advance(1.0);

            for (var i = 0; i < worm.CellCount; i++) Assert.That(beside.Activity(i), Is.EqualTo(alone.Activity(i)), worm.Cells.Names[i]);
        }

        [Test]
        public void OtherMembranes_HaveARestingStateOfTheirOwn()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var factory = new NeuralNetworkFactory(null);
            factory.CreateGraded(worm, new GradedNetworkSettings());
            var leaky = factory.CreateGraded(worm, new GradedNetworkSettings { LeakConductance = 40f, LeakReversal = -60f });

            leaky.Advance(2.0);

            for (var i = 0; i < worm.CellCount; i++) Assert.That(Math.Abs(leaky.Activity(i)), Is.LessThan(0.02f), worm.Cells.Names[i]);
        }
    }
}
