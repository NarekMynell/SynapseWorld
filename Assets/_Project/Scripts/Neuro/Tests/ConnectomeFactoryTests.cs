using NUnit.Framework;
using SynapseWorld.Neuro.Logic;

namespace SynapseWorld.Neuro.Tests
{
    public sealed class ConnectomeFactoryTests
    {
        [Test]
        public void Worm_HasNeuronsMusclesAndBothSynapseKinds()
        {
            var worm = ConnectomeFiles.Load("celegans");

            Assert.That(worm.CellCount, Is.EqualTo(397));
            Assert.That(worm.Chemical.EntryCount, Is.GreaterThan(4000));
            Assert.That(worm.GapJunctions.EntryCount, Is.GreaterThan(2000));
            Assert.That(worm.Group("muscle.dorsal").Length + worm.Group("muscle.ventral").Length, Is.EqualTo(95));
            Assert.That(worm.Morphology, Is.Not.Null);
        }

        [Test]
        public void Worm_GabaergicMotorNeuronsInhibitMuscles()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var dd1 = System.Array.IndexOf(worm.Cells.Names, "DD1");

            var inhibitory = 0;
            for (var k = worm.Chemical.RowStart[dd1]; k < worm.Chemical.RowStart[dd1 + 1]; k++)
            {
                if (worm.Cells.Classes[worm.Chemical.Targets[k]] == CellClass.Muscle && worm.Chemical.Weights[k] < 0) inhibitory++;
            }

            Assert.That(inhibitory, Is.GreaterThan(0));
        }

        [Test]
        public void GapJunctions_AreSymmetric()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var gaps = worm.GapJunctions;

            for (var r = 0; r < gaps.RowCount; r++)
            {
                for (var k = gaps.RowStart[r]; k < gaps.RowStart[r + 1]; k++)
                {
                    var other = gaps.Targets[k];
                    var found = false;
                    for (var j = gaps.RowStart[other]; j < gaps.RowStart[other + 1]; j++) found |= gaps.Targets[j] == r && gaps.Weights[j] == gaps.Weights[k];
                    Assert.That(found, $"{worm.Cells.Names[r]}-{worm.Cells.Names[other]}");
                }
            }
        }

        [Test]
        public void SmallSpecies_DecodeWithGroups()
        {
            var ciona = ConnectomeFiles.Load("ciona");
            var larva = ConnectomeFiles.Load("platynereis");

            Assert.That(ciona.Group("motor.left").Length, Is.EqualTo(5));
            Assert.That(larva.Group("cilia.prototroch").Length, Is.GreaterThan(10));
            Assert.That(larva.Morphology.PointCount, Is.GreaterThan(larva.CellCount));
        }
    }
}
