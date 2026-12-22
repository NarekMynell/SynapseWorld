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
        public void HandedOverConnections_LeaveTheStrongestPartnerOfEachCell()
        {
            var worm = ConnectomeFiles.Load("celegans");
            var handover = (ISynapseHandover)worm;
            var entries = worm.Chemical.EntryCount;
            var avbl = System.Array.IndexOf(worm.Cells.Names, "AVBL");
            var best = -1;
            var most = 0;
            for (var k = worm.Chemical.RowStart[avbl]; k < worm.Chemical.RowStart[avbl + 1]; k++)
            {
                if (System.Math.Abs(worm.Chemical.Weights[k]) <= most) continue;
                most = System.Math.Abs(worm.Chemical.Weights[k]);
                best = worm.Chemical.Targets[k];
            }

            handover.TakeChemical(out var rowStart, out var packed);

            Assert.That(packed.Length, Is.EqualTo(entries));
            Assert.That(rowStart[worm.CellCount], Is.EqualTo(entries));
            Assert.That(worm.Chemical.EntryCount, Is.Zero);
            Assert.That(worm.Chemical.RowCount, Is.EqualTo(worm.CellCount));
            Assert.That(handover.StrongestPartner[avbl], Is.EqualTo(best));
        }

        [Test]
        public void ReadingInParts_GivesTheSameConnections()
        {
            var file = ConnectomeFiles.Read("celegans")[0];
            var whole = new ConnectomeFactory().Create(file);
            var reading = new ConnectomeFactory().Begin();
            IConnectome parts;
            var steps = 1;
            while ((parts = reading.Advance(file, 100)) == null) steps++;

            Assert.That(steps, Is.GreaterThan(20));
            Assert.That(parts.Chemical.RowStart, Is.EqualTo(whole.Chemical.RowStart));
            Assert.That(parts.Chemical.Targets, Is.EqualTo(whole.Chemical.Targets));
            Assert.That(parts.Chemical.Weights, Is.EqualTo(whole.Chemical.Weights));
            Assert.That(parts.GapJunctions.Targets, Is.EqualTo(whole.GapJunctions.Targets));
            Assert.That(parts.Morphology.PointCount, Is.EqualTo(whole.Morphology.PointCount));
        }

        [Test]
        public void AFlysWiring_ComesInPiecesABrowserKeeps()
        {
            var pieces = ConnectomeFiles.Read("drosophila");

            var fly = new ConnectomeFactory().Create(pieces);

            Assert.That(pieces.Length, Is.GreaterThan(1));
            Assert.That(pieces, Has.All.Length.AtMost(5000000));
            Assert.That(fly.CellCount, Is.EqualTo(138639));
            Assert.That(fly.Chemical.EntryCount, Is.EqualTo(15091983));
            Assert.That(fly.Groups, Is.Not.Empty);
        }

        [Test]
        public void AWiringWithAPieceMissingOrCutShort_IsRefused()
        {
            var pieces = ConnectomeFiles.Read("drosophila");
            var short1 = (byte[][])pieces.Clone();
            System.Array.Resize(ref short1[1], short1[1].Length / 2);

            Assert.Throws<ConnectomeFormatException>(() => new ConnectomeFactory().Create(pieces[0]));
            Assert.Throws<ConnectomeFormatException>(() => new ConnectomeFactory().Create(short1));
        }

        [Test]
        public void PackedConnections_KeepTargetsAndSigns()
        {
            var worm = ConnectomeFiles.Load("celegans").Chemical;

            var unpacked = new SynapseMatrix(worm.RowStart, worm.Packed);

            Assert.That(worm.Weights, Has.Some.Negative);
            Assert.That(unpacked.Targets, Is.EqualTo(worm.Targets));
            Assert.That(unpacked.Weights, Is.EqualTo(worm.Weights));
            Assert.That(unpacked.EntryCount, Is.EqualTo(worm.EntryCount));
        }

        [Test]
        public void AFileThatIsNoConnectome_IsRefused()
        {
            Assert.Throws<ConnectomeFormatException>(() => new ConnectomeFactory().Create(new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 }));
            Assert.Throws<ConnectomeFormatException>(() => new ConnectomeFactory().Create(new byte[0]));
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
