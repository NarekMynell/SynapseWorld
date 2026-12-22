using System.IO;
using NUnit.Framework;
using SynapseWorld.Neuro.Logic;
using SynapseWorld.Organisms.Worm;

namespace SynapseWorld.Organisms.Tests
{
    // The receptors of the worm are each given one current a step, the last one written: a cell that stood in two of the
    // groups that are driven would answer only to the second.
    public sealed class WormNeuronsTests
    {
        [TestCase("celegans")]
        [TestCase("celegans-male")]
        public void NoReceptor_StandsInTwoDrivenGroups(string species)
        {
            var connectome = Load(species);
            var cells = new WormNeurons(connectome);
            var driven = new[]
            {
                cells.SaltOn, cells.SaltOff, cells.Awa, cells.Awb, cells.Awc, cells.Ash, cells.Adl, cells.Ask, cells.Asj, cells.Afd,
                cells.Oxygen, cells.Co2, cells.FoodMechano, cells.FoodChemo, cells.TouchAnterior, cells.TouchPosterior, cells.Flp,
                cells.Pvd, cells.NoseTip
            };

            var times = new int[connectome.CellCount];
            foreach (var group in driven)
                foreach (var cell in group) times[cell]++;

            for (var cell = 0; cell < times.Length; cell++) Assert.That(times[cell], Is.LessThan(2), connectome.Cells.Names[cell]);
        }

        [Test]
        public void EveryCellThatSensesLight_IsGivenItsLight()
        {
            var connectome = Load("celegans");
            var cells = new WormNeurons(connectome);

            Assert.That(connectome.TryGroup("light", out var light), Is.True);
            foreach (var cell in light)
            {
                var given = System.Array.IndexOf(cells.Asj, cell) >= 0 || System.Array.IndexOf(cells.Ash, cell) >= 0 ||
                            System.Array.IndexOf(cells.Awb, cell) >= 0 || System.Array.IndexOf(cells.Ask, cell) >= 0;
                Assert.That(given, Is.True, connectome.Cells.Names[cell]);
            }
        }

        private static IConnectome Load(string species) =>
            new ConnectomeFactory().Create(File.ReadAllBytes(Path.Combine("Assets", "StreamingAssets", "Connectomes", species + ".cnx")));
    }
}
