using NUnit.Framework;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Tests
{
    public sealed class SpikingNetworkTests
    {
        private static IConnectome Chain(int weight)
        {
            var cells = new CellTable(2, new string[0]);
            var chemical = new SynapseMatrix(new[] { 0, 1, 1 }, new[] { 1 }, new[] { weight });
            var empty = new SynapseMatrix(new[] { 0, 0, 0 }, new int[0], new int[0]);
            return new Connectome(new ConnectomeMetadata(), cells, chemical, new[] { 1, -1 }, empty, new System.Collections.Generic.Dictionary<string, int[]>(), null, null);
        }

        [Test]
        public void WithoutInput_StaysSilent()
        {
            var network = new SpikingNetwork(Chain(100), new SpikingNetworkSettings());

            network.Advance(1.0);

            Assert.That(network.Output(0), Is.EqualTo(0f));
            Assert.That(network.Output(1), Is.EqualTo(0f));
        }

        [Test]
        public void PoissonDrive_SetsTheSensoryFiringRate()
        {
            var network = new SpikingNetwork(Chain(0), new SpikingNetworkSettings { Seed = 7 });
            network.SetDrive(0, 100f);

            network.Advance(2.0);

            Assert.That(network.Output(0), Is.InRange(60f, 140f));
        }

        [Test]
        public void StrongExcitatoryConnection_PropagatesActivity()
        {
            var network = new SpikingNetwork(Chain(60), new SpikingNetworkSettings { Seed = 3 });
            network.SetDrive(0, 80f);

            network.Advance(2.0);

            Assert.That(network.Output(1), Is.GreaterThan(10f));
        }

        [Test]
        public void InhibitoryConnection_NeverExcites()
        {
            var network = new SpikingNetwork(Chain(-60), new SpikingNetworkSettings { Seed = 3 });
            network.SetDrive(0, 150f);

            network.Advance(2.0);

            Assert.That(network.Output(1), Is.EqualTo(0f));
        }
    }
}
