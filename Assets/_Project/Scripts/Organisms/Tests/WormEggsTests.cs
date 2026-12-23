using NUnit.Framework;
using SynapseWorld.Habitat;
using SynapseWorld.Organisms.Core;
using SynapseWorld.Organisms.Worm;
using UnityEngine;

namespace SynapseWorld.Organisms.Tests
{
    // The eggs on the ground: which are due, and that an egg taken away is the one that was meant, wherever in the store
    // it has come to be since it was found.
    public sealed class WormEggsTests
    {
        private const float Due = 100f;

        private sealed class Tank : ISurface, IClimateReadout, IOrganismMaterials
        {
            public ClimateState State => default;

            public Material Worm => null;

            public Material WormMale => null;

            public Material FlyCuticle => null;

            public Material FlyEye => null;

            public Material Wing => null;

            public Material Larva => null;

            public Material Tunic => null;

            public Material Notochord => null;

            public Material AnnelidSkin => null;

            public Material Cilia => null;

            public Material Chaeta => null;

            public Material Eyecup => null;

            public Material Yolk => null;

            public Material Lipid => null;

            public Material FlyEgg => null;

            public Material Egg => null;

            public Material Pigment => null;

            public float Ground(Vector3 point, float clearance) => 0f;

            public bool Clear(Vector3 centre, float radius) => true;

            public bool Cast(Vector3 origin, Vector3 direction, float distance, bool waterCarries, out SurfaceContact contact)
            {
                contact = default;
                return false;
            }

            public bool Sweep(Vector3 from, Vector3 to, float radius, out Vector3 reached, out SurfaceContact contact)
            {
                contact = default;
                reached = to;
                return false;
            }
        }

        private WormEggs _eggs;

        [SetUp]
        public void SetUp()
        {
            var tank = new Tank();
            _eggs = new WormEggs(tank, tank, tank);
        }

        [TearDown]
        public void TearDown() => _eggs.Dispose();

        private void Lay(float x, float age, int brood = 1) => _eggs.Lay(new Vector3(x, 0f, 0f), Vector3.right, age, false, brood);

        private LaidEgg FirstDue(int from = 0)
        {
            Assert.That(_eggs.TryFindDue(Due, from, out _, out var egg), Is.True);
            return egg;
        }

        [Test]
        public void OnlyEggsOldEnough_AreDue()
        {
            Lay(1f, 0f);
            Lay(2f, Due);
            Assert.That(FirstDue().Position.x, Is.EqualTo(2f));
            Assert.That(_eggs.TryFindDue(Due, 2, out _, out _), Is.False);
        }

        [Test]
        public void ADayOfOneBrood_LeavesTheOthersAsOldAsTheyWere()
        {
            Lay(1f, 0f, 1);
            Lay(2f, 0f, 2);
            _eggs.Age(2, Due);
            Assert.That(FirstDue().Position.x, Is.EqualTo(2f));
        }

        [Test]
        public void Remove_TakesTheEggOfThatNumber_ThoughItHasMoved()
        {
            Lay(1f, Due);
            Lay(2f, 0f);
            Lay(3f, Due);
            var last = FirstDue(1);
            _eggs.Remove(FirstDue().Number);
            Assert.That(_eggs.Count, Is.EqualTo(2));
            Assert.That(FirstDue().Number, Is.EqualTo(last.Number));

            _eggs.Remove(last.Number);
            Assert.That(_eggs.Count, Is.EqualTo(1));
            Assert.That(_eggs.TryFindDue(Due, 0, out _, out _), Is.False);
        }

        [Test]
        public void Remove_AnEggThatGaveUpItsPlace_TakesNoOther()
        {
            Lay(0f, 2f * Due);
            var oldest = FirstDue();
            var laid = 1;
            for (; _eggs.Count == laid; laid++) Lay(laid, 0f);

            var held = _eggs.Count;
            _eggs.Remove(oldest.Number);
            Assert.That(_eggs.Count, Is.EqualTo(held));
            Assert.That(_eggs.TryFindDue(Due, 0, out _, out _), Is.False);
        }
    }
}
