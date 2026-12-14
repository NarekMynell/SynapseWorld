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
            var network = new GradedNetwork(worm, new GradedNetworkSettings());

            network.Advance(2.0);

            for (var i = 0; i < worm.CellCount; i++) Assert.That(Math.Abs(network.Activity(i)), Is.LessThan(0.02f), worm.Cells.Names[i]);
        }

        [Test]
        public void NociceptorDrive_ActivatesReversalCommandInterneurons()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var network = new GradedNetwork(worm, new GradedNetworkSettings());
            foreach (var cell in worm.Group("nociception")) network.SetDrive(cell, 20f);

            network.Advance(2.0);

            Assert.That(network.Activity(Array.IndexOf(worm.Cells.Names, "ASHL")), Is.GreaterThan(0.4f));
            Assert.That(network.Activity(Array.IndexOf(worm.Cells.Names, "AVAL")), Is.GreaterThan(0.005f));
        }
    }
}
